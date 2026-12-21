using System.Text.Json;
using InvestissementsDashboard.Api.Mappers;
using InvestissementsDashboard.Api.Utils;
using InvestissementsDashboard.Api.Validation;
using InvestissementsDashboard.GoogleSheets;
using InvestissementsDashboard.Shared.Models.Evaluations;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace InvestissementsDashboard.Api.Services;

internal sealed class StockEvaluationService : IStockEvaluationService
{
    private const string SheetName = "StockEvaluations";
    private const string CacheKey  = "stockEvaluations:rows";
    private static readonly TimeSpan CacheTtl  = TimeSpan.FromMinutes(5);
    private static readonly SemaphoreSlim CacheLock = new(1, 1);

    private readonly IGoogleSheetsClient _sheetsClient;
    private readonly IAssetsService _assetsService;
    private readonly IWatchlistService _watchlistService;
    private readonly IMemoryCache _cache;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<StockEvaluationService> _logger;

    public StockEvaluationService(
        IGoogleSheetsClient sheetsClient,
        IAssetsService assetsService,
        IWatchlistService watchlistService,
        IMemoryCache cache,
        TimeProvider timeProvider,
        ILogger<StockEvaluationService> logger)
    {
        _sheetsClient     = sheetsClient;
        _assetsService    = assetsService;
        _watchlistService = watchlistService;
        _cache            = cache;
        _timeProvider     = timeProvider;
        _logger           = logger;
    }

    // A sheet row with its 1-based row number, needed to write back to the same cells.
    private sealed record SheetRow(int RowNumber, IReadOnlyList<object> Cells);

    private sealed record ParsedRow(SheetRow Row, StockEvaluation Evaluation);

    public async Task<IReadOnlyList<EvaluationRankingRow>> GetRankingAsync(
        EvaluationRankingFilter? filter = null, bool includeDetails = false, CancellationToken ct = default)
    {
        var rowsTask      = ReadRowsAsync(fresh: false, ct);
        var assetsTask    = _assetsService.GetAllAsync(ct);
        var watchlistTask = _watchlistService.GetAllAsync(ct);
        await Task.WhenAll(rowsTask, assetsTask, watchlistTask);

        // A sold position stays in the Asset sheet at 0: it no longer counts as held.
        var heldIsins = assetsTask.Result
            .Where(a => a.CurrentTotal > 0 && !string.IsNullOrWhiteSpace(a.Isin))
            .Select(a => StockEvaluationValidator.NormalizeIsin(a.Isin))
            .ToHashSet(StringComparer.Ordinal);
        var watchedNames = watchlistTask.Result
            .Select(w => CompanyNameNormalizer.Normalize(w.Name))
            .Where(n => n.Length > 0)
            .ToHashSet(StringComparer.Ordinal);

        var ranking = Parse(rowsTask.Result)
            .Where(p => !p.Evaluation.IsArchived)
            .GroupBy(p => p.Evaluation.Isin)
            .Select(group =>
            {
                var ordered  = NewestFirst(group).ToList();
                var latest   = ordered[0];
                var previous = ordered.Skip(1).FirstOrDefault(p => p.Evaluation.Type == latest.Evaluation.Type);
                var e        = latest.Evaluation;

                return new EvaluationRankingRow(
                    e.Isin, e.Ticker, e.Name, e.Country, e.Sector, e.CapSize, e.Envelope, e.Type, e.EvaluationDate,
                    e.Score, e.ScoreMax, e.Verdict, e.EntryPrice, e.Currency, e.Summary,
                    PreviousScore         : previous?.Evaluation.Score,
                    PreviousEvaluationDate: previous?.Evaluation.EvaluationDate,
                    InPortfolio           : heldIsins.Contains(e.Isin),
                    InWatchlist           : watchedNames.Contains(CompanyNameNormalizer.Normalize(e.Name)),
                    Details               : includeDetails ? ReadDetails(latest.Row) : null,
                    Quality               : e.Quality,
                    Price                 : e.Price,
                    Trend                 : e.Trend,
                    TrendPhase            : e.TrendPhase,
                    VerdictScore          : e.VerdictScore,
                    ChartDate             : e.ChartDate,
                    MethodVersion         : e.MethodVersion);
            })
            .Where(r => filter?.Verdict is not { } verdict || r.Verdict == verdict)
            .Where(r => filter?.InPortfolio is not { } held || r.InPortfolio == held)
            .Where(r => filter?.InWatchlist is not { } watched || r.InWatchlist == watched)
            .Where(r => filter?.MethodVersion is not { } method || r.MethodVersion == method)
            // A null sorts below any score: the v1 rows follow the v2 ones.
            .OrderByDescending(r => r.VerdictScore)
            .ThenByDescending(r => r.Score)
            .ThenByDescending(r => r.EvaluationDate)
            .ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return ranking;
    }

    public async Task<IReadOnlyList<StockEvaluation>> GetHistoryAsync(string isin, CancellationToken ct = default)
    {
        var normalized = StockEvaluationValidator.NormalizeIsin(isin);
        var rows = await ReadRowsAsync(fresh: false, ct);

        return NewestFirst(Parse(rows).Where(p => p.Evaluation.Isin == normalized))
            .Select(p => p.Evaluation with
            {
                Details        = ReadDetails(p.Row),
                ReportMarkdown = SheetMappers.GetStockEvaluationReport(p.Row.Cells)
            })
            .ToList();
    }

    public async Task<StockEvaluation> SaveAsync(StockEvaluationInput input, CancellationToken ct = default)
    {
        var today      = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        var evaluation = StockEvaluationValidator.Validate(input, Guid.NewGuid().ToString(), today);

        try
        {
            await _sheetsClient.AppendRowAsync(SheetName, SheetMappers.ToStockEvaluationRow(evaluation), ct);

            // Saving a stock again puts it back in the ranking with its whole history (spec: archived rows are restored).
            var archived = (await ReadRowsAsync(fresh: true, ct))
                .Where(r => SheetMappers.GetStockEvaluationIsin(r.Cells) == evaluation.Isin
                            && SheetMappers.IsStockEvaluationArchived(r.Cells))
                .Select(r => new SheetCellUpdate(r.RowNumber, SheetMappers.StockEvaluationIsArchivedColumn, false))
                .ToList();
            if (archived.Count > 0)
            {
                await _sheetsClient.UpdateCellsAsync(SheetName, archived, ct);
                _logger.LogInformation("Restored {Count} archived evaluations of {Isin}.", archived.Count, evaluation.Isin);
            }
        }
        finally
        {
            InvalidateCache();
        }

        _logger.LogInformation("Saved evaluation {EvaluationId} of {Isin}.", evaluation.EvaluationId, evaluation.Isin);
        return evaluation;
    }

    public async Task<int> ArchiveAsync(string isin, CancellationToken ct = default)
    {
        var normalized = StockEvaluationValidator.NormalizeIsin(isin);

        try
        {
            // Fresh read: row numbers must match the sheet as it is now, not as cached.
            var matching = (await ReadRowsAsync(fresh: true, ct))
                .Where(r => SheetMappers.GetStockEvaluationIsin(r.Cells) == normalized)
                .ToList();

            var updates = matching
                .Where(r => !SheetMappers.IsStockEvaluationArchived(r.Cells))
                .Select(r => new SheetCellUpdate(r.RowNumber, SheetMappers.StockEvaluationIsArchivedColumn, true))
                .ToList();
            if (updates.Count > 0)
                await _sheetsClient.UpdateCellsAsync(SheetName, updates, ct);

            _logger.LogInformation("Archived {Count} evaluations of {Isin}.", updates.Count, normalized);
            return matching.Count;
        }
        finally
        {
            InvalidateCache();
        }
    }

    private void InvalidateCache() => _cache.Remove(CacheKey);

    // Newest evaluation date first; on the same date, the row written last wins.
    private static IEnumerable<ParsedRow> NewestFirst(IEnumerable<ParsedRow> rows)
        => rows.OrderByDescending(p => p.Evaluation.EvaluationDate).ThenByDescending(p => p.Row.RowNumber);

    private List<ParsedRow> Parse(IReadOnlyList<SheetRow> rows)
    {
        var parsed = new List<ParsedRow>(rows.Count);
        foreach (var row in rows)
        {
            if (SheetMappers.BuildStockEvaluation(row.Cells) is { } evaluation)
                parsed.Add(new ParsedRow(row, evaluation));
            else
                _logger.LogWarning("StockEvaluations row {Row} is unreadable (date, score or enum value) and is ignored.", row.RowNumber);
        }
        return parsed;
    }

    private MoatDetails? ReadDetails(SheetRow row)
    {
        if (SheetMappers.GetStockEvaluationDetailsJson(row.Cells) is not { } json)
            return null;
        try
        {
            return SheetMappers.DeserializeMoatDetails(json);
        }
        catch (JsonException ex)
        {
            // A cell edited by hand must not hide the rest of the evaluation.
            _logger.LogWarning(ex, "DetailsJson of StockEvaluations row {Row} is not valid JSON.", row.RowNumber);
            return null;
        }
    }

    // Evaluations change only when a client saves or archives one, and both empty the cache: five minutes spares the
    // Sheets quota when the dashboard and an MCP client read in turn.
    private async Task<IReadOnlyList<SheetRow>> ReadRowsAsync(bool fresh, CancellationToken ct)
    {
        if (!fresh && _cache.TryGetValue(CacheKey, out IReadOnlyList<SheetRow>? cached) && cached is not null)
            return cached;

        await CacheLock.WaitAsync(ct);
        try
        {
            if (!fresh && _cache.TryGetValue(CacheKey, out cached) && cached is not null)
                return cached;

            var raw = await _sheetsClient.GetRangeAsync(SheetName, ct);
            // Index 0 is the header (sheet row 1); rows without an ISIN are blank lines.
            IReadOnlyList<SheetRow> rows = raw
                .Select((cells, index) => new SheetRow(index + 1, cells))
                .Skip(1)
                .Where(r => SheetMappers.GetStockEvaluationIsin(r.Cells).Length > 0)
                .ToList();

            _cache.Set(CacheKey, rows, CacheTtl);
            return rows;
        }
        finally
        {
            CacheLock.Release();
        }
    }
}

using InvestissementsDashboard.Api.Mappers;
using InvestissementsDashboard.GoogleSheets;
using InvestissementsDashboard.Shared.Models.Reports;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace InvestissementsDashboard.Api.Services;

internal sealed class ReportHistoryService : IReportHistoryService
{
    private const string SheetName = "ReportHistory";
    private const string CacheKey  = "reportHistory:getAll";
    private static readonly TimeSpan CacheTtl  = TimeSpan.FromMinutes(5);
    private static readonly SemaphoreSlim CacheLock = new(1, 1);

    // Row 1 is the header: the first report is on sheet row 2.
    private const int FirstDataRowNumber = 2;

    private readonly IGoogleSheetsClient _sheetsClient;
    private readonly IMemoryCache _cache;
    private readonly ILogger<ReportHistoryService> _logger;

    public ReportHistoryService(IGoogleSheetsClient sheetsClient, IMemoryCache cache, ILogger<ReportHistoryService> logger)
    {
        _sheetsClient = sheetsClient;
        _cache        = cache;
        _logger       = logger;
    }

    // A row is added once a week: a few minutes of caching only spare the Sheets quota. The manual sync clears it
    // (InvalidateCache) so that a report sent, or a row corrected by hand, shows up without waiting for expiry.
    public void InvalidateCache() => _cache.Remove(CacheKey);

    public async Task<IReadOnlyList<WeeklyReportEntry>> GetAllAsync(CancellationToken ct = default)
    {
        if (_cache.TryGetValue(CacheKey, out IReadOnlyList<WeeklyReportEntry>? cached) && cached is not null)
            return cached;

        await CacheLock.WaitAsync(ct);
        try
        {
            if (_cache.TryGetValue(CacheKey, out cached) && cached is not null)
                return cached;

            var rows    = SheetMappers.GetReportHistoryRows(await ReadSheetAsync(ct));
            var entries = new List<WeeklyReportEntry>(rows.Count);
            for (var i = 0; i < rows.Count; i++)
            {
                if (SheetMappers.BuildWeeklyReportEntry(rows[i]) is { } entry)
                    entries.Add(entry);
                else
                    _logger.LogWarning("ReportHistory row {Row} is unreadable (send time, report date or JSON) and is ignored.", i + FirstDataRowNumber);
            }

            IReadOnlyList<WeeklyReportEntry> result = entries
                .OrderByDescending(e => e.ReportDate)
                .ThenByDescending(e => e.SentAt)
                .ToList();

            _cache.Set(CacheKey, result, CacheTtl);
            return result;
        }
        finally
        {
            CacheLock.Release();
        }
    }

    // Apps Script creates the sheet when it logs its first report: until then, the history is just empty.
    private async Task<IReadOnlyList<IReadOnlyList<object>>> ReadSheetAsync(CancellationToken ct)
    {
        try
        {
            return await _sheetsClient.GetRangeAsync(SheetName, ct);
        }
        catch (SheetNotFoundException ex)
        {
            _logger.LogWarning(ex, "The {Sheet} sheet does not exist yet: no weekly report has been logged.", SheetName);
            return [];
        }
    }
}

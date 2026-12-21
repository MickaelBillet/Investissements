using InvestissementsDashboard.Client.Model;
using InvestissementsDashboard.Client.Services;
using InvestissementsDashboard.Client.Utils;
using InvestissementsDashboard.Shared.Constants;
using InvestissementsDashboard.Shared.Models.Evaluations;
using Microsoft.Extensions.Logging;

namespace InvestissementsDashboard.Client.ViewModels;

/// <summary>State of the evaluation ranking page: loading, filters, selection for the comparison, archiving.</summary>
public class EvaluationsViewModel(IEvaluationService evaluationService, ILocalizationService localizationService, ILogger<EvaluationsViewModel> logger)
    : IRefreshableViewModel
{
    /// <summary>A radar with more than three series becomes unreadable.</summary>
    public const int MaxSelection = 3;

    private IReadOnlyList<RankedEvaluation> _ranking = [];
    private readonly List<string> _selectedIsins = [];

    public bool    IsLoading { get; private set; } = true;
    public string? Error     { get; private set; }

    public int DataVersion { get; private set; }

    public event Action? DataChanged;

    public MoatVerdict?      VerdictFilter  { get; set; }
    public EvaluationStatus? StatusFilter   { get; set; }
    public string?           CountryFilter  { get; set; }
    /// <summary><see cref="VerdictMethod.V1"/> or <see cref="VerdictMethod.V2"/>.</summary>
    public string?           MethodFilter   { get; set; }

    public bool HasFilter => VerdictFilter is not null || StatusFilter is not null || CountryFilter is not null
        || MethodFilter is not null;

    public int TotalCount => _ranking.Count;

    public IReadOnlyList<string> Countries =>
        _ranking.Select(r => r.Row.Country)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();

    public IReadOnlyList<RankedEvaluation> Rows =>
        _ranking.Where(r =>
                (VerdictFilter is null || r.Row.Verdict == VerdictFilter) &&
                (MethodFilter is null || r.Row.MethodVersion == MethodFilter) &&
                (StatusFilter is null || r.Status == StatusFilter) &&
                (CountryFilter is null || string.Equals(r.Row.Country, CountryFilter, StringComparison.OrdinalIgnoreCase)))
            .ToList();

    /// <summary>Selected rows in selection order, which is also the order of the comparison series.</summary>
    public IReadOnlyList<EvaluationRankingRow> SelectedRows =>
        _selectedIsins.Select(isin => _ranking.First(r => r.Row.Isin == isin).Row).ToList();

    public bool CanCompare => _selectedIsins.Count >= 2;

    public bool IsSelected(string isin) => _selectedIsins.Contains(isin);

    /// <summary>A row can be ticked while the cap is not reached; a ticked row can always be unticked.</summary>
    public bool CanSelect(string isin) => IsSelected(isin) || _selectedIsins.Count < MaxSelection;

    public void ToggleSelection(string isin)
    {
        if (_selectedIsins.Remove(isin)) return;
        if (_selectedIsins.Count >= MaxSelection) return;
        if (_ranking.Any(r => r.Row.Isin == isin)) _selectedIsins.Add(isin);
    }

    // ── Details panel ─────────────────────────────────────────────────────────

    public bool             IsPanelOpen      { get; private set; }
    public bool             IsPanelLoading   { get; private set; }
    public string?          PanelError       { get; private set; }
    public StockEvaluation? PanelEvaluation  { get; private set; }
    public EvaluationRankingRow? PanelRow    { get; private set; }

    /// <summary>Opens the side panel on the stock and loads its latest evaluation, whose details the ranking does not carry.</summary>
    public async Task OpenPanelAsync(string isin, CancellationToken ct = default)
    {
        PanelRow = _ranking.FirstOrDefault(r => r.Row.Isin == isin)?.Row;
        IsPanelOpen = true;
        IsPanelLoading = true;
        PanelError = null;
        PanelEvaluation = null;

        try
        {
            var history = await evaluationService.GetHistoryAsync(isin, ct);
            // A quicker click on another stock may have replaced this one meanwhile.
            if (PanelRow?.Isin != isin) return;
            PanelEvaluation = history.Where(e => !e.IsArchived).OrderByDescending(e => e.EvaluationDate).FirstOrDefault();
            if (PanelEvaluation is null) PanelError = localizationService.Translate("Evaluation_NotFound");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Failed to load the evaluation details of {Isin}", isin);
            if (PanelRow?.Isin == isin)
                PanelError = string.Format(localizationService.Translate("Error_LoadingEvaluations"), ex.Message);
        }
        finally
        {
            if (PanelRow?.Isin == isin) IsPanelLoading = false;
        }
    }

    public void ClosePanel()
    {
        IsPanelOpen = false;
        PanelRow = null;
        PanelEvaluation = null;
        PanelError = null;
        IsPanelLoading = false;
    }

    // ── Comparison ────────────────────────────────────────────────────────────

    public bool    IsComparing     { get; private set; }
    public string? ComparisonError { get; private set; }

    /// <summary>
    /// Loads the latest evaluation of each selected stock, in selection order, for the comparison radar; null when it
    /// failed (<see cref="ComparisonError"/>). The ranking carries no criteria, hence one history read per stock.
    /// </summary>
    public async Task<IReadOnlyList<ComparedEvaluation>?> LoadComparisonAsync(CancellationToken ct = default)
    {
        var selected = SelectedRows;
        IsComparing = true;
        ComparisonError = null;

        try
        {
            var histories = await Task.WhenAll(selected.Select(r => evaluationService.GetHistoryAsync(r.Isin, ct)));
            var compared = new List<ComparedEvaluation>();
            for (var i = 0; i < selected.Count; i++)
            {
                var latest = histories[i].Where(e => !e.IsArchived).OrderByDescending(e => e.EvaluationDate).FirstOrDefault();
                if (latest is null) continue;
                compared.Add(new ComparedEvaluation(latest, ScoreBand.StatusOf(selected[i]), PointsOf(latest)));
            }

            if (compared.Count >= 2) return compared;

            ComparisonError = localizationService.Translate("Evaluations_CompareUnavailable");
            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Failed to load the evaluations to compare");
            ComparisonError = string.Format(localizationService.Translate("Error_LoadingEvaluations"), ex.Message);
            return null;
        }
        finally
        {
            IsComparing = false;
        }
    }

    // A criterion missing from a hand-edited row counts as 0, so that every series has the radar's nine axes.
    private static IReadOnlyList<CriterionPoint> PointsOf(StockEvaluation evaluation) =>
        MoatCriteria.Keys
            .Select(k => new CriterionPoint(k, evaluation.Details?.Criteria.TryGetValue(k, out var c) == true ? c.Score : 0))
            .ToList();

    public void ClearFilters()
    {
        VerdictFilter = null;
        StatusFilter = null;
        CountryFilter = null;
        MethodFilter = null;
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        if (!IsLoading) return;

        try
        {
            Apply(await evaluationService.GetRankingAsync(ct));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Failed to load the evaluation ranking");
            Error = string.Format(localizationService.Translate("Error_LoadingEvaluations"), ex.Message);
        }

        IsLoading = false;
    }

    // IsLoading is left untouched: the current ranking stays on screen during the reload.
    public async Task ReloadAsync(CancellationToken ct = default)
    {
        if (IsLoading) return;

        Apply(await evaluationService.GetRankingAsync(ct));
        Error = null;
        DataVersion++;
        DataChanged?.Invoke();
    }

    /// <summary>Archives every evaluation of the stock and removes it from the ranking; false when the Api refused.</summary>
    public async Task<bool> ArchiveAsync(string isin, CancellationToken ct = default)
    {
        try
        {
            if (!await evaluationService.ArchiveAsync(isin, ct))
                logger.LogWarning("No evaluation to archive for {Isin}", isin);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Failed to archive the evaluations of {Isin}", isin);
            return false;
        }

        if (PanelRow?.Isin == isin) ClosePanel();
        // A 404 means the stock is already out of the Api's ranking: drop it here too.
        Apply(_ranking.Select(r => r.Row).Where(r => r.Isin != isin).ToList());
        DataVersion++;
        return true;
    }

    // The rank is computed once on the whole ranking, so that a filter shows each stock's true position.
    private void Apply(IReadOnlyList<EvaluationRankingRow> rows)
    {
        _ranking = rows
            // Unlike the Api, which ranks by verdict score: the page ranks the quality of the companies, the only score
            // that v1 and v2 rows share. At equal quality, a v1 row, which has no verdict score, comes last.
            .OrderByDescending(r => r.Score)
            .ThenByDescending(r => r.VerdictScore)
            .ThenByDescending(r => r.EvaluationDate)
            .Select((r, i) => new RankedEvaluation(i + 1, r, ScoreBand.StatusOf(r)))
            .ToList();

        // A stock that left the ranking (archived elsewhere) cannot stay selected.
        _selectedIsins.RemoveAll(isin => _ranking.All(r => r.Row.Isin != isin));

        if (CountryFilter is not null && !Countries.Contains(CountryFilter, StringComparer.OrdinalIgnoreCase))
            CountryFilter = null;
    }
}

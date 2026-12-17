using InvestissementsDashboard.Client.Services;
using InvestissementsDashboard.Shared.Models.Evaluations;
using Microsoft.Extensions.Logging;

namespace InvestissementsDashboard.Client.ViewModels;

/// <summary>State of the page of one evaluated stock: its latest evaluation and the history of its scores.</summary>
public class EvaluationDetailViewModel(IEvaluationService evaluationService, ILocalizationService localizationService,
    ILogger<EvaluationDetailViewModel> logger, IAgentRunner? agentRunner = null)
{
    private CancellationTokenSource? _newsCts;

    public string?  Isin      { get; private set; }
    public bool     IsLoading { get; private set; }
    public bool     NotFound  { get; private set; }
    public string?  Error     { get; private set; }

    /// <summary>Every evaluation of the stock, archived ones included, most recent first.</summary>
    public IReadOnlyList<StockEvaluation> History { get; private set; } = [];

    public StockEvaluation? Latest => History.Count > 0 ? History[0] : null;

    /// <summary>The stock was removed from the ranking: its page stays readable from a link.</summary>
    public bool IsArchived => Latest?.IsArchived == true;

    public async Task LoadAsync(string isin, CancellationToken ct = default)
    {
        // The view model is scoped: a visit to another stock must not show the previous one, even briefly.
        Isin = isin;
        ResetNews();
        IsLoading = true;
        NotFound = false;
        Error = null;
        History = [];

        try
        {
            History = (await evaluationService.GetHistoryAsync(isin, ct))
                .OrderByDescending(e => e.EvaluationDate)
                .ToList();
            NotFound = History.Count == 0;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Failed to load the evaluations of {Isin}", isin);
            Error = string.Format(localizationService.Translate("Error_LoadingEvaluations"), ex.Message);
        }
        finally
        {
            IsLoading = false;
        }
    }

    // ── News (MAUI only) ──────────────────────────────────────────────────────

    /// <summary>Only the MAUI host registers an <see cref="IAgentRunner"/>: the website shows no news.</summary>
    public bool    IsNewsAvailable => agentRunner is not null;
    public bool    IsNewsRunning   { get; private set; }
    public bool    IsNewsCancelled { get; private set; }
    public string? NewsResponse    { get; private set; }
    public string? NewsError       { get; private set; }

    /// <summary>Runs the News agent on demand: each run costs tokens, and its answer is not stored.</summary>
    public async Task LaunchNewsAsync()
    {
        if (agentRunner is null || Latest is not { } latest || IsNewsRunning) return;

        ResetNews();
        var cts = _newsCts = new CancellationTokenSource();
        IsNewsRunning = true;
        try
        {
            var response = await agentRunner.RunAsync(AgentChoice.News, latest.Name, latest.Isin, cts.Token);
            // The user may have moved to another stock meanwhile.
            if (cts == _newsCts) NewsResponse = response;
        }
        catch (OperationCanceledException)
        {
            if (cts == _newsCts) IsNewsCancelled = true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "News agent failed for {Isin}", latest.Isin);
            if (cts == _newsCts) NewsError = string.Format(localizationService.Translate("Evaluation_NewsError"), ex.Message);
        }
        finally
        {
            if (cts == _newsCts) IsNewsRunning = false;
        }
    }

    public void CancelNews() => _newsCts?.Cancel();

    private void ResetNews()
    {
        _newsCts?.Cancel();
        _newsCts = null;
        IsNewsRunning = false;
        IsNewsCancelled = false;
        NewsResponse = null;
        NewsError = null;
    }
}

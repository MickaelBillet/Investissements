using InvestissementsDashboard.Client.Model;
using InvestissementsDashboard.Client.Services;
using InvestissementsDashboard.Shared.Models;
using Microsoft.Extensions.Logging;

namespace InvestissementsDashboard.Client.ViewModels;

/// <summary>"Performance" tab of the Tracking page: portfolio, LifeStrategy 40 and MSCI World, indexed to 100.</summary>
public class PerformanceViewModel(IPortfolioService portfolioService, ILocalizationService localizationService, ILogger<PerformanceViewModel> logger) : IRefreshableViewModel
{
    public bool    IsLoading    { get; private set; } = true;
    public string? HistoryError { get; private set; }

    /// <summary>Changes on each reload: lets the tab recreate its chart, which ApexCharts does not redraw when only its data changes.</summary>
    public int DataVersion { get; private set; }

    /// <summary>Raised after a reload, for the tab to display the new data.</summary>
    public event Action? DataChanged;

    public IReadOnlyList<IndexedPoint> ROIC_Series        { get; private set; } = [];
    public IReadOnlyList<IndexedPoint> LifeStrategySeries { get; private set; } = [];
    public IReadOnlyList<IndexedPoint> MsciWorldSeries    { get; private set; } = [];

    // The tab is rendered again each time it is selected: the scoped ViewModel keeps its data, so only a first
    // load or a previous failure calls the Api.
    private bool _loaded;

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        if (_loaded) return;

        IsLoading    = true;
        HistoryError = null;

        try
        {
            ApplyHistory(await portfolioService.GetIndexedHistoryAsync(ct));
            _loaded = true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Loading the performance history failed");
            HistoryError = string.Format(localizationService.Translate("Error_LoadingHistory"), ex.Message);
        }
        finally
        {
            IsLoading = false;
        }
    }

    // IsLoading is left untouched: the current data stays on screen during the reload.
    public async Task ReloadAsync(CancellationToken ct = default)
    {
        if (IsLoading) return;

        ApplyHistory(await portfolioService.GetIndexedHistoryAsync(ct));
        HistoryError = null;
        _loaded = true;
        DataVersion++;
        DataChanged?.Invoke();
    }

    private void ApplyHistory(IReadOnlyList<PerformancePointDto> data)
    {
        ROIC_Series        = data.Select(p => new IndexedPoint(p.Date, p.ROIC)).ToList();
        LifeStrategySeries = data.Where(p => p.LifeStrategy.HasValue).Select(p => new IndexedPoint(p.Date, p.LifeStrategy!.Value)).ToList();
        MsciWorldSeries    = data.Where(p => p.MsciWorld.HasValue).Select(p => new IndexedPoint(p.Date, p.MsciWorld!.Value)).ToList();
    }
}

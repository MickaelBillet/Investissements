using InvestissementsDashboard.Client.Model;
using InvestissementsDashboard.Client.Services;
using InvestissementsDashboard.Shared.Models;
using Microsoft.Extensions.Logging;

namespace InvestissementsDashboard.Client.ViewModels;

/// <summary>"Échéancier" tab of the Tracking page: bond capital repaid and coupons, per year or quarter, with drill-down.</summary>
public class BondScheduleViewModel(IPortfolioService portfolioService, ILocalizationService localizationService, ILogger<BondScheduleViewModel> logger) : IRefreshableViewModel
{
    public bool    IsLoading         { get; private set; } = true;
    public string? BondScheduleError { get; private set; }

    /// <summary>Changes on each reload: lets the tab recreate its chart, which ApexCharts does not redraw when only its data changes.</summary>
    public int DataVersion { get; private set; }

    /// <summary>Raised after a reload, for the tab to display the new data.</summary>
    public event Action? DataChanged;

    public IReadOnlyList<BondScheduleDto> BondSchedule { get; private set; } = [];

    // The tab is rendered again each time it is selected: the scoped ViewModel keeps its data, so only a first
    // load or a previous failure calls the Api.
    private bool _loaded;
    private bool _bondScheduleQuarterlyView;

    // Changing the granularity invalidates the selected period (a quarter label means nothing in the yearly view).
    public bool BondScheduleQuarterlyView
    {
        get => _bondScheduleQuarterlyView;
        set
        {
            if (_bondScheduleQuarterlyView == value) return;
            _bondScheduleQuarterlyView = value;
            SelectedPeriodEntry = null;
        }
    }

    public BondSchedulePeriodDto? SelectedPeriodEntry { get; private set; }

    // A period merges several months, so a bond can appear on two lines (a coupon in one month, its capital in
    // another): one line per bond reads better. Lines with nothing to receive are bonds already repaid or sold.
    public IReadOnlyList<BondScheduleItemDto> SelectedPeriodBonds =>
        SelectedPeriodEntry is null
            ? []
            : SelectedPeriodEntry.Bonds
                .GroupBy(b => b.Name)
                .Select(g => new BondScheduleItemDto(g.Key, g.Sum(b => b.Amount), g.Sum(b => b.Coupon)))
                .Where(b => b.Total > 0)
                .OrderByDescending(b => b.Total)
                .ToList();

    public void SelectPeriod(BondSchedulePeriodDto entry) => SelectedPeriodEntry = entry;

    public IReadOnlyList<BondSchedulePeriodDto> BondScheduleDisplayed =>
        BondScheduleQuarterlyView
            ? BondSchedule
                .GroupBy(s => (s.Year, Quarter: (s.Month - 1) / 3 + 1))
                .Select(g => new BondSchedulePeriodDto(g.Key.Year, g.Key.Quarter, g.Sum(s => s.Amount), g.SelectMany(s => s.Bonds).ToList(), g.Sum(s => s.Coupons)))
                .OrderBy(p => p.Year).ThenBy(p => p.Quarter)
                .ToArray()
            : BondSchedule
                .GroupBy(s => s.Year)
                .Select(g => new BondSchedulePeriodDto(g.Key, null, g.Sum(s => s.Amount), g.SelectMany(s => s.Bonds).ToList(), g.Sum(s => s.Coupons)))
                .OrderBy(p => p.Year)
                .ToArray();

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        if (_loaded) return;

        IsLoading         = true;
        BondScheduleError = null;

        try
        {
            BondSchedule = await portfolioService.GetBondScheduleAsync(ct);
            _loaded = true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Loading the bond schedule failed");
            BondScheduleError = string.Format(localizationService.Translate("Error_LoadingBondSchedule"), ex.Message);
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

        BondSchedule = await portfolioService.GetBondScheduleAsync(ct);
        BondScheduleError = null;
        _loaded = true;
        // The selected period belongs to the previous data.
        SelectedPeriodEntry = null;
        DataVersion++;
        DataChanged?.Invoke();
    }
}

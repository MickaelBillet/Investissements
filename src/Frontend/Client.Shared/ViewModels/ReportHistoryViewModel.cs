using InvestissementsDashboard.Client.Model;
using InvestissementsDashboard.Client.Services;
using InvestissementsDashboard.Client.Utils;
using InvestissementsDashboard.Shared.Models.Reports;
using Microsoft.Extensions.Logging;

namespace InvestissementsDashboard.Client.ViewModels;

/// <summary>"Rapports" tab of the Tracking page: the figures kept from each weekly report email.</summary>
public class ReportHistoryViewModel(IReportService reportService, ILocalizationService localizationService, ILogger<ReportHistoryViewModel> logger) : IRefreshableViewModel
{
    public bool    IsLoading { get; private set; } = true;
    public string? Error     { get; private set; }

    /// <summary>Changes on each reload: lets the tab recreate its charts, which ApexCharts does not redraw when only their data changes.</summary>
    public int DataVersion { get; private set; }

    /// <summary>Raised after a reload, for the tab to display the new data.</summary>
    public event Action? DataChanged;

    /// <summary>Most recent first, as in the tables.</summary>
    public IReadOnlyList<WeeklyReportEntry> Reports { get; private set; } = [];

    /// <summary>Oldest first, as the charts read time from left to right.</summary>
    public IReadOnlyList<WeeklyReportEntry> ChronologicalReports { get; private set; } = [];

    public IReadOnlyList<string> AssetClassNames { get; private set; } = [];
    public IReadOnlyList<ReportFigureRow> NetCapitalRows { get; private set; } = [];
    public IReadOnlyList<ReportFigureRow> RoiRows { get; private set; } = [];
    public IReadOnlyList<IndexedPoint> NetCapitalSeries { get; private set; } = [];

    /// <summary>A report without ROI has no point: a zero would read as a real value.</summary>
    public IReadOnlyList<IndexedPoint> RoiSeries { get; private set; } = [];

    /// <summary>The asset class chart shows weights (%) by default, amounts otherwise.</summary>
    public bool ShowAssetClassWeights { get; set; } = true;

    public bool HasReports => Reports.Count > 0;

    // The tab is rendered again each time it is selected: the scoped ViewModel keeps its data, so only a first
    // load or a previous failure calls the Api.
    private bool _loaded;

    public string AssetClassLabel(string assetClass) => localizationService.Translate(assetClass);

    public ReportAssetClass? FindAssetClass(WeeklyReportEntry report, string assetClass) => ReportHistoryCalculator.Find(report, assetClass);

    public decimal GetTotal(WeeklyReportEntry report) => ReportHistoryCalculator.Total(report);

    public decimal GetAssetClassChartValue(WeeklyReportEntry report, string assetClass)
        => ReportHistoryCalculator.ChartValue(report, assetClass, ShowAssetClassWeights);

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        if (_loaded) return;

        IsLoading = true;
        Error     = null;

        try
        {
            Apply(await reportService.GetHistoryAsync(ct));
            _loaded = true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Loading the weekly report history failed");
            Error = string.Format(localizationService.Translate("Error_LoadingReports"), ex.Message);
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

        Apply(await reportService.GetHistoryAsync(ct));
        Error   = null;
        _loaded = true;
        DataVersion++;
        DataChanged?.Invoke();
    }

    private void Apply(IReadOnlyList<WeeklyReportEntry> reports)
    {
        // The Api already sorts them; sorting again keeps the tab right whatever the order received.
        Reports              = reports.OrderByDescending(r => r.ReportDate).ThenByDescending(r => r.SentAt).ToList();
        ChronologicalReports = Reports.Reverse().ToList();
        AssetClassNames      = ReportHistoryCalculator.AssetClassNames(Reports);
        NetCapitalRows       = ReportHistoryCalculator.NetCapitalRows(Reports);
        RoiRows              = ReportHistoryCalculator.RoiRows(Reports);
        NetCapitalSeries     = ChronologicalReports.Select(r => new IndexedPoint(r.ReportDate, r.NetCapital)).ToList();
        RoiSeries            = ChronologicalReports
            .Where(r => r.RoiOnCapitalEngaged.HasValue)
            .Select(r => new IndexedPoint(r.ReportDate, r.RoiOnCapitalEngaged!.Value))
            .ToList();
    }
}

using Bunit;
using InvestissementsDashboard.Client.Extensions;
using InvestissementsDashboard.Client.Model;
using InvestissementsDashboard.Client.Shared;
using InvestissementsDashboard.Client.Tests.Helpers;
using InvestissementsDashboard.Client.Utils;
using InvestissementsDashboard.Shared.Models.Reports;
using MudBlazor.Services;

namespace InvestissementsDashboard.Client.Tests.Components;

public class ReportTablesTests : BunitContext, IAsyncLifetime
{
    // MudBlazor's services only implement IAsyncDisposable: dispose asynchronously.
    public Task InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => base.DisposeAsync().AsTask();

    public ReportTablesTests()
    {
        Services.AddMudServices(opt => opt.PopoverOptions.CheckForPopoverProvider = false);
        Services.AddLocalizationMock();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    // The formatting extensions use non-breaking spaces: assertions compare their own output with the decoded text.
    private static ReportFigureRow Row(decimal? value = 50000m, decimal? weekly = 0.4m, decimal? yearly = null)
        => new(new DateOnly(2026, 12, 28), value, weekly, -1.5m, null, yearly);

    // ── ReportFigureTable ─────────────────────────────────────────────────────

    [Fact]
    public void ReportFigureTable_Amount_ShowsEuroValueAndDate()
    {
        Services.AddPrivacyModeMock();

        var cut = Render<ReportFigureTable>(p => p.Add(c => c.Rows, [Row()]).Add(c => c.IsAmount, true));

        Assert.Contains("28/12/2026", cut.Find("table").TextContent);
        Assert.Contains(50000m.ToEurAmount(), cut.Find("table").TextContent);
    }

    [Fact]
    public void ReportFigureTable_Variations_ColoredAndSignedWithDashWhenMissing()
    {
        Services.AddPrivacyModeMock();

        var cut = Render<ReportFigureTable>(p => p.Add(c => c.Rows, [Row(weekly: 0.4m, yearly: null)]));

        Assert.Equal(0.4m.ToSignedPercentage(), cut.Find("span.roi-positive").TextContent);
        Assert.Equal((-1.5m).ToSignedPercentage(), cut.Find("span.roi-negative").TextContent);
        Assert.Contains("—", cut.Find("table").TextContent);
    }

    [Fact]
    public void ReportFigureTable_Percentage_ShowsValueInPercent()
    {
        Services.AddPrivacyModeMock(isHidden: true);

        var cut = Render<ReportFigureTable>(p => p.Add(c => c.Rows, [Row(value: 8.5m)]));

        // A ROI is not an amount: the privacy mode leaves it visible.
        Assert.Contains(8.5m.ToPercentage(), cut.Find("table").TextContent);
        Assert.DoesNotContain("*****", cut.Markup);
    }

    [Fact]
    public void ReportFigureTable_AmountInPrivacyMode_IsMasked()
    {
        Services.AddPrivacyModeMock(isHidden: true);

        var cut = Render<ReportFigureTable>(p => p.Add(c => c.Rows, [Row()]).Add(c => c.IsAmount, true));

        Assert.Contains("*****", cut.Markup);
        Assert.DoesNotContain(50000m.ToEurAmount(), cut.Find("table").TextContent);
    }

    // ── ReportAssetClassTable ─────────────────────────────────────────────────

    private IRenderedComponent<ReportAssetClassTable> RenderClassTable(params WeeklyReportEntry[] reports)
    {
        var names = ReportHistoryCalculator.AssetClassNames(reports);
        return Render<ReportAssetClassTable>(p => p
            .Add(c => c.Reports, reports)
            .Add(c => c.AssetClassNames, names)
            .Add(c => c.LabelFor, TestData.Translate)
            .Add(c => c.Find, ReportHistoryCalculator.Find)
            .Add(c => c.TotalFor, ReportHistoryCalculator.Total));
    }

    [Fact]
    public void ReportAssetClassTable_ShowsTranslatedClassesValuesWeightsAndTotal()
    {
        Services.AddPrivacyModeMock();

        var cut = RenderClassTable(TestData.Report());

        var text = cut.Find("table").TextContent;
        Assert.Contains("Actions", text);
        Assert.Contains(30000m.ToEurAmount(), text);
        Assert.Contains(60m.ToPercentage(1), text);
        Assert.Contains(50000m.ToEurAmount(), text);
    }

    [Fact]
    public void ReportAssetClassTable_ClassMissingFromAReport_ShowsDash()
    {
        Services.AddPrivacyModeMock();

        var cut = RenderClassTable(
            TestData.Report(new DateOnly(2026, 12, 28), assetClasses: [new("Stocks", 30000m, 100m)]),
            TestData.Report(new DateOnly(2026, 12, 21), assetClasses: [new("Stocks", 29000m, 95m), new("Crypto", 1500m, 5m)]));

        var latestRow = cut.FindAll("tbody tr")[0];
        Assert.Contains("—", latestRow.TextContent);
    }

    [Fact]
    public void ReportAssetClassTable_PrivacyMode_MasksAmountsButNotWeights()
    {
        Services.AddPrivacyModeMock(isHidden: true);

        var cut = RenderClassTable(TestData.Report());

        var text = cut.Find("table").TextContent;
        Assert.Contains("*****", text);
        Assert.DoesNotContain(30000m.ToEurAmount(), text);
        Assert.Contains(60m.ToPercentage(1), text);
    }
}

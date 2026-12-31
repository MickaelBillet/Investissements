using InvestissementsDashboard.Client.Tests.Helpers;
using InvestissementsDashboard.Client.Utils;
using InvestissementsDashboard.Shared.Models.Reports;

namespace InvestissementsDashboard.Client.Tests.Utils;

public class ReportHistoryCalculatorTests
{
    [Fact]
    public void AssetClassNames_ClassesAcrossReports_UnionOrderedByLatestWeight()
    {
        var latest = TestData.Report(new DateOnly(2026, 12, 28), assetClasses: [new("Bonds", 20000m, 40m), new("Stocks", 30000m, 60m)]);
        var older  = TestData.Report(new DateOnly(2026, 12, 21), assetClasses: [new("Crypto", 500m, 1m), new("Stocks", 30000m, 99m)]);

        var names = ReportHistoryCalculator.AssetClassNames([latest, older]);

        // Crypto has left the latest report: it keeps its column, after the classes still held.
        Assert.Equal(["Stocks", "Bonds", "Crypto"], names);
    }

    [Fact]
    public void AssetClassNames_EqualWeights_OrderedByName()
    {
        var report = TestData.Report(assetClasses: [new("Stocks", 1m, 50m), new("Bonds", 1m, 50m)]);

        Assert.Equal(["Bonds", "Stocks"], ReportHistoryCalculator.AssetClassNames([report]));
    }

    [Fact]
    public void AssetClassNames_NoReport_IsEmpty()
    {
        Assert.Empty(ReportHistoryCalculator.AssetClassNames([]));
    }

    [Fact]
    public void Total_SumsTheClassValues()
    {
        Assert.Equal(50000m, ReportHistoryCalculator.Total(TestData.Report()));
    }

    [Fact]
    public void Find_ClassAbsentFromReport_IsNull()
    {
        Assert.Null(ReportHistoryCalculator.Find(TestData.Report(), "Crypto"));
    }

    [Theory]
    [InlineData(true, 60)]
    [InlineData(false, 30000)]
    public void ChartValue_PresentClass_ReturnsWeightOrAmount(bool weight, decimal expected)
    {
        Assert.Equal(expected, ReportHistoryCalculator.ChartValue(TestData.Report(), "Stocks", weight));
    }

    [Fact]
    public void ChartValue_AbsentClass_IsZero()
    {
        Assert.Equal(0m, ReportHistoryCalculator.ChartValue(TestData.Report(), "Crypto", weight: true));
    }

    [Fact]
    public void NetCapitalRows_MapValueAndVariations()
    {
        var report = TestData.Report(netCapital: 50000m, weekly: new ReportVariation(0.4m, 1.2m), yearly: null);

        var row = Assert.Single(ReportHistoryCalculator.NetCapitalRows([report]));

        Assert.Equal(new DateOnly(2026, 12, 28), row.Date);
        Assert.Equal(50000m, row.Value);
        Assert.Equal(0.4m, row.Weekly);
        Assert.Null(row.Monthly);
        Assert.Null(row.Yearly);
    }

    [Fact]
    public void RoiRows_MapRoiAndItsVariations()
    {
        var report = TestData.Report(roi: null, weekly: new ReportVariation(0.4m, null));

        var row = Assert.Single(ReportHistoryCalculator.RoiRows([report]));

        Assert.Null(row.Value);
        Assert.Null(row.Weekly);
    }
}

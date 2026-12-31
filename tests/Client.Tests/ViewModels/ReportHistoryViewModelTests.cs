using InvestissementsDashboard.Client.Services;
using InvestissementsDashboard.Client.Tests.Helpers;
using InvestissementsDashboard.Client.ViewModels;
using InvestissementsDashboard.Shared.Models.Reports;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace InvestissementsDashboard.Client.Tests.ViewModels;

public class ReportHistoryViewModelTests
{
    private static ReportHistoryViewModel CreateVm(Mock<IReportService> mock, ILogger<ReportHistoryViewModel>? logger = null)
    {
        var locMock = new Mock<ILocalizationService>();
        locMock.Setup(l => l.Translate(It.IsAny<string>())).Returns<string>(k => k);
        return new(mock.Object, locMock.Object, logger ?? NullLogger<ReportHistoryViewModel>.Instance);
    }

    private static Mock<IReportService> MockWith(params WeeklyReportEntry[] reports)
    {
        var mock = new Mock<IReportService>();
        mock.Setup(s => s.GetHistoryAsync(It.IsAny<CancellationToken>())).ReturnsAsync(reports);
        return mock;
    }

    private static Mock<IReportService> FailingMock()
    {
        var mock = new Mock<IReportService>();
        mock.Setup(s => s.GetHistoryAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException("Service indisponible"));
        return mock;
    }

    // ── InitializeAsync ───────────────────────────────────────────────────────

    [Fact]
    public async Task InitializeAsync_ReportsInAnyOrder_TablesNewestFirstChartsOldestFirst()
    {
        var vm = CreateVm(MockWith(
            TestData.Report(new DateOnly(2026, 12, 21), netCapital: 49000m),
            TestData.Report(new DateOnly(2026, 12, 28), netCapital: 50000m),
            TestData.Report(new DateOnly(2026, 12, 14), netCapital: 48000m)));

        await vm.InitializeAsync();

        Assert.Equal([50000m, 49000m, 48000m], vm.Reports.Select(r => r.NetCapital));
        Assert.Equal([50000m, 49000m, 48000m], vm.NetCapitalRows.Select(r => r.Value));
        Assert.Equal([48000m, 49000m, 50000m], vm.ChronologicalReports.Select(r => r.NetCapital));
        Assert.Equal([48000m, 49000m, 50000m], vm.NetCapitalSeries.Select(p => p.Value));
        Assert.True(vm.HasReports);
        Assert.False(vm.IsLoading);
        Assert.Null(vm.Error);
    }

    [Fact]
    public async Task InitializeAsync_ReportWithoutRoi_HasNoRoiPoint()
    {
        var vm = CreateVm(MockWith(
            TestData.Report(new DateOnly(2026, 12, 21), roi: null),
            TestData.Report(new DateOnly(2026, 12, 28), roi: 8.5m)));

        await vm.InitializeAsync();

        Assert.Equal([8.5m], vm.RoiSeries.Select(p => p.Value));
        Assert.Equal(2, vm.RoiRows.Count);
    }

    [Fact]
    public async Task InitializeAsync_NoReport_HasNoReports()
    {
        var vm = CreateVm(MockWith());

        await vm.InitializeAsync();

        Assert.False(vm.HasReports);
        Assert.Empty(vm.AssetClassNames);
        Assert.Null(vm.Error);
    }

    [Fact]
    public async Task InitializeAsync_WhenServiceThrows_SetsErrorAndLogs()
    {
        var logger = new Mock<ILogger<ReportHistoryViewModel>>();
        var vm = CreateVm(FailingMock(), logger.Object);

        await vm.InitializeAsync();

        Assert.NotNull(vm.Error);
        Assert.False(vm.IsLoading);
        logger.Verify(l => l.Log(LogLevel.Error, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(),
            It.IsAny<HttpRequestException>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }

    [Fact]
    public async Task InitializeAsync_WhenAlreadyLoaded_DoesNotCallServiceAgain()
    {
        var mock = MockWith();
        var vm = CreateVm(mock);

        await vm.InitializeAsync();
        await vm.InitializeAsync();

        mock.Verify(s => s.GetHistoryAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task InitializeAsync_AfterAFailure_Retries()
    {
        var mock = new Mock<IReportService>();
        mock.SetupSequence(s => s.GetHistoryAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Service indisponible"))
            .ReturnsAsync([TestData.Report()]);
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        await vm.InitializeAsync();

        Assert.Null(vm.Error);
        Assert.Single(vm.Reports);
    }

    // ── Asset classes ─────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAssetClassChartValue_FollowsTheWeightToggle()
    {
        var vm = CreateVm(MockWith(TestData.Report()));
        await vm.InitializeAsync();
        var report = vm.Reports[0];

        Assert.True(vm.ShowAssetClassWeights);
        Assert.Equal(60m, vm.GetAssetClassChartValue(report, "Stocks"));

        vm.ShowAssetClassWeights = false;

        Assert.Equal(30000m, vm.GetAssetClassChartValue(report, "Stocks"));
    }

    [Fact]
    public async Task AssetClassLabel_TranslatesTheClassName()
    {
        var locMock = new Mock<ILocalizationService>();
        locMock.Setup(l => l.Translate("Stocks")).Returns("Actions");
        var vm = new ReportHistoryViewModel(MockWith().Object, locMock.Object, NullLogger<ReportHistoryViewModel>.Instance);

        Assert.Equal("Actions", vm.AssetClassLabel("Stocks"));
    }

    [Fact]
    public async Task GetTotal_SumsTheClasses()
    {
        var vm = CreateVm(MockWith(TestData.Report()));
        await vm.InitializeAsync();

        Assert.Equal(50000m, vm.GetTotal(vm.Reports[0]));
    }

    // ── ReloadAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task ReloadAsync_AfterLoad_ExposesNewDataAndNotifies()
    {
        var mock = MockWith(TestData.Report(new DateOnly(2026, 12, 21)));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();
        mock.Setup(s => s.GetHistoryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([TestData.Report(new DateOnly(2026, 12, 21)), TestData.Report(new DateOnly(2026, 12, 28))]);
        var notified = 0;
        vm.DataChanged += () => notified++;

        await vm.ReloadAsync();

        Assert.Equal(2, vm.Reports.Count);
        Assert.Equal(1, vm.DataVersion);
        Assert.Equal(1, notified);
    }

    [Fact]
    public async Task ReloadAsync_BeforeFirstLoad_DoesNothing()
    {
        var mock = MockWith();
        var vm = CreateVm(mock);

        await vm.ReloadAsync();

        mock.Verify(s => s.GetHistoryAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ReloadAsync_WhenItFails_KeepsTheDataAndThrows()
    {
        var mock = MockWith(TestData.Report());
        var vm = CreateVm(mock);
        await vm.InitializeAsync();
        mock.Setup(s => s.GetHistoryAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException("indisponible"));

        await Assert.ThrowsAsync<HttpRequestException>(() => vm.ReloadAsync());

        Assert.Single(vm.Reports);
        Assert.Equal(0, vm.DataVersion);
    }
}

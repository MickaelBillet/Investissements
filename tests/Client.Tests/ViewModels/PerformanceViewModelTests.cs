using InvestissementsDashboard.Client.Services;
using InvestissementsDashboard.Client.Tests.Helpers;
using InvestissementsDashboard.Client.ViewModels;
using InvestissementsDashboard.Shared.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace InvestissementsDashboard.Client.Tests.ViewModels;

public class PerformanceViewModelTests
{
    private static PerformanceViewModel CreateVm(Mock<IPortfolioService> mock, ILogger<PerformanceViewModel>? logger = null)
    {
        var locMock = new Mock<ILocalizationService>();
        locMock.Setup(l => l.Translate(It.IsAny<string>())).Returns<string>(k => k);
        return new(mock.Object, locMock.Object, logger ?? NullLogger<PerformanceViewModel>.Instance);
    }

    private static Mock<IPortfolioService> MockWithHistory(params PerformancePointDto[] points)
    {
        var mock = new Mock<IPortfolioService>();
        mock.Setup(s => s.GetIndexedHistoryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(points);
        return mock;
    }

    // ── InitializeAsync ───────────────────────────────────────────────────────

    [Fact]
    public async Task InitializeAsync_WhenHistoryIsComplete_PopulatesAllSeries()
    {
        var mock = MockWithHistory(
            TestData.PerformancePoint(new DateOnly(2025, 1, 1)),
            TestData.PerformancePoint(new DateOnly(2025, 1, 2), roic: 103m, lifeStrategy: 98m));
        var vm = CreateVm(mock);

        await vm.InitializeAsync();

        Assert.Equal(2, vm.ROIC_Series.Count);
        Assert.Equal(2, vm.LifeStrategySeries.Count);
        Assert.Equal(2, vm.MsciWorldSeries.Count);
        Assert.Null(vm.HistoryError);
        Assert.False(vm.IsLoading);
    }

    [Fact]
    public async Task InitializeAsync_WhenHistoryIsEmpty_LeavesSeriesEmpty()
    {
        var vm = CreateVm(MockWithHistory());

        await vm.InitializeAsync();

        Assert.Empty(vm.ROIC_Series);
        Assert.Null(vm.HistoryError);
    }

    [Fact]
    public async Task InitializeAsync_WhenServiceThrows_SetsErrorAndLoadingFalse()
    {
        var mock = new Mock<IPortfolioService>();
        mock.Setup(s => s.GetIndexedHistoryAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Service indisponible"));
        var vm = CreateVm(mock);

        await vm.InitializeAsync();

        Assert.NotNull(vm.HistoryError);
        Assert.False(vm.IsLoading);
    }

    [Fact]
    public async Task InitializeAsync_WhenServiceThrows_LogsTheError()
    {
        var mock = new Mock<IPortfolioService>();
        mock.Setup(s => s.GetIndexedHistoryAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Service indisponible"));
        var logger = new Mock<ILogger<PerformanceViewModel>>();
        var vm = CreateVm(mock, logger.Object);

        await vm.InitializeAsync();

        logger.Verify(l => l.Log(LogLevel.Error, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(),
            It.IsAny<HttpRequestException>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }

    [Fact]
    public async Task InitializeAsync_WhenAlreadyLoaded_DoesNotCallServiceAgain()
    {
        var mock = MockWithHistory(TestData.PerformancePoint());
        var vm = CreateVm(mock);

        await vm.InitializeAsync();
        await vm.InitializeAsync();

        mock.Verify(s => s.GetIndexedHistoryAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task InitializeAsync_WhenAlreadyLoadedButEmpty_DoesNotCallServiceAgain()
    {
        // Reopening the tab must not call the Api again just because there is no history yet.
        var mock = MockWithHistory();
        var vm = CreateVm(mock);

        await vm.InitializeAsync();
        await vm.InitializeAsync();

        mock.Verify(s => s.GetIndexedHistoryAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task InitializeAsync_AfterAFailure_RetriesAndClearsTheError()
    {
        var mock = new Mock<IPortfolioService>();
        mock.SetupSequence(s => s.GetIndexedHistoryAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Service indisponible"))
            .ReturnsAsync([TestData.PerformancePoint()]);
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        await vm.InitializeAsync();

        Assert.Null(vm.HistoryError);
        Assert.Single(vm.ROIC_Series);
    }

    // ── Mapping des séries ────────────────────────────────────────────────────

    [Fact]
    public async Task InitializeAsync_MapsRoicValues()
    {
        var d0 = new DateOnly(2025, 1, 1);
        var d1 = new DateOnly(2025, 1, 2);
        var vm = CreateVm(MockWithHistory(
            TestData.PerformancePoint(d0, roic: 100m),
            TestData.PerformancePoint(d1, roic: 110m)));

        await vm.InitializeAsync();

        Assert.Equal(d0,   vm.ROIC_Series[0].Date);
        Assert.Equal(100m, vm.ROIC_Series[0].Value);
        Assert.Equal(d1,   vm.ROIC_Series[1].Date);
        Assert.Equal(110m, vm.ROIC_Series[1].Value);
    }

    [Fact]
    public async Task InitializeAsync_WhenLifeStrategyIsNull_ExcludedFromSeries()
    {
        var vm = CreateVm(MockWithHistory(TestData.PerformancePoint(lifeStrategy: null)));

        await vm.InitializeAsync();

        Assert.Single(vm.ROIC_Series);
        Assert.Empty(vm.LifeStrategySeries);
    }

    [Fact]
    public async Task InitializeAsync_WhenMsciWorldIsNull_ExcludedFromSeries()
    {
        var vm = CreateVm(MockWithHistory(TestData.PerformancePoint(msciWorld: null)));

        await vm.InitializeAsync();

        Assert.Single(vm.ROIC_Series);
        Assert.Empty(vm.MsciWorldSeries);
    }

    // ── ReloadAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task ReloadAsync_AfterLoad_ExposesNewDataAndNotifies()
    {
        var mock = MockWithHistory(TestData.PerformancePoint(new DateOnly(2025, 1, 1)));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();
        mock.Setup(s => s.GetIndexedHistoryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([TestData.PerformancePoint(new DateOnly(2025, 1, 1)), TestData.PerformancePoint(new DateOnly(2025, 1, 2))]);
        var notified = 0;
        vm.DataChanged += () => notified++;

        await vm.ReloadAsync();

        Assert.Equal(2, vm.ROIC_Series.Count);
        Assert.Equal(1, vm.DataVersion);
        Assert.Equal(1, notified);
        Assert.False(vm.IsLoading);
    }

    [Fact]
    public async Task ReloadAsync_BeforeFirstLoad_DoesNothing()
    {
        var mock = MockWithHistory();
        var vm = CreateVm(mock);

        await vm.ReloadAsync();

        mock.Verify(s => s.GetIndexedHistoryAsync(It.IsAny<CancellationToken>()), Times.Never);
        Assert.Equal(0, vm.DataVersion);
    }

    [Fact]
    public async Task ReloadAsync_WhenItFails_KeepsTheDataAndThrows()
    {
        var mock = MockWithHistory(TestData.PerformancePoint(new DateOnly(2025, 1, 1)));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();
        mock.Setup(s => s.GetIndexedHistoryAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException("indisponible"));

        await Assert.ThrowsAsync<HttpRequestException>(() => vm.ReloadAsync());

        Assert.Single(vm.ROIC_Series);
        Assert.Equal(0, vm.DataVersion);
    }
}

using InvestissementsDashboard.Client.Model;
using InvestissementsDashboard.Client.Services;
using InvestissementsDashboard.Client.Tests.Helpers;
using InvestissementsDashboard.Client.ViewModels;
using InvestissementsDashboard.Shared.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace InvestissementsDashboard.Client.Tests.ViewModels;

public class DashboardViewModelTests
{
    private static readonly Mock<ILocalizationService> _locMock = CreateLocMock();

    private static Mock<ILocalizationService> CreateLocMock()
    {
        var mock = new Mock<ILocalizationService>();
        mock.Setup(l => l.Translate(It.IsAny<string>())).Returns((string k) => k);
        return mock;
    }

    private static DashboardViewModel CreateVm(Mock<IPortfolioService> mock, ILogger<DashboardViewModel>? logger = null) =>
        new(mock.Object, _locMock.Object, new PanelDistributionService(_locMock.Object), logger ?? NullLogger<DashboardViewModel>.Instance);

    private static void VerifyLogged(Mock<ILogger<DashboardViewModel>> logger, LogLevel level) =>
        logger.Verify(l => l.Log(level, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<Exception?>(),
            (Func<It.IsAnyType, Exception?, string>)It.IsAny<object>()), Times.Once);

    [Fact]
    public async Task InitializeAsync_WhenGeographyFails_LogsWarningAndLoadsTheRest()
    {
        var mock = MockWithAssets(TestData.Asset(id: 1, assetClass: "Stocks", currentTotal: 1_000m));
        mock.Setup(s => s.GetGeographyDistributionAsync("Bonds", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Api unreachable"));
        var logger = new Mock<ILogger<DashboardViewModel>>();
        var vm = CreateVm(mock, logger.Object);

        await vm.InitializeAsync();

        Assert.Null(vm.ErrorMessage);
        Assert.Empty(vm.GetGeographyForClass("Bonds"));
        VerifyLogged(logger, LogLevel.Warning);
    }

    [Fact]
    public async Task InitializeAsync_WhenAssetsFail_LogsErrorAndSetsErrorMessage()
    {
        var mock = new Mock<IPortfolioService>();
        mock.Setup(s => s.GetAssetsAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException("Api unreachable"));
        var logger = new Mock<ILogger<DashboardViewModel>>();
        var vm = CreateVm(mock, logger.Object);

        await vm.InitializeAsync();

        Assert.NotNull(vm.ErrorMessage);
        VerifyLogged(logger, LogLevel.Error);
    }

    private static Mock<IPortfolioService> MockWithAssets(params AssetDto[] assets)
    {
        var mock = new Mock<IPortfolioService>();
        mock.Setup(s => s.GetAssetsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(assets);
        mock.Setup(s => s.GetLastSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((SnapshotDto?)null);
        mock.Setup(s => s.GetMetricsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((PortfolioMetricsDto?)null);
        mock.Setup(s => s.GetSnapshotHistoryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<SnapshotDto>)[]);
        mock.Setup(s => s.GetIndexedHistoryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<PerformancePointDto>)[]);
        mock.Setup(s => s.GetGeographyDistributionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<DistributionDto>)[]);
        mock.Setup(s => s.GetSectorDistributionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<DistributionDto>)[]);
        mock.Setup(s => s.GetAssetTypeReferenceAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.DefaultAssetTypeReference);
        return mock;
    }

    private static Mock<IPortfolioService> MockWithMetrics(PortfolioMetricsDto metrics)
    {
        var mock = new Mock<IPortfolioService>();
        mock.Setup(s => s.GetAssetsAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        mock.Setup(s => s.GetLastSnapshotAsync(It.IsAny<CancellationToken>())).ReturnsAsync((SnapshotDto?)null);
        mock.Setup(s => s.GetMetricsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(metrics);
        mock.Setup(s => s.GetSnapshotHistoryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<SnapshotDto>)[]);
        mock.Setup(s => s.GetIndexedHistoryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<PerformancePointDto>)[]);
        mock.Setup(s => s.GetGeographyDistributionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<DistributionDto>)[]);
        mock.Setup(s => s.GetSectorDistributionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<DistributionDto>)[]);
        mock.Setup(s => s.GetAssetTypeReferenceAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.DefaultAssetTypeReference);
        return mock;
    }

    private static Mock<IPortfolioService> MockWithHistory(params SnapshotDto[] history)
    {
        var mock = new Mock<IPortfolioService>();
        mock.Setup(s => s.GetAssetsAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        mock.Setup(s => s.GetLastSnapshotAsync(It.IsAny<CancellationToken>())).ReturnsAsync((SnapshotDto?)null);
        mock.Setup(s => s.GetMetricsAsync(It.IsAny<CancellationToken>())).ReturnsAsync((PortfolioMetricsDto?)null);
        mock.Setup(s => s.GetSnapshotHistoryAsync(It.IsAny<CancellationToken>())).ReturnsAsync(history);
        mock.Setup(s => s.GetIndexedHistoryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<PerformancePointDto>)[]);
        mock.Setup(s => s.GetGeographyDistributionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<DistributionDto>)[]);
        mock.Setup(s => s.GetSectorDistributionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<DistributionDto>)[]);
        mock.Setup(s => s.GetAssetTypeReferenceAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.DefaultAssetTypeReference);
        return mock;
    }

    private static Mock<IPortfolioService> MockWithPerformanceHistory(params PerformancePointDto[] history)
    {
        var mock = new Mock<IPortfolioService>();
        mock.Setup(s => s.GetAssetsAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        mock.Setup(s => s.GetLastSnapshotAsync(It.IsAny<CancellationToken>())).ReturnsAsync((SnapshotDto?)null);
        mock.Setup(s => s.GetMetricsAsync(It.IsAny<CancellationToken>())).ReturnsAsync((PortfolioMetricsDto?)null);
        mock.Setup(s => s.GetSnapshotHistoryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<SnapshotDto>)[]);
        mock.Setup(s => s.GetIndexedHistoryAsync(It.IsAny<CancellationToken>())).ReturnsAsync(history);
        mock.Setup(s => s.GetGeographyDistributionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<DistributionDto>)[]);
        mock.Setup(s => s.GetSectorDistributionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<DistributionDto>)[]);
        mock.Setup(s => s.GetAssetTypeReferenceAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.DefaultAssetTypeReference);
        return mock;
    }

    // ── InitializeAsync ───────────────────────────────────────────────────────

    [Fact]
    public async Task InitializeAsync_WhenServiceReturnsData_PopulatesAssetsAndSetsLoadingFalse()
    {
        var mock = MockWithAssets(TestData.Asset());
        var vm   = CreateVm(mock);

        await vm.InitializeAsync();

        Assert.Equal(1, vm.AssetCount);
        Assert.False(vm.IsLoading);
        Assert.Null(vm.ErrorMessage);
    }

    [Fact]
    public async Task AssetCount_ExcludesAssetsWithZeroCurrentTotal()
    {
        var mock = MockWithAssets(
            TestData.Asset(currentTotal: 1_000m),
            TestData.Asset(currentTotal: 0m),
            TestData.Asset(currentTotal: 500m));
        var vm = CreateVm(mock);

        await vm.InitializeAsync();

        Assert.Equal(2, vm.AssetCount);
    }

    [Fact]
    public async Task InitializeAsync_WhenServiceThrows_SetsErrorMessageAndLoadingFalse()
    {
        var mock = new Mock<IPortfolioService>();
        mock.Setup(s => s.GetAssetsAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Service indisponible"));
        var vm = CreateVm(mock);

        await vm.InitializeAsync();

        Assert.NotNull(vm.ErrorMessage);
        Assert.False(vm.IsLoading);
    }

    [Fact]
    public async Task InitializeAsync_WhenAlreadyLoaded_DoesNotCallServiceAgain()
    {
        var mock = MockWithAssets(TestData.Asset());
        var vm   = CreateVm(mock);

        await vm.InitializeAsync();
        await vm.InitializeAsync();

        mock.Verify(s => s.GetAssetsAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // ── GetDistribution ───────────────────────────────────────────────────────

    [Fact]
    public async Task GetDistribution_WhenAssetClassLevel0_GroupsByAssetClass()
    {
        var mock = MockWithAssets(
            TestData.Asset(assetClass: "Stocks", currentTotal: 6_000m),
            TestData.Asset(assetClass: "Bonds",  currentTotal: 4_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        var distribution = vm.GetDistribution(vm.AssetClassPanel);

        Assert.Equal(2, distribution.Count);
        Assert.Contains(distribution, d => d.Name == "Stocks");
        Assert.Contains(distribution, d => d.Name == "Bonds");
    }

    [Fact]
    public async Task GetDistribution_WhenAssetClassLevel1AfterDrillDown_FiltersByClassAndGroupsByType()
    {
        var mock = MockWithAssets(
            TestData.Asset(assetClass: "Stocks", assetType: "ETF_Stocks", currentTotal: 6_000m),
            TestData.Asset(assetClass: "Stocks", assetType: "Stock",       currentTotal: 4_000m),
            TestData.Asset(assetClass: "Bonds",  assetType: "ETF_Bunds",   currentTotal: 2_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();
        vm.AssetClassPanel.DrillDown("Stocks");

        var distribution = vm.GetDistribution(vm.AssetClassPanel);

        Assert.Equal(2, distribution.Count);
        Assert.All(distribution, d => Assert.NotEqual("ETF_Bunds", d.Name));
    }

    [Fact]
    public async Task GetDistribution_WhenRiskLevel0_GroupsByRisk()
    {
        var mock = MockWithAssets(
            TestData.Asset(risk: 1, currentTotal: 3_000m),
            TestData.Asset(risk: 3, currentTotal: 7_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        var distribution = vm.GetDistribution(vm.RiskPanel);

        Assert.Equal(2, distribution.Count);
        Assert.Contains(distribution, d => d.Name == "1");
        Assert.Contains(distribution, d => d.Name == "3");
    }

    [Fact]
    public async Task GetDistribution_WeightsSumTo100()
    {
        var mock = MockWithAssets(
            TestData.Asset(name: "A", currentTotal: 3_000m),
            TestData.Asset(name: "B", currentTotal: 7_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        var total = vm.GetDistribution(vm.AssetClassPanel).Sum(d => d.Weight);

        Assert.Equal(100m, total, precision: 2);
    }

    // ── GetAssetsForPanel ─────────────────────────────────────────────────────

    [Fact]
    public async Task GetAssetsForPanel_WhenNotAtLeafLevel_ReturnsEmpty()
    {
        var mock = MockWithAssets(TestData.Asset());
        var vm   = CreateVm(mock);
        await vm.InitializeAsync();

        var result = vm.GetAssetsForPanel(vm.AssetClassPanel); // Level 0

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetAssetsForPanel_WhenAssetClassLeaf_ReturnsOnlyMatchingAssets()
    {
        var mock = MockWithAssets(
            TestData.Asset(name: "A", assetClass: "Stocks", assetType: "ETF_Stocks", currentTotal: 1_000m),
            TestData.Asset(name: "B", assetClass: "Bonds",  assetType: "ETF_Bunds",  currentTotal: 500m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();
        vm.AssetClassPanel.DrillDown("Stocks");
        vm.AssetClassPanel.DrillDown("ETF_Stocks");

        var result = vm.GetAssetsForPanel(vm.AssetClassPanel);

        Assert.Single(result);
        Assert.Equal("A", result[0].Name);
    }

    [Fact]
    public async Task GetAssetsForPanel_WhenRiskLeaf_ReturnsOnlyAssetsWithSelectedRisk()
    {
        var mock = MockWithAssets(
            TestData.Asset(name: "Risk3", risk: 3, currentTotal: 1_000m),
            TestData.Asset(name: "Risk1", risk: 1, currentTotal: 500m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();
        vm.RiskPanel.DrillDown("3");

        var result = vm.GetAssetsForPanel(vm.RiskPanel);

        Assert.Single(result);
        Assert.Equal("Risk3", result[0].Name);
    }

    [Fact]
    public async Task GetAssetsForPanel_WhenSupportTypeLeaf_ReturnsOnlyMatchingAssets()
    {
        var mock = MockWithAssets(
            TestData.Asset(name: "A", supportType: "PEA", support: "PEA TR",         currentTotal: 2_000m),
            TestData.Asset(name: "B", supportType: "CTO", support: "Trade Republic",  currentTotal: 1_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();
        vm.SupportTypePanel.DrillDown("PEA");
        vm.SupportTypePanel.DrillDown("PEA TR");

        var result = vm.GetAssetsForPanel(vm.SupportTypePanel);

        Assert.Single(result);
        Assert.Equal("A", result[0].Name);
    }

    // ── PortfolioRoi + AverageRisk (proxy vers API metrics) ──────────────────

    [Fact]
    public async Task PortfolioRoiOnCapitalEngaged_WhenMetricsIsNull_IsNull()
    {
        var vm = CreateVm(MockWithAssets());
        await vm.InitializeAsync();

        Assert.Null(vm.PortfolioRoiOnCapitalEngaged);
    }

    [Fact]
    public async Task PortfolioRoiOnCapitalEngaged_ExposesValueFromMetrics()
    {
        var vm = CreateVm(MockWithMetrics(new PortfolioMetricsDto(9.09m, 2.5m)));
        await vm.InitializeAsync();

        Assert.Equal(9.09m, vm.PortfolioRoiOnCapitalEngaged);
    }

    [Fact]
    public async Task AverageRisk_WhenMetricsIsNull_IsNull()
    {
        var vm = CreateVm(MockWithAssets());
        await vm.InitializeAsync();

        Assert.Null(vm.AverageRisk);
    }

    [Fact]
    public async Task AverageRisk_ExposesValueFromMetrics()
    {
        var vm = CreateVm(MockWithMetrics(new PortfolioMetricsDto(null, 2.3m)));
        await vm.InitializeAsync();

        Assert.Equal(2.3m, vm.AverageRisk);
    }

    // ── IsLeafLevel ───────────────────────────────────────────────────────────

    [Fact]
    public void IsLeafLevel_WhenAssetClassLevel2AndToggleOff_ReturnsTrue()
    {
        var vm = CreateVm(new Mock<IPortfolioService>());
        vm.AssetClassPanel.DrillDown("Stocks");
        vm.AssetClassPanel.DrillDown("ETF_Stocks");

        Assert.True(vm.IsLeafLevel(vm.AssetClassPanel));
    }

    [Fact]
    public void IsLeafLevel_WhenAssetClassLevel2EtfStocksAndToggleOn_ReturnsFalse()
    {
        var vm = CreateVm(new Mock<IPortfolioService>());
        vm.AssetClassPanel.DrillDown("Stocks");
        vm.AssetClassPanel.DrillDown("ETF_Stocks");
        vm.EtfStocksGroupByInformation = true;

        Assert.False(vm.IsLeafLevel(vm.AssetClassPanel));
    }

    [Fact]
    public void IsLeafLevel_WhenAssetClassLevel3AndToggleOn_ReturnsTrue()
    {
        var vm = CreateVm(new Mock<IPortfolioService>());
        vm.AssetClassPanel.DrillDown("Stocks");
        vm.AssetClassPanel.DrillDown("ETF_Stocks");
        vm.AssetClassPanel.DrillDown("World");
        vm.EtfStocksGroupByInformation = true;

        Assert.True(vm.IsLeafLevel(vm.AssetClassPanel));
    }

    [Fact]
    public void IsLeafLevel_WhenOtherAssetTypeLevel2AndToggleOn_ReturnsTrue()
    {
        var vm = CreateVm(new Mock<IPortfolioService>());
        vm.AssetClassPanel.DrillDown("Stocks");
        vm.AssetClassPanel.DrillDown("Stock");
        vm.EtfStocksGroupByInformation = true;

        // Toggle only applies to ETF_Stocks — other types remain leaf at level 2
        Assert.True(vm.IsLeafLevel(vm.AssetClassPanel));
    }

    [Fact]
    public void IsLeafLevel_WhenRiskLevel1_ReturnsTrue()
    {
        var vm = CreateVm(new Mock<IPortfolioService>());
        vm.RiskPanel.DrillDown("3");

        Assert.True(vm.IsLeafLevel(vm.RiskPanel));
    }

    // ── GetDistribution ETF grouping ──────────────────────────────────────────

    [Fact]
    public async Task GetDistribution_WhenEtfStocksLevel2AndToggleOn_GroupsByInformation()
    {
        var mock = MockWithAssets(
            TestData.Asset(name: "MSCI World",    assetClass: "Stocks", assetType: "ETF_Stocks", information: "World",  currentTotal: 6_000m),
            TestData.Asset(name: "Stoxx 600",     assetClass: "Stocks", assetType: "ETF_Stocks", information: "Europe", currentTotal: 3_000m),
            TestData.Asset(name: "Hydrogen",      assetClass: "Stocks", assetType: "ETF_Stocks", information: "Europe", currentTotal: 1_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();
        vm.AssetClassPanel.DrillDown("Stocks");
        vm.AssetClassPanel.DrillDown("ETF_Stocks");
        vm.EtfStocksGroupByInformation = true;

        var distribution = vm.GetDistribution(vm.AssetClassPanel);

        Assert.Equal(2, distribution.Count);
        Assert.Contains(distribution, d => d.Name == "World");
        Assert.Contains(distribution, d => d.Name == "Europe");
    }

    [Fact]
    public async Task GetDistribution_WhenEtfStocksLevel2AndToggleOff_GroupsByName()
    {
        var mock = MockWithAssets(
            TestData.Asset(name: "MSCI World", assetClass: "Stocks", assetType: "ETF_Stocks", information: "World",  currentTotal: 6_000m),
            TestData.Asset(name: "Stoxx 600",  assetClass: "Stocks", assetType: "ETF_Stocks", information: "Europe", currentTotal: 3_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();
        vm.AssetClassPanel.DrillDown("Stocks");
        vm.AssetClassPanel.DrillDown("ETF_Stocks");
        vm.EtfStocksGroupByInformation = false;

        var distribution = vm.GetDistribution(vm.AssetClassPanel);

        Assert.Equal(2, distribution.Count);
        Assert.Contains(distribution, d => d.Name == "MSCI World");
        Assert.Contains(distribution, d => d.Name == "Stoxx 600");
    }

    [Fact]
    public async Task GetDistribution_WhenEtfStocksLevel3AndToggleOn_GroupsByName()
    {
        var mock = MockWithAssets(
            TestData.Asset(name: "MSCI World",  assetClass: "Stocks", assetType: "ETF_Stocks", information: "World",  currentTotal: 6_000m),
            TestData.Asset(name: "World Small", assetClass: "Stocks", assetType: "ETF_Stocks", information: "World",  currentTotal: 2_000m),
            TestData.Asset(name: "Stoxx 600",   assetClass: "Stocks", assetType: "ETF_Stocks", information: "Europe", currentTotal: 3_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();
        vm.AssetClassPanel.DrillDown("Stocks");
        vm.AssetClassPanel.DrillDown("ETF_Stocks");
        vm.AssetClassPanel.DrillDown("World");
        vm.EtfStocksGroupByInformation = true;

        var distribution = vm.GetDistribution(vm.AssetClassPanel);

        Assert.Equal(2, distribution.Count);
        Assert.Contains(distribution, d => d.Name == "MSCI World");
        Assert.Contains(distribution, d => d.Name == "World Small");
        Assert.DoesNotContain(distribution, d => d.Name == "Stoxx 600");
    }

    // ── GetSectorForClass ─────────────────────────────────────────────────────

    [Fact]
    public async Task GetSectorForClass_ReturnsTheApiDistributionOfThatClass()
    {
        var mock = MockWithAssets();
        mock.Setup(s => s.GetSectorDistributionAsync("Stocks", It.IsAny<CancellationToken>()))
            .ReturnsAsync([new DistributionDto("Technology", 6_000m, 60m), new DistributionDto("Finance", 4_000m, 40m)]);
        mock.Setup(s => s.GetSectorDistributionAsync("Bonds", It.IsAny<CancellationToken>()))
            .ReturnsAsync([new DistributionDto("Sovereign", 2_000m, 100m)]);
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        var stocks = vm.GetSectorForClass("Stocks");
        var bonds  = vm.GetSectorForClass("Bonds");

        Assert.Equal(["Technology", "Finance"], stocks.Select(d => d.Name));
        Assert.Equal([6_000m, 4_000m], stocks.Select(d => d.CurrentTotal));
        Assert.Equal([60m, 40m], stocks.Select(d => d.Weight));
        Assert.Equal("Sovereign", Assert.Single(bonds).Name);
    }

    [Fact]
    public async Task GetSectorForClass_TranslatesTheLabelButKeepsTheNameForDrillDown()
    {
        var loc = new Mock<ILocalizationService>();
        loc.Setup(l => l.Translate(It.IsAny<string>())).Returns((string k) => k == "Technology" ? "Technologie" : k);
        var mock = MockWithAssets();
        mock.Setup(s => s.GetSectorDistributionAsync("Stocks", It.IsAny<CancellationToken>()))
            .ReturnsAsync([new DistributionDto("Technology", 6_000m, 100m)]);
        var vm = new DashboardViewModel(mock.Object, loc.Object, new PanelDistributionService(loc.Object), NullLogger<DashboardViewModel>.Instance);
        await vm.InitializeAsync();

        var sector = Assert.Single(vm.GetSectorForClass("Stocks"));

        Assert.Equal("Technology", sector.Name);
        Assert.Equal("Technologie", sector.Label);
    }

    [Fact]
    public async Task InitializeAsync_WhenSectorsFail_LogsWarningAndLoadsTheRest()
    {
        var mock = MockWithAssets(TestData.Asset(id: 1, assetClass: "Stocks", currentTotal: 1_000m));
        mock.Setup(s => s.GetSectorDistributionAsync("Stocks", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Api unreachable"));
        var logger = new Mock<ILogger<DashboardViewModel>>();
        var vm = CreateVm(mock, logger.Object);

        await vm.InitializeAsync();

        Assert.Null(vm.ErrorMessage);
        Assert.Empty(vm.GetSectorForClass("Stocks"));
        Assert.Equal(1, vm.AssetCount);
        VerifyLogged(logger, LogLevel.Warning);
    }

    // ── GetAssetsForZone / GetZoneCoefficients ────────────────────────────────

    [Fact]
    public async Task GetAssetsForZone_MatchesExactZoneNotSubstring()
    {
        var mock = MockWithAssets(
            TestData.Asset(id: 1, name: "India Fund",   assetClass: "Stocks", geography: "Inde : 100%",          currentTotal: 1_000m),
            TestData.Asset(id: 2, name: "Indexed Fund",  assetClass: "Stocks", geography: "Indépendance : 100%", currentTotal: 2_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        var result = vm.GetAssetsForZone("Stocks", "Inde");

        Assert.Single(result);
        Assert.Equal("India Fund", result[0].Name);
    }

    [Fact]
    public async Task GetAssetsForZone_ExcludesTypeNotGeoSectorEligible()
    {
        var mock = MockWithAssets(
            TestData.Asset(id: 1, assetClass: "Bonds", assetType: "MarketBonds", geography: "Europe : 100%", currentTotal: 4_000m),
            TestData.Asset(id: 2, assetClass: "Bonds", assetType: "ETF_Bunds",   geography: "Europe : 100%", currentTotal: 2_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        var result = vm.GetAssetsForZone("Bonds", "Europe");

        Assert.Single(result);
        Assert.Equal(4_000m, result[0].CurrentTotal);
    }

    [Fact]
    public async Task GetZoneCoefficients_ReturnsPctForMatchingAssets()
    {
        var mock = MockWithAssets(
            TestData.Asset(id: 1, assetClass: "Stocks", geography: "USA : 41% - Europe : 24%", currentTotal: 1_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        var result = vm.GetZoneCoefficients("Stocks", "USA");

        Assert.Equal(0.41m, result[1]);
    }

    // ── GetAssetsForSector / GetSectorCoefficients ────────────────────────────

    [Fact]
    public async Task GetSectorCoefficients_ReturnsPctForMatchingAssets()
    {
        var mock = MockWithAssets(
            TestData.Asset(id: 1, assetClass: "Stocks", sector: "Technology : 15% - Financial : 19%", currentTotal: 1_000m),
            TestData.Asset(id: 2, assetClass: "Stocks", sector: "Financial",                          currentTotal: 500m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        var result = vm.GetSectorCoefficients("Stocks", "Financial");

        Assert.Equal(0.19m, result[1]);
        Assert.Equal(1m,    result[2]);
    }

    [Fact]
    public async Task GetAssetsForSector_FiltersAssetsByClassAndSector()
    {
        var mock = MockWithAssets(
            TestData.Asset(name: "A", assetClass: "Stocks", sector: "Technology", currentTotal: 6_000m),
            TestData.Asset(name: "B", assetClass: "Stocks", sector: "Finance",    currentTotal: 4_000m),
            TestData.Asset(name: "C", assetClass: "Bonds",  sector: "Technology", currentTotal: 2_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        var result = vm.GetAssetsForSector("Stocks", "Technology");

        Assert.Single(result);
        Assert.Equal("A", result[0].Name);
    }

    [Fact]
    public async Task GetAssetsForSector_ExcludesTypeNotGeoSectorEligible()
    {
        var mock = MockWithAssets(
            TestData.Asset(id: 1, assetClass: "Bonds", assetType: "MarketBonds", sector: "Sovereign", currentTotal: 4_000m),
            TestData.Asset(id: 2, assetClass: "Bonds", assetType: "ETF_Bunds",   sector: "Sovereign", currentTotal: 2_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        var result = vm.GetAssetsForSector("Bonds", "Sovereign");

        Assert.Single(result);
        Assert.Equal(4_000m, result[0].CurrentTotal);
    }

    [Fact]
    public async Task GetAssetsForSector_IsSortedByCurrentTotalDescending()
    {
        var mock = MockWithAssets(
            TestData.Asset(name: "Small", assetClass: "Stocks", sector: "Technology", currentTotal: 1_000m),
            TestData.Asset(name: "Large", assetClass: "Stocks", sector: "Technology", currentTotal: 5_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        var result = vm.GetAssetsForSector("Stocks", "Technology");

        Assert.Equal("Large", result[0].Name);
        Assert.Equal("Small", result[1].Name);
    }

    [Fact]
    public async Task GetAssetsForPanel_WhenEtfGroupedAtLevel3_FiltersAssetsByInformationGroup()
    {
        var mock = MockWithAssets(
            TestData.Asset(name: "MSCI World",  assetClass: "Stocks", assetType: "ETF_Stocks", information: "World",  currentTotal: 6_000m),
            TestData.Asset(name: "World Small", assetClass: "Stocks", assetType: "ETF_Stocks", information: "World",  currentTotal: 2_000m),
            TestData.Asset(name: "Stoxx 600",   assetClass: "Stocks", assetType: "ETF_Stocks", information: "Europe", currentTotal: 3_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();
        vm.AssetClassPanel.DrillDown("Stocks");
        vm.AssetClassPanel.DrillDown("ETF_Stocks");
        vm.AssetClassPanel.DrillDown("World");
        vm.EtfStocksGroupByInformation = true;

        var result = vm.GetAssetsForPanel(vm.AssetClassPanel);

        Assert.Equal(2, result.Count);
        Assert.All(result, a => Assert.Equal("World", a.Information));
        Assert.DoesNotContain(result, a => a.Name == "Stoxx 600");
    }

    // ── DailyROICapitalEngagedVariation / WeeklyROITotalPurchasesVariation ──────

    [Fact]
    public async Task DailyROICapitalEngagedVariation_WhenTwoEntries_ReturnsRoicChange()
    {
        // (103.20 - 100.00) / 100.00 * 100 = 3.20 %
        var mock = MockWithPerformanceHistory(
            new PerformancePointDto(new DateOnly(2026, 5, 19), 100.00m, null, null),
            new PerformancePointDto(new DateOnly(2026, 5, 20), 103.20m, null, null));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        Assert.Equal(3.20m, vm.DailyROICapitalEngagedVariation);
    }

    [Fact]
    public async Task DailyROICapitalEngagedVariation_WhenReferenceRoicIsZero_ReturnsNull()
    {
        var mock = MockWithPerformanceHistory(
            new PerformancePointDto(new DateOnly(2026, 5, 19), 0m, null, null),
            new PerformancePointDto(new DateOnly(2026, 5, 20), 103.20m, null, null));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        Assert.Null(vm.DailyROICapitalEngagedVariation);
    }

    [Fact]
    public async Task WeeklyROICapitalEngagedVariation_WhenEntryExactlySevenDaysBack_ReturnsRoicChange()
    {
        var mock = MockWithPerformanceHistory(
            new PerformancePointDto(new DateOnly(2026, 5, 13), 100.00m, null, null),
            new PerformancePointDto(new DateOnly(2026, 5, 17), 101.50m, null, null),
            new PerformancePointDto(new DateOnly(2026, 5, 20), 100.00m, null, null));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        Assert.Equal(0m, vm.WeeklyROICapitalEngagedVariation);
    }

    // ── DailyVariationPercent / WeeklyVariationPercent ────────────────────────

    [Fact]
    public async Task DailyVariationPercent_WhenHistoryEmpty_ReturnsNull()
    {
        var mock = MockWithHistory();
        var vm   = CreateVm(mock);
        await vm.InitializeAsync();

        Assert.Null(vm.DailyVariationPercent);
    }

    [Fact]
    public async Task DailyVariationPercent_WhenOnlyOneEntry_ReturnsNull()
    {
        var mock = MockWithHistory(TestData.Snapshot(date: new DateOnly(2026, 5, 19), netCapital: 50_000m));
        var vm   = CreateVm(mock);
        await vm.InitializeAsync();

        Assert.Null(vm.DailyVariationPercent);
    }

    [Fact]
    public async Task DailyVariationPercent_WhenTwoEntries_ReturnsCorrectPercent()
    {
        var mock = MockWithHistory(
            TestData.Snapshot(date: new DateOnly(2026, 5, 19), netCapital: 50_000m),
            TestData.Snapshot(date: new DateOnly(2026, 5, 20), netCapital: 51_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        Assert.Equal(2m, vm.DailyVariationPercent);
    }

    [Fact]
    public async Task DailyVariationPercent_WhenPreviousTotalIsZero_ReturnsNull()
    {
        var mock = MockWithHistory(
            TestData.Snapshot(date: new DateOnly(2026, 5, 19), netCapital: 0m),
            TestData.Snapshot(date: new DateOnly(2026, 5, 20), netCapital: 51_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        Assert.Null(vm.DailyVariationPercent);
    }

    [Fact]
    public async Task WeeklyVariationPercent_WhenEntryExactlySevenDaysBack_ReturnsCorrectPercent()
    {
        var mock = MockWithHistory(
            TestData.Snapshot(date: new DateOnly(2026, 5, 13), netCapital: 50_000m),
            TestData.Snapshot(date: new DateOnly(2026, 5, 17), netCapital: 51_000m),
            TestData.Snapshot(date: new DateOnly(2026, 5, 20), netCapital: 52_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        // ref = 2026-05-13 (≤ 2026-05-20 − 7j = 2026-05-13), last = 52_000
        Assert.Equal(4m, vm.WeeklyVariationPercent);
    }

    [Fact]
    public async Task WeeklyVariationPercent_WhenNoEntrySevenDaysBack_ReturnsNull()
    {
        var mock = MockWithHistory(
            TestData.Snapshot(date: new DateOnly(2026, 5, 15), netCapital: 50_000m),
            TestData.Snapshot(date: new DateOnly(2026, 5, 20), netCapital: 52_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        // aucune entrée ≤ 2026-05-20 − 7j = 2026-05-13
        Assert.Null(vm.WeeklyVariationPercent);
    }

    // ── MonthlyVariationPercent / YearlyVariationPercent ──────────────────────

    [Fact]
    public async Task MonthlyVariationPercent_WhenEntryThirtyDaysBack_ReturnsCorrectPercent()
    {
        var mock = MockWithHistory(
            TestData.Snapshot(date: new DateOnly(2026, 4, 20), netCapital: 50_000m),
            TestData.Snapshot(date: new DateOnly(2026, 5,  5), netCapital: 51_000m),
            TestData.Snapshot(date: new DateOnly(2026, 5, 20), netCapital: 55_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        // ref = 2026-04-20 (≤ 2026-05-20 − 30j = 2026-04-20), last = 55_000 → +10 %
        Assert.Equal(10m, vm.MonthlyVariationPercent);
    }

    [Fact]
    public async Task MonthlyVariationPercent_WhenNoEntryThirtyDaysBack_ReturnsNull()
    {
        var mock = MockWithHistory(
            TestData.Snapshot(date: new DateOnly(2026, 5,  5), netCapital: 50_000m),
            TestData.Snapshot(date: new DateOnly(2026, 5, 20), netCapital: 55_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        Assert.Null(vm.MonthlyVariationPercent);
    }

    [Fact]
    public async Task YearlyVariationPercent_WhenEntryOneYearBack_ReturnsCorrectPercent()
    {
        var mock = MockWithHistory(
            TestData.Snapshot(date: new DateOnly(2025, 5, 20), netCapital: 40_000m),
            TestData.Snapshot(date: new DateOnly(2026, 5, 20), netCapital: 52_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        // ref = 2025-05-20 (≤ 2026-05-20 − 365j), last = 52_000 → +30 %
        Assert.Equal(30m, vm.YearlyVariationPercent);
    }

    // ── YtdVariationPercent (référence = 1er snapshot de l'année courante) ─────

    [Fact]
    public async Task YtdVariationPercent_UsesFirstSnapshotOfCurrentYear()
    {
        var mock = MockWithHistory(
            TestData.Snapshot(date: new DateOnly(2025, 12, 31), netCapital: 30_000m),
            TestData.Snapshot(date: new DateOnly(2026,  1,  2), netCapital: 40_000m),
            TestData.Snapshot(date: new DateOnly(2026,  3, 15), netCapital: 45_000m),
            TestData.Snapshot(date: new DateOnly(2026,  5, 20), netCapital: 48_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        // ref = 2026-01-02 (1er snapshot de 2026), last = 48_000 → +20 %
        Assert.Equal(20m, vm.YtdVariationPercent);
    }

    [Fact]
    public async Task YtdVariationPercent_WhenSingleSnapshotInYear_ReturnsZero()
    {
        var mock = MockWithHistory(
            TestData.Snapshot(date: new DateOnly(2025, 12, 31), netCapital: 30_000m),
            TestData.Snapshot(date: new DateOnly(2026,  5, 20), netCapital: 48_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        // un seul snapshot en 2026 → référence == dernier → 0 %
        Assert.Equal(0m, vm.YtdVariationPercent);
    }

    [Fact]
    public async Task YtdROICapitalEngagedVariation_UsesFirstSnapshotOfCurrentYear()
    {
        var mock = MockWithPerformanceHistory(
            new PerformancePointDto(new DateOnly(2026, 1,  2), 100.00m, null, null),
            new PerformancePointDto(new DateOnly(2026, 5, 20), 150.00m, null, null));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        // (150.00 - 100.00) / 100.00 * 100 = 50 %
        Assert.Equal(50m, vm.YtdROICapitalEngagedVariation);
    }

    // ── Drill-down state ──────────────────────────────────────────────────────

    private static DashboardViewModel CreateEmptyVm() => CreateVm(new Mock<IPortfolioService>());

    [Fact]
    public void ActivePanel_WhenNothingDrilledDown_IsNull()
    {
        var vm = CreateEmptyVm();

        Assert.Null(vm.ActivePanel);
        Assert.False(vm.HasActivePanel);
    }

    [Fact]
    public void DrillDown_WhenNotAtLeaf_MakesPanelActive()
    {
        var vm = CreateEmptyVm();

        vm.DrillDown(vm.SupportTypePanel, "PEA");

        Assert.Same(vm.SupportTypePanel, vm.ActivePanel);
        Assert.True(vm.HasActivePanel);
        Assert.Equal("PEA", vm.SupportTypePanel.Selected(0));
    }

    [Fact]
    public void DrillDown_WhenAtLeafLevel_DoesNothing()
    {
        var vm = CreateEmptyVm();
        vm.DrillDown(vm.RiskPanel, "3");

        vm.DrillDown(vm.RiskPanel, "4");

        Assert.Equal(1, vm.RiskPanel.Level);
        Assert.Equal("3", vm.RiskPanel.Selected(0));
    }

    [Fact]
    public void DrillDown_ResetsZoneAndSectorSelection()
    {
        var vm = CreateEmptyVm();
        vm.SelectZone("Europe");

        vm.DrillDown(vm.AssetClassPanel, "Stocks");

        Assert.Null(vm.SelectedZone);
        Assert.Null(vm.SelectedSector);
    }

    [Fact]
    public void GoBack_WhenReturningToLevelZero_ClearsActivePanelAndSelection()
    {
        var vm = CreateEmptyVm();
        vm.DrillDown(vm.AssetClassPanel, "Stocks");
        vm.SelectSector("Technology");

        vm.GoBack(vm.AssetClassPanel);

        Assert.Null(vm.ActivePanel);
        Assert.Null(vm.SelectedSector);
    }

    [Fact]
    public void GoBack_WhenStillBelowRoot_KeepsPanelActive()
    {
        var vm = CreateEmptyVm();
        vm.DrillDown(vm.AssetClassPanel, "Stocks");
        vm.DrillDown(vm.AssetClassPanel, "ETF_Stocks");

        vm.GoBack(vm.AssetClassPanel);

        Assert.Same(vm.AssetClassPanel, vm.ActivePanel);
        Assert.Equal(1, vm.AssetClassPanel.Level);
    }

    [Fact]
    public void SelectZone_ClearsSector()
    {
        var vm = CreateEmptyVm();
        vm.SelectSector("Technology");

        vm.SelectZone("Europe");

        Assert.Equal("Europe", vm.SelectedZone);
        Assert.Null(vm.SelectedSector);
    }

    [Fact]
    public void SelectSector_ClearsZone()
    {
        var vm = CreateEmptyVm();
        vm.SelectZone("Europe");

        vm.SelectSector("Technology");

        Assert.Equal("Technology", vm.SelectedSector);
        Assert.Null(vm.SelectedZone);
    }

    [Fact]
    public void ClearGeographySelection_ClearsZoneAndSector()
    {
        var vm = CreateEmptyVm();
        vm.SelectZone("Europe");

        vm.ClearGeographySelection();

        Assert.Null(vm.SelectedZone);
        Assert.Null(vm.SelectedSector);
    }

    [Theory]
    [InlineData("Stocks", "Stocks")]
    [InlineData("Bonds", "Bonds")]
    [InlineData("Cash", null)]
    public void GeoClass_WhenAssetClassSelectedAtLevelOne_ReturnsOnlyStocksOrBonds(string selected, string? expected)
    {
        var vm = CreateEmptyVm();
        vm.DrillDown(vm.AssetClassPanel, selected);

        Assert.Equal(expected, vm.GeoClass);
    }

    [Fact]
    public void GeoClass_WhenAtLevelTwo_IsNull()
    {
        var vm = CreateEmptyVm();
        vm.DrillDown(vm.AssetClassPanel, "Stocks");
        vm.DrillDown(vm.AssetClassPanel, "ETF_Stocks");

        Assert.Null(vm.GeoClass);
    }

    [Fact]
    public void GeoClass_WhenAnotherHierarchyIsActive_IsNull()
    {
        var vm = CreateEmptyVm();
        vm.DrillDown(vm.SupportTypePanel, "Stocks");

        Assert.Null(vm.GeoClass);
    }

    [Fact]
    public void ShowEtfGroupingToggle_WhenEtfStocksSelectedInAssetClass_IsTrue()
    {
        var vm = CreateEmptyVm();
        vm.DrillDown(vm.AssetClassPanel, "Stocks");
        vm.DrillDown(vm.AssetClassPanel, "ETF_Stocks");

        Assert.True(vm.ShowEtfGroupingToggle);
    }

    [Fact]
    public void ShowEtfGroupingToggle_WhenNothingDrilledDown_IsFalse()
    {
        Assert.False(CreateEmptyVm().ShowEtfGroupingToggle);
    }

    // ── Totals and titles ─────────────────────────────────────────────────────

    [Fact]
    public async Task GetDistributionTotal_ReturnsSumOfCurrentTotals()
    {
        var mock = MockWithAssets(
            TestData.Asset(assetClass: "Stocks", currentTotal: 1_000m),
            TestData.Asset(assetClass: "Bonds",  currentTotal: 3_000m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();

        Assert.Equal(4_000m, vm.GetDistributionTotal(vm.AssetClassPanel));
    }

    [Fact]
    public void GetDistributionTotal_WhenNoAssets_IsZero()
    {
        var vm = CreateEmptyVm();

        Assert.Equal(0m, vm.GetDistributionTotal(vm.AssetClassPanel));
    }

    [Fact]
    public void GetZonesTitle_FormatsLocalizedTemplateWithPanelTitle()
    {
        var loc = new Mock<ILocalizationService>();
        loc.Setup(l => l.Translate("Geo_ZonesTitle")).Returns("Zones — {0}");
        loc.Setup(l => l.Translate("Panel_AssetClass")).Returns("Classes");
        var vm = new DashboardViewModel(new Mock<IPortfolioService>().Object, loc.Object, new PanelDistributionService(loc.Object), NullLogger<DashboardViewModel>.Instance);

        Assert.Equal("Zones — Classes", vm.GetZonesTitle(vm.AssetClassPanel));
    }

    [Fact]
    public void GetSectorsTitle_FormatsLocalizedTemplateWithPanelTitle()
    {
        var loc = new Mock<ILocalizationService>();
        loc.Setup(l => l.Translate("Geo_SectorsTitle")).Returns("Secteurs — {0}");
        loc.Setup(l => l.Translate("Panel_AssetClass")).Returns("Classes");
        var vm = new DashboardViewModel(new Mock<IPortfolioService>().Object, loc.Object, new PanelDistributionService(loc.Object), NullLogger<DashboardViewModel>.Instance);

        Assert.Equal("Secteurs — Classes", vm.GetSectorsTitle(vm.AssetClassPanel));
    }

    [Theory]
    [InlineData(true,  "Classes — Europe")]
    [InlineData(false, "Classes — Technology")]
    public void GetSelectionTitle_UsesSelectedZoneOrSector(bool zoneSelected, string expected)
    {
        var loc = new Mock<ILocalizationService>();
        loc.Setup(l => l.Translate("Panel_SelectionTitle")).Returns("{0} — {1}");
        loc.Setup(l => l.Translate("Panel_AssetClass")).Returns("Classes");
        var vm = new DashboardViewModel(new Mock<IPortfolioService>().Object, loc.Object, new PanelDistributionService(loc.Object), NullLogger<DashboardViewModel>.Instance);
        if (zoneSelected) vm.SelectZone("Europe"); else vm.SelectSector("Technology");

        Assert.Equal(expected, vm.GetSelectionTitle(vm.AssetClassPanel));
    }

    // ── ReloadAsync ──────────────────────────────

    [Fact]
    public async Task ReloadAsync_AfterLoad_ExposesNewDataAndNotifiesWithoutTheLoadingScreen()
    {
        var mock = MockWithAssets(TestData.Asset(currentTotal: 100m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();
        var release = new TaskCompletionSource<IReadOnlyList<AssetDto>>();
        mock.Setup(s => s.GetAssetsAsync(It.IsAny<CancellationToken>())).Returns(release.Task);
        var notified = 0;
        vm.DataChanged += () => notified++;

        var reload = vm.ReloadAsync();
        Assert.False(vm.IsLoading);
        Assert.Equal(1, vm.AssetCount);
        release.SetResult([TestData.Asset(currentTotal: 100m), TestData.Asset(currentTotal: 200m)]);
        await reload;

        Assert.Equal(2, vm.AssetCount);
        Assert.Equal(1, vm.DataVersion);
        Assert.Equal(1, notified);
    }

    [Fact]
    public async Task ReloadAsync_BeforeFirstLoad_DoesNothing()
    {
        var mock = MockWithAssets();
        var vm = CreateVm(mock);

        await vm.ReloadAsync();

        mock.Verify(s => s.GetAssetsAsync(It.IsAny<CancellationToken>()), Times.Never);
        Assert.Equal(0, vm.DataVersion);
    }

    [Fact]
    public async Task ReloadAsync_WhenItFails_KeepsTheDataAndThrows()
    {
        var mock = MockWithAssets(TestData.Asset(currentTotal: 100m));
        var vm = CreateVm(mock);
        await vm.InitializeAsync();
        mock.Setup(s => s.GetAssetsAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException("indisponible"));
        var notified = 0;
        vm.DataChanged += () => notified++;

        await Assert.ThrowsAsync<HttpRequestException>(() => vm.ReloadAsync());

        Assert.Equal(1, vm.AssetCount);
        Assert.Null(vm.ErrorMessage);
        Assert.Equal(0, notified);
    }

    [Fact]
    public async Task ReloadAsync_WhenGeographyFails_KeepsTheCurrentDonut()
    {
        var mock = MockWithAssets(TestData.Asset(currentTotal: 100m));
        mock.Setup(s => s.GetGeographyDistributionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new DistributionDto("Europe", 100m, 100m)]);
        var vm = CreateVm(mock);
        await vm.InitializeAsync();
        mock.Setup(s => s.GetGeographyDistributionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("indisponible"));

        await vm.ReloadAsync();

        Assert.Equal("Europe", Assert.Single(vm.GetGeographyForClass("Stocks")).Name);
    }
}

using Bunit;
using InvestissementsDashboard.Client.Services;
using InvestissementsDashboard.Client.Shared;
using InvestissementsDashboard.Client.Tests.Helpers;
using InvestissementsDashboard.Client.ViewModels;
using InvestissementsDashboard.Client.Views;
using InvestissementsDashboard.Shared.Models;
using InvestissementsDashboard.Shared.Models.Reports;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MudBlazor.Services;

namespace InvestissementsDashboard.Client.Tests.Components;

/// <summary>
/// A reload runs outside the page's own lifecycle: only the page's subscription to DataChanged re-renders it. Each test
/// starts on a failed first load, whose error message is visible, so that its disappearance proves a new render.
/// </summary>
public class RefreshAfterSyncTests : BunitContext, IAsyncLifetime
{
    // MudBlazor's services only implement IAsyncDisposable: dispose asynchronously.
    public Task InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => base.DisposeAsync().AsTask();

    private const string Failure = "service indisponible";

    private readonly Mock<IPortfolioService> _portfolio = new();

    public RefreshAfterSyncTests()
    {
        Services.AddMudServices(opt => opt.PopoverOptions.CheckForPopoverProvider = false);
        Services.AddLocalizationMock();
        Services.AddPrivacyModeMock();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private PerformanceViewModel RegisterPerformance()
    {
        Services.AddSingleton(sp => new PerformanceViewModel(_portfolio.Object, sp.GetRequiredService<ILocalizationService>(), NullLogger<PerformanceViewModel>.Instance));
        return Services.GetRequiredService<PerformanceViewModel>();
    }

    private ReportHistoryViewModel RegisterReportHistory(Mock<IReportService> reports)
    {
        Services.AddSingleton(sp => new ReportHistoryViewModel(reports.Object, sp.GetRequiredService<ILocalizationService>(), NullLogger<ReportHistoryViewModel>.Instance));
        return Services.GetRequiredService<ReportHistoryViewModel>();
    }

    private BondScheduleViewModel RegisterBondSchedule()
    {
        Services.AddSingleton(sp => new BondScheduleViewModel(_portfolio.Object, sp.GetRequiredService<ILocalizationService>(), NullLogger<BondScheduleViewModel>.Instance));
        return Services.GetRequiredService<BondScheduleViewModel>();
    }

    [Fact]
    public async Task PerformanceTab_AfterReload_RendersTheNewData()
    {
        _portfolio.SetupSequence(s => s.GetIndexedHistoryAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException(Failure))
            .ReturnsAsync(Array.Empty<PerformancePointDto>());
        var viewModel = RegisterPerformance();
        var cut = Render<PerformanceTab>();
        cut.WaitForAssertion(() => Assert.Contains(Failure, cut.Markup));

        await cut.InvokeAsync(() => viewModel.ReloadAsync());

        cut.WaitForAssertion(() => Assert.DoesNotContain(Failure, cut.Markup));
    }

    [Fact]
    public async Task BondScheduleTab_AfterReload_RendersTheNewData()
    {
        _portfolio.SetupSequence(s => s.GetBondScheduleAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException(Failure))
            .ReturnsAsync(Array.Empty<BondScheduleDto>());
        var viewModel = RegisterBondSchedule();
        var cut = Render<BondScheduleTab>();
        cut.WaitForAssertion(() => Assert.Contains(Failure, cut.Markup));

        await cut.InvokeAsync(() => viewModel.ReloadAsync());

        cut.WaitForAssertion(() => Assert.DoesNotContain(Failure, cut.Markup));
    }

    [Fact]
    public async Task ReportHistoryTab_AfterReload_RendersTheNewData()
    {
        var reports = new Mock<IReportService>();
        reports.SetupSequence(s => s.GetHistoryAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException(Failure))
            .ReturnsAsync(Array.Empty<WeeklyReportEntry>());
        var viewModel = RegisterReportHistory(reports);
        var cut = Render<ReportHistoryTab>();
        cut.WaitForAssertion(() => Assert.Contains(Failure, cut.Markup));

        await cut.InvokeAsync(() => viewModel.ReloadAsync());

        cut.WaitForAssertion(() => Assert.DoesNotContain(Failure, cut.Markup));
    }

    [Fact]
    public async Task Dashboard_AfterReload_RendersTheNewData()
    {
        _portfolio.SetupSequence(s => s.GetAssetsAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException(Failure))
            .ReturnsAsync(Array.Empty<AssetDto>());
        _portfolio.Setup(s => s.GetSnapshotHistoryAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<SnapshotDto>());
        _portfolio.Setup(s => s.GetIndexedHistoryAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<PerformancePointDto>());
        _portfolio.Setup(s => s.GetAssetTypeReferenceAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<AssetTypeReferenceDto>());
        _portfolio.Setup(s => s.GetGeographyDistributionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<DistributionDto>());
        _portfolio.Setup(s => s.GetSectorDistributionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<DistributionDto>());
        Services.AddSingleton(sp =>
        {
            var localizer = sp.GetRequiredService<ILocalizationService>();
            return new DashboardViewModel(_portfolio.Object, localizer, new PanelDistributionService(localizer), NullLogger<DashboardViewModel>.Instance);
        });
        var viewModel = Services.GetRequiredService<DashboardViewModel>();
        var cut = Render<Dashboard>();
        cut.WaitForAssertion(() => Assert.Contains(Failure, cut.Markup));

        await cut.InvokeAsync(() => viewModel.ReloadAsync());

        cut.WaitForAssertion(() => Assert.DoesNotContain(Failure, cut.Markup));
    }

    [Fact]
    public async Task PerformanceTab_AfterDispose_NoLongerRendersOnReload()
    {
        _portfolio.Setup(s => s.GetIndexedHistoryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<PerformancePointDto>());
        var viewModel = RegisterPerformance();
        var cut = Render<PerformanceTab>();
        var rendersBefore = cut.RenderCount;

        cut.Instance.Dispose();
        await cut.InvokeAsync(() => viewModel.ReloadAsync());

        Assert.Equal(rendersBefore, cut.RenderCount);
    }

    [Fact]
    public async Task BondScheduleTab_AfterDispose_NoLongerRendersOnReload()
    {
        _portfolio.Setup(s => s.GetBondScheduleAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<BondScheduleDto>());
        var viewModel = RegisterBondSchedule();
        var cut = Render<BondScheduleTab>();
        var rendersBefore = cut.RenderCount;

        cut.Instance.Dispose();
        await cut.InvokeAsync(() => viewModel.ReloadAsync());

        Assert.Equal(rendersBefore, cut.RenderCount);
    }
}

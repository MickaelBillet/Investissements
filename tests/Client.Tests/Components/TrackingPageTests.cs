using Bunit;
using InvestissementsDashboard.Client.Services;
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

public class TrackingPageTests : BunitContext, IAsyncLifetime
{
    // MudBlazor's services only implement IAsyncDisposable: dispose asynchronously.
    public Task InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => base.DisposeAsync().AsTask();

    private readonly Mock<IPortfolioService> _portfolio = new();
    private readonly Mock<IReportService> _reports = new();

    public TrackingPageTests()
    {
        Services.AddMudServices(opt => opt.PopoverOptions.CheckForPopoverProvider = false);
        Services.AddLocalizationMock();
        Services.AddPrivacyModeMock();
        JSInterop.Mode = JSRuntimeMode.Loose;

        _portfolio.Setup(s => s.GetIndexedHistoryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<PerformancePointDto>());
        _portfolio.Setup(s => s.GetBondScheduleAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<BondScheduleDto>());
        Services.AddSingleton(sp => new PerformanceViewModel(_portfolio.Object, sp.GetRequiredService<ILocalizationService>(), NullLogger<PerformanceViewModel>.Instance));
        Services.AddSingleton(sp => new BondScheduleViewModel(_portfolio.Object, sp.GetRequiredService<ILocalizationService>(), NullLogger<BondScheduleViewModel>.Instance));
        _reports.Setup(s => s.GetHistoryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<WeeklyReportEntry>());
        Services.AddSingleton(sp => new ReportHistoryViewModel(_reports.Object, sp.GetRequiredService<ILocalizationService>(), NullLogger<ReportHistoryViewModel>.Instance));
    }

    [Fact]
    public void Tracking_OnFirstRender_ShowsTheThreeTabs()
    {
        var cut = Render<Tracking>();

        Assert.Contains("Performance", cut.Markup);
        Assert.Contains("Échéancier", cut.Markup);
        Assert.Contains("Rapports", cut.Markup);
    }

    [Fact]
    public void Tracking_OnFirstRender_LoadsOnlyThePerformanceTab()
    {
        var cut = Render<Tracking>();

        cut.WaitForAssertion(() =>
            _portfolio.Verify(s => s.GetIndexedHistoryAsync(It.IsAny<CancellationToken>()), Times.Once));
        _portfolio.Verify(s => s.GetBondScheduleAsync(It.IsAny<CancellationToken>()), Times.Never);
        _reports.Verify(s => s.GetHistoryAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void Tracking_WhenReportsTabIsSelected_LoadsTheReports()
    {
        var cut = Render<Tracking>();

        cut.FindAll(".mud-tab").Single(t => t.TextContent.Contains("Rapports")).Click();

        cut.WaitForAssertion(() =>
            _reports.Verify(s => s.GetHistoryAsync(It.IsAny<CancellationToken>()), Times.Once));
    }

    [Fact]
    public void Tracking_WhenBondScheduleTabIsSelected_LoadsTheBondSchedule()
    {
        var cut = Render<Tracking>();

        cut.FindAll(".mud-tab").Single(t => t.TextContent.Contains("Échéancier")).Click();

        cut.WaitForAssertion(() =>
            _portfolio.Verify(s => s.GetBondScheduleAsync(It.IsAny<CancellationToken>()), Times.Once));
    }
}

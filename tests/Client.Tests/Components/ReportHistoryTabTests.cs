using Bunit;
using InvestissementsDashboard.Client.Services;
using InvestissementsDashboard.Client.Shared;
using InvestissementsDashboard.Client.Tests.Helpers;
using InvestissementsDashboard.Client.ViewModels;
using InvestissementsDashboard.Shared.Models.Reports;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MudBlazor.Services;

namespace InvestissementsDashboard.Client.Tests.Components;

public class ReportHistoryTabTests : BunitContext, IAsyncLifetime
{
    // MudBlazor's services only implement IAsyncDisposable: dispose asynchronously.
    public Task InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => base.DisposeAsync().AsTask();

    private readonly Mock<IReportService> _reports = new();

    public ReportHistoryTabTests()
    {
        Services.AddMudServices(opt => opt.PopoverOptions.CheckForPopoverProvider = false);
        Services.AddLocalizationMock();
        Services.AddPrivacyModeMock();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(sp => new ReportHistoryViewModel(_reports.Object, sp.GetRequiredService<ILocalizationService>(), NullLogger<ReportHistoryViewModel>.Instance));
    }

    [Fact]
    public void ReportHistoryTab_WithReports_ShowsTheThreeSections()
    {
        _reports.Setup(s => s.GetHistoryAsync(It.IsAny<CancellationToken>())).ReturnsAsync([TestData.Report()]);

        var cut = Render<ReportHistoryTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains(TestData.Translate("Kpi_NetCapital"), cut.Markup);
            Assert.Contains(TestData.Translate("Kpi_RoiCapital"), cut.Markup);
            Assert.Contains(TestData.Translate("Reports_AssetClasses"), cut.Markup);
            Assert.Equal(3, cut.FindAll("table").Count);
        });
    }

    [Fact]
    public void ReportHistoryTab_NoReportYet_ShowsTheEmptyMessage()
    {
        _reports.Setup(s => s.GetHistoryAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<WeeklyReportEntry>());

        var cut = Render<ReportHistoryTab>();

        cut.WaitForAssertion(() => Assert.Contains(TestData.Translate("Reports_Empty"), cut.Markup));
        Assert.Empty(cut.FindAll("table"));
    }

    [Fact]
    public void ReportHistoryTab_LoadFails_ShowsTheError()
    {
        _reports.Setup(s => s.GetHistoryAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException("service indisponible"));

        var cut = Render<ReportHistoryTab>();

        cut.WaitForAssertion(() => Assert.Contains("service indisponible", cut.Markup));
    }

    [Fact]
    public void ReportHistoryTab_WeightToggle_SwitchesTheViewModel()
    {
        _reports.Setup(s => s.GetHistoryAsync(It.IsAny<CancellationToken>())).ReturnsAsync([TestData.Report()]);
        var cut = Render<ReportHistoryTab>();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("input[type=checkbox]")));

        cut.Find("input[type=checkbox]").Change(false);

        Assert.False(Services.GetRequiredService<ReportHistoryViewModel>().ShowAssetClassWeights);
    }
}

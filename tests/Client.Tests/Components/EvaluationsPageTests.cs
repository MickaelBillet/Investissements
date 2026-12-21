using Bunit;
using InvestissementsDashboard.Client.Services;
using InvestissementsDashboard.Client.Tests.Helpers;
using InvestissementsDashboard.Client.ViewModels;
using InvestissementsDashboard.Client.Views;
using InvestissementsDashboard.Shared.Constants;
using InvestissementsDashboard.Shared.Models.Evaluations;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MudBlazor;
using MudBlazor.Services;

namespace InvestissementsDashboard.Client.Tests.Components;

public class EvaluationsPageTests : BunitContext, IAsyncLifetime
{
    private readonly Mock<IEvaluationService> _service = new();

    public EvaluationsPageTests()
    {
        Services.AddMudServices(opt => opt.PopoverOptions.CheckForPopoverProvider = false);
        Services.AddLocalizationMock();
        Services.AddFixedTime();
        Services.AddSingleton(sp => new EvaluationDetailViewModel(_service.Object, sp.GetRequiredService<ILocalizationService>(),
            NullLogger<EvaluationDetailViewModel>.Instance));
        Services.AddSingleton(sp => new EvaluationsViewModel(_service.Object, sp.GetRequiredService<ILocalizationService>(),
            NullLogger<EvaluationsViewModel>.Instance));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    // MudBlazor's dialog services only implement IAsyncDisposable: dispose asynchronously.
    public Task InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => base.DisposeAsync().AsTask();

    private void SetupRanking(params EvaluationRankingRow[] rows) =>
        _service.Setup(s => s.GetRankingAsync(It.IsAny<CancellationToken>())).ReturnsAsync(rows);

    [Fact]
    public void Evaluations_WithRows_ShowsRankedRowsWithTranslatedVerdict()
    {
        SetupRanking(
            TestData.EvaluationRow(isin: "XX0000000001", name: "Alpha Industries", score: 70),
            TestData.EvaluationRow(isin: "XX0000000002", name: "Beta Services", score: 55, verdict: MoatVerdict.ConditionalGo, inWatchlist: true));

        var cut = Render<Evaluations>();

        var rows = cut.FindAll("tbody tr");
        Assert.Equal(2, rows.Count);
        Assert.Contains("Alpha Industries", rows[0].TextContent);
        Assert.Contains("GO conditionnel", rows[1].TextContent);
        Assert.Contains("Watchlist", rows[1].TextContent);
    }

    [Fact]
    public void Evaluations_V2Row_ShowsComponentsScoreVerdictAndChartDate()
    {
        SetupRanking(TestData.EvaluationRow(score: 72).AsV2());

        var cells = Render<Evaluations>().FindAll("tbody tr td")
            .Where(td => td.HasAttribute("data-label"))
            .ToDictionary(td => td.GetAttribute("data-label")!, td => td.TextContent.Trim());

        Assert.Contains("72/90", cells["Moat"]);
        Assert.Equal(("80", "60", "55", "66"), (cells["Q"], cells["P"], cells["T"], cells["Score"]));
        Assert.Equal("Achat possible", cells["Verdict"]);
        Assert.Equal("15/12/2026", cells["Graphique"]);
    }

    [Fact]
    public void Evaluations_V1Row_IsMutedLabelledAndHasNoVerdictScore()
    {
        SetupRanking(TestData.EvaluationRow(isin: "XX0000000001"), TestData.EvaluationRow(isin: "XX0000000002").AsV2());

        var rows = Render<Evaluations>().FindAll("tbody tr");

        Assert.Null(rows[0].QuerySelector("[data-method='v1']"));
        Assert.DoesNotContain("opacity", rows[0].GetAttribute("style"));
        Assert.Contains("GO · v1", rows[1].QuerySelector("[data-method='v1']")!.TextContent);
        Assert.Contains("opacity", rows[1].GetAttribute("style"));
        Assert.Equal("—", rows[1].QuerySelector("td[data-label='Score']")!.TextContent.Trim());
    }

    [Theory]
    [InlineData(7, 0)]  // 14 days before the fixed clock
    [InlineData(6, 1)]  // 15 days
    public void Evaluations_ChartDate_IsMarkedStaleBeyondFourteenDays(int day, int expectedMarkers)
    {
        SetupRanking(TestData.EvaluationRow().AsV2(chartDate: new DateOnly(2026, 12, day)));

        Assert.Equal(expectedMarkers, Render<Evaluations>().FindAll("[data-stale]").Count);
    }

    [Fact]
    public void EvaluationDetail_MixedHistory_ShowsEachMethod()
    {
        _service.Setup(s => s.GetHistoryAsync("XX0000000001", It.IsAny<CancellationToken>())).ReturnsAsync([
            TestData.Evaluation(score: 60, date: new DateOnly(2026, 1, 1)),
            TestData.Evaluation(score: 72, date: new DateOnly(2026, 12, 16)).AsV2()]);

        var history = Render<EvaluationDetail>(p => p.Add(c => c.Isin, "XX0000000001")).FindAll(".evaluation-history tbody tr");

        Assert.Contains("66", history[0].TextContent);
        Assert.Contains("Achat possible", history[0].TextContent);
        Assert.NotNull(history[1].QuerySelector("[data-method='v1']"));
    }

    [Fact]
    public void Evaluations_WithoutRows_ShowsEmptyMessage()
    {
        SetupRanking();

        var cut = Render<Evaluations>();

        Assert.Contains(TestData.Translate("Evaluations_Empty"), cut.Markup);
    }

    [Fact]
    public void Evaluations_WhenLoadingFails_ShowsError()
    {
        _service.Setup(s => s.GetRankingAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException("panne"));

        var cut = Render<Evaluations>();

        Assert.Contains("panne", cut.Find(".mud-alert").TextContent);
    }

    [Fact]
    public void Evaluations_RowClick_NavigatesToTheStockPage()
    {
        SetupRanking(TestData.EvaluationRow(isin: "XX0000000001"));
        var cut = Render<Evaluations>();

        cut.Find("tbody tr").Click();

        Assert.EndsWith("/evaluations/XX0000000001", Services.GetRequiredService<NavigationManager>().Uri);
    }

    [Fact]
    public async Task Evaluations_ArchiveConfirmed_ArchivesAndRemovesTheRow()
    {
        SetupRanking(TestData.EvaluationRow(isin: "XX0000000001", name: "Alpha Industries"));
        _service.Setup(s => s.ArchiveAsync("XX0000000001", It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var provider = Render<MudDialogProvider>();
        var cut = Render<Evaluations>();

        cut.Find($"button[aria-label='{TestData.Translate("Evaluations_Archive")}']").Click();
        Assert.Contains("Alpha Industries", provider.Markup);
        await provider.InvokeAsync(() => provider.FindAll("button").First(b => b.TextContent.Contains(TestData.Translate("Evaluations_ArchiveYes"))).Click());

        cut.WaitForAssertion(() => Assert.Contains(TestData.Translate("Evaluations_Empty"), cut.Markup));
        _service.Verify(s => s.ArchiveAsync("XX0000000001", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Evaluations_ArchiveCancelled_DoesNotArchive()
    {
        SetupRanking(TestData.EvaluationRow(isin: "XX0000000001"));
        var provider = Render<MudDialogProvider>();
        var cut = Render<Evaluations>();

        cut.Find($"button[aria-label='{TestData.Translate("Evaluations_Archive")}']").Click();
        await provider.InvokeAsync(() => provider.FindAll("button").First(b => b.TextContent.Contains(TestData.Translate("Common_Cancel"))).Click());

        Assert.Single(cut.FindAll("tbody tr"));
        _service.Verify(s => s.ArchiveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void Evaluations_ScoreChipClick_OpensThePanelWithoutNavigating()
    {
        SetupRanking(TestData.EvaluationRow(isin: "XX0000000001", name: "Alpha Industries"));
        _service.Setup(s => s.GetHistoryAsync("XX0000000001", It.IsAny<CancellationToken>()))
            .ReturnsAsync([TestData.Evaluation(isin: "XX0000000001")]);
        Render<MudPopoverProvider>();
        var cut = Render<Evaluations>();
        var navigation = Services.GetRequiredService<NavigationManager>();

        cut.Find("tbody .mud-chip").Click();

        cut.WaitForAssertion(() => Assert.Equal(MoatCriteria.Keys.Count, cut.FindAll("[data-criterion]").Count));
        Assert.DoesNotContain("/evaluations/", navigation.Uri);
    }

    [Fact]
    public void EvaluationDetail_WithHistory_ShowsLatestAndHistory()
    {
        _service.Setup(s => s.GetHistoryAsync("XX0000000001", It.IsAny<CancellationToken>())).ReturnsAsync([
            TestData.Evaluation(name: "Alpha Industries", score: 60, date: new DateOnly(2026, 1, 1), isArchived: true),
            TestData.Evaluation(name: "Alpha Industries", score: 72, date: new DateOnly(2026, 6, 1))]);

        var cut = Render<EvaluationDetail>(p => p.Add(c => c.Isin, "XX0000000001"));

        Assert.Contains("Alpha Industries", cut.Find("h3").TextContent);
        var history = cut.FindAll(".evaluation-history tbody tr");
        Assert.Equal(2, history.Count);
        Assert.Contains("72/90", history[0].TextContent);
        Assert.Contains("60/90", history[1].TextContent);
        Assert.DoesNotContain(TestData.Translate("Evaluation_Archived"), cut.Markup);
    }

    [Fact]
    public void EvaluationDetail_UnknownIsin_ShowsNotFound()
    {
        _service.Setup(s => s.GetHistoryAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);

        var cut = Render<EvaluationDetail>(p => p.Add(c => c.Isin, "XX0000000009"));

        Assert.Contains(TestData.Translate("Evaluation_NotFound"), cut.Markup);
    }

    [Fact]
    public void EvaluationDetail_ArchivedStock_ShowsTheWarning()
    {
        _service.Setup(s => s.GetHistoryAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([TestData.Evaluation(isArchived: true)]);

        var cut = Render<EvaluationDetail>(p => p.Add(c => c.Isin, "XX0000000001"));

        Assert.Contains(TestData.Translate("Evaluation_Archived"), cut.Markup);
    }

    [Fact]
    public void Evaluations_CompareButton_EnabledFromTwoSelectedRows()
    {
        SetupRanking(TestData.EvaluationRow(isin: "XX0000000001"), TestData.EvaluationRow(isin: "XX0000000002"));
        var cut = Render<Evaluations>();

        Assert.True(cut.Find("button.compare-button").HasAttribute("disabled"));
        foreach (var checkbox in cut.FindAll("tbody input[type=checkbox]").ToList())
            checkbox.Change(true);

        cut.WaitForAssertion(() => Assert.False(cut.Find("button.compare-button").HasAttribute("disabled")));
    }

    [Fact]
    public void EvaluationDetail_WithoutAgentRunner_HidesTheNewsPanel()
    {
        _service.Setup(s => s.GetHistoryAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync([TestData.Evaluation()]);

        var cut = Render<EvaluationDetail>(p => p.Add(c => c.Isin, "XX0000000001"));

        Assert.Empty(cut.FindAll(".evaluation-news"));
    }

    [Fact]
    public void EvaluationDetail_LifeInsurance_ShowsTranslatedEnvelopeInTheHeader()
    {
        _service.Setup(s => s.GetHistoryAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([TestData.Evaluation() with { Envelope = Envelope.LifeInsurance }]);

        var cut = Render<EvaluationDetail>(p => p.Add(c => c.Isin, "XX0000000001"));

        Assert.Contains("Assurance vie", cut.Markup);
    }

    [Fact]
    public void Evaluations_Rendered_HasNoEnvelopeColumn()
    {
        SetupRanking(TestData.EvaluationRow(isin: "XX0000000001", envelope: Envelope.LifeInsurance));

        var cut = Render<Evaluations>();

        Assert.DoesNotContain(TestData.Translate("Col_Envelope"), cut.Markup);
        Assert.DoesNotContain("Assurance vie", cut.Markup);
    }

    [Fact]
    public void Evaluations_KnownSector_ShowsFrenchLabel()
    {
        SetupRanking(TestData.EvaluationRow(isin: "XX0000000001", sector: "Healthcare"));

        var cut = Render<Evaluations>();

        Assert.Contains("Santé", cut.Find("tbody tr").TextContent);
    }

    [Fact]
    public void EvaluationDetail_KnownSector_ShowsFrenchLabelInTheHeader()
    {
        _service.Setup(s => s.GetHistoryAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([TestData.Evaluation(sector: "Consumer Staples")]);

        var cut = Render<EvaluationDetail>(p => p.Add(c => c.Isin, "XX0000000001"));

        Assert.Contains("Conso. courante", cut.Markup);
        Assert.DoesNotContain("Consumer Staples", cut.Markup);
    }
}

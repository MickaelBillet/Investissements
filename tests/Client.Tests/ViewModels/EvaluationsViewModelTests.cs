using InvestissementsDashboard.Client.Model;
using InvestissementsDashboard.Client.Services;
using InvestissementsDashboard.Client.Tests.Helpers;
using InvestissementsDashboard.Client.ViewModels;
using InvestissementsDashboard.Shared.Constants;
using InvestissementsDashboard.Shared.Models.Evaluations;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace InvestissementsDashboard.Client.Tests.ViewModels;

public class EvaluationsViewModelTests
{
    private readonly Mock<IEvaluationService> _service = new();

    private EvaluationsViewModel CreateVm()
    {
        var loc = new Mock<ILocalizationService>();
        loc.Setup(l => l.Translate(It.IsAny<string>())).Returns<string>(k => k + " {0}");
        return new(_service.Object, loc.Object, NullLogger<EvaluationsViewModel>.Instance);
    }

    private async Task<EvaluationsViewModel> LoadedVm(params EvaluationRankingRow[] rows)
    {
        _service.Setup(s => s.GetRankingAsync(It.IsAny<CancellationToken>())).ReturnsAsync(rows);
        var vm = CreateVm();
        await vm.InitializeAsync();
        return vm;
    }

    private static EvaluationRankingRow Row(string isin, int score = 70, DateOnly? date = null,
        MoatVerdict verdict = MoatVerdict.BuyPossible, string country = "France", bool inPortfolio = false,
        bool inWatchlist = false, int verdictScore = 66) =>
        TestData.EvaluationRow(isin: isin, name: $"Société {isin}", score: score, date: date, verdict: verdict,
            country: country, inPortfolio: inPortfolio, inWatchlist: inWatchlist, verdictScore: verdictScore);

    // ── Loading ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task InitializeAsync_RowsInAnyOrder_RanksByScoreThenMostRecentDate()
    {
        var vm = await LoadedVm(
            Row("A", score: 60),
            Row("B", score: 80, date: new DateOnly(2026, 1, 1)),
            Row("C", score: 80, date: new DateOnly(2026, 6, 1)));

        Assert.Equal(["C", "B", "A"], vm.Rows.Select(r => r.Row.Isin));
        Assert.Equal([1, 2, 3], vm.Rows.Select(r => r.Rank));
        Assert.False(vm.IsLoading);
        Assert.Null(vm.Error);
    }

    [Fact]
    public async Task InitializeAsync_RanksByMoatScoreThenVerdictScore()
    {
        var vm = await LoadedVm(
            Row("A", score: 50, verdictScore: 80),
            Row("B", score: 70, verdictScore: 60),
            Row("C", score: 70, verdictScore: 62),
            Row("D", score: 70, verdictScore: 66),
            Row("E", score: 90, verdictScore: 40));

        Assert.Equal(["E", "D", "C", "B", "A"], vm.Rows.Select(r => r.Row.Isin));
    }

    [Fact]
    public async Task InitializeAsync_WhenServiceFails_SetsErrorAndStopsLoading()
    {
        _service.Setup(s => s.GetRankingAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException("boom"));
        var vm = CreateVm();

        await vm.InitializeAsync();

        Assert.False(vm.IsLoading);
        Assert.Contains("boom", vm.Error);
        Assert.Empty(vm.Rows);
    }

    [Fact]
    public async Task InitializeAsync_CalledTwice_LoadsOnce()
    {
        var vm = await LoadedVm(Row("A"));

        await vm.InitializeAsync();

        _service.Verify(s => s.GetRankingAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Rows_Status_PortfolioTakesPrecedenceOverWatchlist()
    {
        var vm = await LoadedVm(Row("A", inPortfolio: true, inWatchlist: true), Row("B", inWatchlist: true), Row("C"));

        Assert.Equal([EvaluationStatus.Portfolio, EvaluationStatus.Watchlist, EvaluationStatus.None], vm.Rows.Select(r => r.Status));
    }

    // ── Filters ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task Rows_WithFilters_KeepsTheRankOfTheWholeRanking()
    {
        var vm = await LoadedVm(Row("A", score: 80, verdict: MoatVerdict.BuyAdvised), Row("B", score: 60, verdict: MoatVerdict.Watch));

        vm.VerdictFilter = MoatVerdict.Watch;

        var row = Assert.Single(vm.Rows);
        Assert.Equal("B", row.Row.Isin);
        Assert.Equal(2, row.Rank);
    }

    [Fact]
    public async Task Rows_WithVerdictFilter_KeepsThatVerdictUntilCleared()
    {
        var vm = await LoadedVm(Row("A", verdict: MoatVerdict.Avoid), Row("B"));

        vm.VerdictFilter = MoatVerdict.Avoid;

        Assert.Equal("A", Assert.Single(vm.Rows).Row.Isin);
        Assert.True(vm.HasFilter);
        vm.ClearFilters();
        Assert.Equal(2, vm.Rows.Count);
        Assert.False(vm.HasFilter);
    }

    [Fact]
    public async Task Rows_WithEveryFilter_CombinesThem()
    {
        var vm = await LoadedVm(
            Row("A", country: "France", inPortfolio: true),
            Row("B", country: "Allemagne", inPortfolio: true),
            Row("C", country: "France"));

        vm.StatusFilter = EvaluationStatus.Portfolio;
        vm.CountryFilter = "france";

        Assert.Equal("A", Assert.Single(vm.Rows).Row.Isin);
        Assert.True(vm.HasFilter);

        vm.ClearFilters();
        Assert.Equal(3, vm.Rows.Count);
        Assert.False(vm.HasFilter);
    }

    [Fact]
    public async Task Countries_ReturnsDistinctSortedNonEmptyValues()
    {
        var vm = await LoadedVm(Row("A", country: "France"), Row("B", country: "Allemagne"), Row("C", country: "france"), Row("D", country: ""));

        Assert.Equal(["Allemagne", "France"], vm.Countries);
    }

    // ── Selection ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task ToggleSelection_BeyondTheCap_IsIgnored()
    {
        var vm = await LoadedVm(Row("A"), Row("B"), Row("C"), Row("D"));

        foreach (var isin in new[] { "A", "B", "C", "D" }) vm.ToggleSelection(isin);

        Assert.Equal(EvaluationsViewModel.MaxSelection, vm.SelectedRows.Count);
        Assert.False(vm.IsSelected("D"));
        Assert.False(vm.CanSelect("D"));
        Assert.True(vm.CanSelect("A"));
    }

    [Fact]
    public async Task CanCompare_NeedsTwoSelectedRows()
    {
        var vm = await LoadedVm(Row("A"), Row("B"));

        vm.ToggleSelection("A");
        Assert.False(vm.CanCompare);

        vm.ToggleSelection("B");
        Assert.True(vm.CanCompare);
        Assert.Equal(["A", "B"], vm.SelectedRows.Select(r => r.Isin));

        vm.ToggleSelection("A");
        Assert.False(vm.CanCompare);
    }

    // ── Reload ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task ReloadAsync_AfterLoad_ReplacesRowsDropsStaleSelectionAndNotifies()
    {
        _service.SetupSequence(s => s.GetRankingAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([Row("A"), Row("B")])
            .ReturnsAsync([Row("B"), Row("C")]);
        var vm = CreateVm();
        await vm.InitializeAsync();
        vm.ToggleSelection("A");
        vm.ToggleSelection("B");
        var notified = 0;
        vm.DataChanged += () => notified++;

        await vm.ReloadAsync();

        Assert.Equal(["B", "C"], vm.Rows.Select(r => r.Row.Isin).Order());
        Assert.Equal(["B"], vm.SelectedRows.Select(r => r.Isin));
        Assert.Equal(1, notified);
        Assert.Equal(1, vm.DataVersion);
    }

    [Fact]
    public async Task ReloadAsync_BeforeFirstLoad_DoesNothing()
    {
        var vm = CreateVm();

        await vm.ReloadAsync();

        _service.Verify(s => s.GetRankingAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ReloadAsync_WhenCountryDisappears_ClearsTheCountryFilter()
    {
        _service.SetupSequence(s => s.GetRankingAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([Row("A", country: "Allemagne"), Row("B")])
            .ReturnsAsync([Row("B")]);
        var vm = CreateVm();
        await vm.InitializeAsync();
        vm.CountryFilter = "Allemagne";

        await vm.ReloadAsync();

        Assert.Null(vm.CountryFilter);
        Assert.Single(vm.Rows);
    }

    // ── Archive ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task ArchiveAsync_WhenAccepted_RemovesTheRowAndItsSelectionAndReranks()
    {
        var vm = await LoadedVm(Row("A", score: 80), Row("B", score: 60));
        vm.ToggleSelection("A");
        _service.Setup(s => s.ArchiveAsync("A", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        Assert.True(await vm.ArchiveAsync("A"));

        var row = Assert.Single(vm.Rows);
        Assert.Equal(("B", 1), (row.Row.Isin, row.Rank));
        Assert.Empty(vm.SelectedRows);
    }

    [Fact]
    public async Task ArchiveAsync_WhenAlreadyUnknown_StillRemovesTheRow()
    {
        var vm = await LoadedVm(Row("A"));
        _service.Setup(s => s.ArchiveAsync("A", It.IsAny<CancellationToken>())).ReturnsAsync(false);

        Assert.True(await vm.ArchiveAsync("A"));
        Assert.Empty(vm.Rows);
    }

    [Fact]
    public async Task ArchiveAsync_WhenServiceFails_KeepsTheRowAndReturnsFalse()
    {
        var vm = await LoadedVm(Row("A"));
        _service.Setup(s => s.ArchiveAsync("A", It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException());

        Assert.False(await vm.ArchiveAsync("A"));
        Assert.Single(vm.Rows);
    }

    // ── Details panel ─────────────────────────────────────────────────────────

    [Fact]
    public async Task OpenPanelAsync_LoadsTheLatestNonArchivedEvaluation()
    {
        var vm = await LoadedVm(Row("A"));
        _service.Setup(s => s.GetHistoryAsync("A", It.IsAny<CancellationToken>())).ReturnsAsync([
            TestData.Evaluation(isin: "A", score: 80, date: new DateOnly(2026, 9, 1), isArchived: true),
            TestData.Evaluation(isin: "A", score: 72, date: new DateOnly(2026, 6, 1)),
            TestData.Evaluation(isin: "A", score: 60, date: new DateOnly(2026, 1, 1))]);

        await vm.OpenPanelAsync("A");

        Assert.True(vm.IsPanelOpen);
        Assert.False(vm.IsPanelLoading);
        Assert.Equal("A", vm.PanelRow!.Isin);
        Assert.Equal(72, vm.PanelEvaluation!.Score);
    }

    [Fact]
    public async Task OpenPanelAsync_WhenServiceFails_SetsPanelError()
    {
        var vm = await LoadedVm(Row("A"));
        _service.Setup(s => s.GetHistoryAsync("A", It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException("panne"));

        await vm.OpenPanelAsync("A");

        Assert.Contains("panne", vm.PanelError);
        Assert.Null(vm.PanelEvaluation);
        Assert.False(vm.IsPanelLoading);
    }

    [Fact]
    public async Task OpenPanelAsync_SlowResponseForAPreviousStock_IsIgnored()
    {
        var vm = await LoadedVm(Row("A"), Row("B"));
        var slow = new TaskCompletionSource<IReadOnlyList<StockEvaluation>>();
        _service.Setup(s => s.GetHistoryAsync("A", It.IsAny<CancellationToken>())).Returns(slow.Task);
        _service.Setup(s => s.GetHistoryAsync("B", It.IsAny<CancellationToken>())).ReturnsAsync([TestData.Evaluation(isin: "B", score: 66)]);

        var first = vm.OpenPanelAsync("A");
        await vm.OpenPanelAsync("B");
        slow.SetResult([TestData.Evaluation(isin: "A", score: 80)]);
        await first;

        Assert.Equal("B", vm.PanelRow!.Isin);
        Assert.Equal(66, vm.PanelEvaluation!.Score);
    }

    [Fact]
    public async Task ArchiveAsync_OfThePanelStock_ClosesThePanel()
    {
        var vm = await LoadedVm(Row("A"));
        _service.Setup(s => s.GetHistoryAsync("A", It.IsAny<CancellationToken>())).ReturnsAsync([TestData.Evaluation(isin: "A")]);
        _service.Setup(s => s.ArchiveAsync("A", It.IsAny<CancellationToken>())).ReturnsAsync(true);
        await vm.OpenPanelAsync("A");

        await vm.ArchiveAsync("A");

        Assert.False(vm.IsPanelOpen);
        Assert.Null(vm.PanelEvaluation);
    }

    // ── Comparison ────────────────────────────────────────────────────────────

    [Fact]
    public async Task LoadComparisonAsync_TwoSelected_ReturnsLatestEvaluationsInSelectionOrderWithNinePoints()
    {
        var vm = await LoadedVm(Row("A", score: 80, inPortfolio: true), Row("B", score: 60));
        _service.Setup(s => s.GetHistoryAsync("A", It.IsAny<CancellationToken>())).ReturnsAsync([
            TestData.Evaluation(isin: "A", score: 80, date: new DateOnly(2026, 6, 1)),
            TestData.Evaluation(isin: "A", score: 50, date: new DateOnly(2026, 1, 1))]);
        _service.Setup(s => s.GetHistoryAsync("B", It.IsAny<CancellationToken>())).ReturnsAsync([TestData.Evaluation(isin: "B", score: 60)]);
        vm.ToggleSelection("B");
        vm.ToggleSelection("A");

        var compared = await vm.LoadComparisonAsync();

        Assert.NotNull(compared);
        Assert.Equal(["B", "A"], compared.Select(c => c.Evaluation.Isin));
        Assert.Equal(80, compared[1].Evaluation.Score);
        Assert.Equal(EvaluationStatus.Portfolio, compared[1].Status);
        Assert.Equal(MoatCriteria.Keys, compared[0].Points.Select(p => p.Key));
        Assert.All(compared[0].Points, p => Assert.Equal(7, p.Score));
        Assert.False(vm.IsComparing);
        Assert.Null(vm.ComparisonError);
    }

    [Fact]
    public async Task LoadComparisonAsync_MissingCriterion_CountsAsZero()
    {
        var vm = await LoadedVm(Row("A"), Row("B"));
        var partial = TestData.MoatDetails() with
        {
            Criteria = TestData.MoatDetails().Criteria.Where(c => c.Key != MoatCriteria.Roe15).ToDictionary(),
        };
        _service.Setup(s => s.GetHistoryAsync("A", It.IsAny<CancellationToken>())).ReturnsAsync([TestData.Evaluation(isin: "A", details: partial)]);
        _service.Setup(s => s.GetHistoryAsync("B", It.IsAny<CancellationToken>())).ReturnsAsync([TestData.Evaluation(isin: "B")]);
        vm.ToggleSelection("A");
        vm.ToggleSelection("B");

        var compared = await vm.LoadComparisonAsync();

        Assert.Equal(0, compared![0].Points.Single(p => p.Key == MoatCriteria.Roe15).Score);
        Assert.Equal(MoatCriteria.Keys.Count, compared[0].Points.Count);
    }

    [Fact]
    public async Task LoadComparisonAsync_LessThanTwoReadable_ReturnsNullWithError()
    {
        var vm = await LoadedVm(Row("A"), Row("B"));
        _service.Setup(s => s.GetHistoryAsync("A", It.IsAny<CancellationToken>())).ReturnsAsync([TestData.Evaluation(isin: "A")]);
        _service.Setup(s => s.GetHistoryAsync("B", It.IsAny<CancellationToken>())).ReturnsAsync([]);
        vm.ToggleSelection("A");
        vm.ToggleSelection("B");

        Assert.Null(await vm.LoadComparisonAsync());
        Assert.Equal("Evaluations_CompareUnavailable {0}", vm.ComparisonError);
    }

    [Fact]
    public async Task LoadComparisonAsync_WhenServiceFails_ReturnsNullWithError()
    {
        var vm = await LoadedVm(Row("A"), Row("B"));
        _service.Setup(s => s.GetHistoryAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException("panne"));
        vm.ToggleSelection("A");
        vm.ToggleSelection("B");

        Assert.Null(await vm.LoadComparisonAsync());
        Assert.Contains("panne", vm.ComparisonError);
        Assert.False(vm.IsComparing);
    }
}

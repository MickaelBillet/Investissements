using InvestissementsDashboard.Api.Services;
using InvestissementsDashboard.Api.Tests.Validation;
using InvestissementsDashboard.Api.Validation;
using InvestissementsDashboard.GoogleSheets;
using InvestissementsDashboard.Shared.Models;
using InvestissementsDashboard.Shared.Models.Evaluations;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace InvestissementsDashboard.Api.Tests.Services;

public class StockEvaluationServiceTests
{
    private const string Sheet    = "StockEvaluations";
    private const string Convatec = "GB00BD3VFW73";
    private const string Porr     = "AT0000609607";
    private const string Essilor  = "FR0000121667";

    private static readonly IReadOnlyList<object> Header =
    [
        "EvaluationId", "Isin", "Ticker", "Name", "Country", "Sector", "CapSize", "Envelope", "Type", "EvaluationDate",
        "Score", "ScoreMax", "EntryPrice", "Currency", "Summary", "DetailsJson", "IsArchived", "ReportMarkdown",
        "Quality", "Price", "Trend", "TrendPhase", "Verdict", "ChartDate"
    ];

    private const string DetailsJson =
        """{"criteria":{"switchingCost":{"score":8,"comment":"Coût élevé","partialData":false}},"decorrelation":"Faible","valuation":{"price":278,"per":19,"evEbitda":12,"entryPrice":215},"catalysts":["A"],"counterThesis":["B"]}""";

    private readonly Mock<IGoogleSheetsClient> _sheets = new();
    private readonly Mock<IAssetsService> _assets = new();
    private readonly Mock<IWatchlistService> _watchlist = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero));

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    public StockEvaluationServiceTests()
    {
        _assets.Setup(a => a.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _watchlist.Setup(w => w.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
    }

    private StockEvaluationService CreateService() => new(
        _sheets.Object, _assets.Object, _watchlist.Object, new MemoryCache(new MemoryCacheOptions()), _time,
        NullLogger<StockEvaluationService>.Instance);

    // Q 80, P 60 and T 55 give a verdict score of 66.
    private static IReadOnlyList<object> Row(
        string isin, string date, int score,
        string name = "Convatec Group plc", string verdict = "BuyPossible", object? archived = null,
        string detailsJson = "", string report = "", string type = "Moat", string id = "id", string envelope = "CTO",
        int trend = 55)
        => [id, isin, "TCK", name, "Royaume-Uni", "Healthcare", "Large", envelope, type, date,
            (long)score, 90L, 215.5, "GBX", "Résumé", detailsJson, archived ?? false, report,
            80L, 60L, (long)trend, 2L, verdict, "2026-12-10"];

    // A row of the former method: no verdict components, and a verdict that no longer exists. The sheet API leaves
    // out trailing empty cells, so it stops at its verdict.
    private static IReadOnlyList<object> FormerMethodRow(string isin, string date, int score)
        => [.. Row(isin, date, score).Take(18), "", "", "", "", "NoGo"];

    private void SheetContains(params IReadOnlyList<object>[] rows)
    {
        IReadOnlyList<IReadOnlyList<object>> sheet = [Header, .. rows];
        _sheets.Setup(s => s.GetRangeAsync(Sheet, It.IsAny<CancellationToken>())).ReturnsAsync(sheet);
    }

    private static AssetDto Asset(string isin, decimal? currentTotal)
        => new(1, "Asset", "Stocks", "CTO", "CTO TR", "Stock", "", "", "", 3, 100m, 0m, 0m, currentTotal, null, null, null, 0m, isin);

    // --- GetRankingAsync ---

    [Fact]
    public async Task GetRankingAsync_SeveralEvaluationsOfAStock_KeepsLatestWithPreviousScore()
    {
        SheetContains(
            Row(Convatec, "2026-01-10", 40),
            Row(Convatec, "2026-12-12", 46),
            Row(Convatec, "2026-06-01", 50));

        var row = Assert.Single(await CreateService().GetRankingAsync());

        Assert.Equal(46, row.Score);
        Assert.Equal(new DateOnly(2026, 12, 12), row.EvaluationDate);
        Assert.Equal(50, row.PreviousScore);
        Assert.Equal(new DateOnly(2026, 6, 1), row.PreviousEvaluationDate);
        Assert.Null(row.Details);
    }

    [Fact]
    public async Task GetRankingAsync_LifeInsuranceRow_IsRead()
    {
        SheetContains(Row(Convatec, "2026-12-12", 46, envelope: "LifeInsurance"));

        Assert.Equal(Envelope.LifeInsurance, Assert.Single(await CreateService().GetRankingAsync()).Envelope);
    }

    [Fact]
    public async Task GetRankingAsync_SameDate_RowWrittenLastWins()
    {
        SheetContains(Row(Convatec, "2026-12-12", 40), Row(Convatec, "2026-12-12", 46));

        var row = Assert.Single(await CreateService().GetRankingAsync());

        Assert.Equal(46, row.Score);
        Assert.Equal(40, row.PreviousScore);
    }

    [Fact]
    public async Task GetRankingAsync_SingleEvaluation_HasNoPreviousScore()
    {
        SheetContains(Row(Convatec, "2026-12-12", 46));

        var row = Assert.Single(await CreateService().GetRankingAsync());

        Assert.Null(row.PreviousScore);
        Assert.Null(row.PreviousEvaluationDate);
    }

    [Fact]
    public async Task GetRankingAsync_ArchivedRows_AreLeftOut()
    {
        SheetContains(
            Row(Convatec, "2026-12-12", 46, archived: true),
            Row(Porr, "2026-12-01", 70),
            Row(Porr, "2026-12-10", 80, archived: "TRUE"));

        var row = Assert.Single(await CreateService().GetRankingAsync());

        Assert.Equal(Porr, row.Isin);
        Assert.Equal(70, row.Score);
        Assert.Null(row.PreviousScore);
    }

    [Fact]
    public async Task GetRankingAsync_SortsByScoreThenDateDescending()
    {
        SheetContains(
            Row(Convatec, "2026-12-01", 46),
            Row(Porr, "2026-12-01", 70),
            Row(Essilor, "2026-12-10", 70));

        var ranking = await CreateService().GetRankingAsync();

        Assert.Equal([Essilor, Porr, Convatec], ranking.Select(r => r.Isin));
    }

    [Fact]
    public async Task GetRankingAsync_SortsByVerdictScoreThenScore()
    {
        const string apple = "US0378331005";
        SheetContains(
            Row(Convatec, "2026-12-14", 90),
            Row(Porr, "2026-12-01", 60, trend: 43),
            Row(Essilor, "2026-12-01", 70, trend: 43),
            Row(apple, "2026-12-01", 50, trend: 100));

        var ranking = await CreateService().GetRankingAsync();

        // Verdict scores: apple 79, Convatec 66, Essilor and Porr 62.
        Assert.Equal([apple, Convatec, Essilor, Porr], ranking.Select(r => r.Isin));
    }

    [Fact]
    public async Task GetRankingAsync_Row_ReturnsItsComponentsAndTheComputedScore()
    {
        SheetContains(Row(Porr, "2026-12-12", 72));

        var row = Assert.Single(await CreateService().GetRankingAsync());

        Assert.Equal((80, 60, 55, 2, 66), (row.Quality, row.Price, row.Trend, row.TrendPhase, row.VerdictScore));
        Assert.Equal(new DateOnly(2026, 12, 10), row.ChartDate);
        Assert.Equal(MoatVerdict.BuyPossible, row.Verdict);
    }

    [Fact]
    public async Task GetRankingAsync_FormerMethodRow_IsSkipped()
    {
        SheetContains(FormerMethodRow(Convatec, "2026-12-12", 46), Row(Porr, "2026-12-12", 72));

        Assert.Equal(Porr, Assert.Single(await CreateService().GetRankingAsync()).Isin);
    }

    [Fact]
    public async Task GetRankingAsync_RowWithoutChartDate_IsSkipped()
    {
        SheetContains([.. Row(Convatec, "2026-12-12", 46).Take(23)], Row(Porr, "2026-12-12", 72));

        Assert.Equal(Porr, Assert.Single(await CreateService().GetRankingAsync()).Isin);
    }

    [Fact]
    public async Task GetRankingAsync_HeldIsin_IsInPortfolioOnlyWithAPositiveValue()
    {
        SheetContains(Row(Convatec, "2026-12-12", 46), Row(Porr, "2026-12-12", 70), Row(Essilor, "2026-12-12", 60));
        _assets.Setup(a => a.GetAllAsync(It.IsAny<CancellationToken>()))
               .ReturnsAsync([Asset(" gb00bd3vfw73 ", 1200m), Asset(Porr, 0m), Asset(Essilor, null)]);

        var ranking = (await CreateService().GetRankingAsync()).ToDictionary(r => r.Isin);

        Assert.True(ranking[Convatec].InPortfolio);
        Assert.False(ranking[Porr].InPortfolio);
        Assert.False(ranking[Essilor].InPortfolio);
    }

    [Fact]
    public async Task GetRankingAsync_WatchlistMatchesNormalisedNameAndIgnoresItsIsin()
    {
        SheetContains(Row(Convatec, "2026-12-12", 46, name: "Convatec Group plc"), Row(Porr, "2026-12-12", 70, name: "Porr AG"));
        _watchlist.Setup(w => w.GetAllAsync(It.IsAny<CancellationToken>()))
                  .ReturnsAsync([new WatchlistItemDto("ConvaTec", "WRONGISIN"), new WatchlistItemDto("Other", Porr)]);

        var ranking = (await CreateService().GetRankingAsync()).ToDictionary(r => r.Isin);

        Assert.True(ranking[Convatec].InWatchlist);
        Assert.False(ranking[Porr].InWatchlist);
    }

    [Fact]
    public async Task GetRankingAsync_Filters_AreCombined()
    {
        SheetContains(
            Row(Convatec, "2026-12-12", 46, verdict: "Avoid"),
            Row(Porr, "2026-12-12", 70, verdict: "BuyAdvised"),
            Row(Essilor, "2026-12-12", 66, verdict: "BuyAdvised"));
        _assets.Setup(a => a.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync([Asset(Essilor, 500m)]);

        var ranking = await CreateService().GetRankingAsync(new EvaluationRankingFilter(MoatVerdict.BuyAdvised, InPortfolio: false));

        Assert.Equal(Porr, Assert.Single(ranking).Isin);
    }

    [Theory]
    [InlineData(MoatVerdict.BuyPossible, Convatec)]
    [InlineData(MoatVerdict.Watch, Porr)]
    public async Task GetRankingAsync_IntermediateVerdicts_AreReadAndFiltered(MoatVerdict verdict, string expectedIsin)
    {
        SheetContains(
            Row(Convatec, "2026-12-12", 70, verdict: "BuyPossible"),
            Row(Porr, "2026-12-12", 66, verdict: "Watch"),
            Row(Essilor, "2026-12-12", 66, verdict: "BuyAdvised"));

        var row = Assert.Single(await CreateService().GetRankingAsync(new EvaluationRankingFilter(verdict)));

        Assert.Equal(expectedIsin, row.Isin);
        Assert.Equal(verdict, row.Verdict);
    }

    [Fact]
    public async Task GetRankingAsync_IncludeDetails_AddsDetailsWithoutReport()
    {
        SheetContains(Row(Convatec, "2026-12-12", 46, detailsJson: DetailsJson, report: "# Long"));

        var row = Assert.Single(await CreateService().GetRankingAsync(includeDetails: true));

        Assert.NotNull(row.Details);
        Assert.Equal(8, row.Details!.Criteria["switchingCost"].Score);
        Assert.Equal(215m, row.Details.Valuation!.EntryPrice);
    }

    [Fact]
    public async Task GetRankingAsync_UnreadableRow_IsSkipped()
    {
        SheetContains(Row(Convatec, "pas une date", 46), Row(Porr, "2026-12-12", 70, verdict: "Peut-être"), Row(Essilor, "2026-12-12", 60));

        var row = Assert.Single(await CreateService().GetRankingAsync());

        Assert.Equal(Essilor, row.Isin);
    }

    [Fact]
    public async Task GetRankingAsync_DateStoredAsSerialNumber_IsRead()
    {
        // 46368 days after 1899-12-30 = 2026-12-12: what the sheet returns if someone retypes the date by hand.
        var row = Row(Convatec, "x", 46).ToList();
        row[9] = 46368L;
        SheetContains(row);

        var ranked = Assert.Single(await CreateService().GetRankingAsync());

        Assert.Equal(new DateOnly(2026, 12, 12), ranked.EvaluationDate);
    }

    [Fact]
    public async Task GetRankingAsync_CalledTwice_ReadsSheetOnce()
    {
        SheetContains(Row(Convatec, "2026-12-12", 46));
        var service = CreateService();

        await service.GetRankingAsync();
        await service.GetRankingAsync();

        _sheets.Verify(s => s.GetRangeAsync(Sheet, It.IsAny<CancellationToken>()), Times.Once);
    }

    // --- GetHistoryAsync ---

    [Fact]
    public async Task GetHistoryAsync_ReturnsAllEvaluationsOfTheIsinNewestFirstWithDetailsAndReport()
    {
        SheetContains(
            Row(Convatec, "2026-01-10", 40, archived: true, detailsJson: DetailsJson, report: "# Ancien", id: "a"),
            Row(Porr, "2026-12-12", 70),
            Row(Convatec, "2026-12-12", 46, detailsJson: DetailsJson, report: "# Récent", id: "b"));

        var history = await CreateService().GetHistoryAsync("gb00bd3vfw73");

        Assert.Equal(["b", "a"], history.Select(e => e.EvaluationId));
        Assert.True(history[1].IsArchived);
        Assert.Equal("# Récent", history[0].ReportMarkdown);
        Assert.Equal("Faible", history[0].Details!.Decorrelation);
        Assert.Equal(215.5m, history[0].EntryPrice);
        Assert.Equal("GBX", history[0].Currency);
    }

    [Fact]
    public async Task GetHistoryAsync_InvalidDetailsJson_KeepsEvaluationWithoutDetails()
    {
        SheetContains(Row(Convatec, "2026-12-12", 46, detailsJson: "{pas du json"));

        var evaluation = Assert.Single(await CreateService().GetHistoryAsync(Convatec));

        Assert.Null(evaluation.Details);
        Assert.Equal(46, evaluation.Score);
    }

    [Fact]
    public async Task GetHistoryAsync_UnknownIsin_ReturnsEmpty()
    {
        SheetContains(Row(Convatec, "2026-12-12", 46));

        Assert.Empty(await CreateService().GetHistoryAsync(Porr));
    }

    // --- SaveAsync ---

    [Fact]
    public async Task SaveAsync_ValidInput_AppendsTwentyFourCellsWithTodayAsDate()
    {
        SheetContains();
        IReadOnlyList<object>? appended = null;
        _sheets.Setup(s => s.AppendRowAsync(Sheet, It.IsAny<IReadOnlyList<object>>(), It.IsAny<CancellationToken>()))
               .Callback<string, IReadOnlyList<object>, CancellationToken>((_, row, _) => appended = row)
               .Returns(Task.CompletedTask);

        var saved = await CreateService().SaveAsync(StockEvaluationValidatorTests.ValidInput());

        Assert.NotNull(appended);
        Assert.Equal(24, appended!.Count);
        Assert.Equal(saved.EvaluationId, appended[0]);
        Assert.True(Guid.TryParse(saved.EvaluationId, out _));
        Assert.Equal(Convatec, appended[1]);
        Assert.Equal("Large", appended[6]);
        Assert.Equal("Moat", appended[8]);
        Assert.Equal("2026-12-14", appended[9]);
        Assert.Equal(46, appended[10]);
        Assert.Equal(90, appended[11]);
        Assert.Equal(215m, appended[12]);
        Assert.Contains("\"switchingCost\"", (string)appended[15]);
        Assert.DoesNotContain("Rapport", (string)appended[15]);
        Assert.Equal(false, appended[16]);
        Assert.Equal("# Rapport", appended[17]);
        Assert.Equal([51, 40, 50, 2, "Watch", "2026-12-10"], appended.Skip(18));
    }

    [Fact]
    public async Task SaveAsync_IsinWithArchivedRows_RestoresThem()
    {
        SheetContains(
            Row(Porr, "2026-01-01", 70, archived: true),
            Row(Convatec, "2026-01-10", 40, archived: true),
            Row(Convatec, "2026-02-10", 42, archived: false),
            Row(Convatec, "2026-03-10", 44, archived: "TRUE"));
        IReadOnlyList<SheetCellUpdate>? updates = null;
        _sheets.Setup(s => s.UpdateCellsAsync(Sheet, It.IsAny<IReadOnlyList<SheetCellUpdate>>(), It.IsAny<CancellationToken>()))
               .Callback<string, IReadOnlyList<SheetCellUpdate>, CancellationToken>((_, u, _) => updates = u)
               .Returns(Task.CompletedTask);

        await CreateService().SaveAsync(StockEvaluationValidatorTests.ValidInput());

        // Header is row 1: the Convatec rows are rows 3 and 5; column Q (index 16) is IsArchived.
        Assert.Equal([new SheetCellUpdate(3, 16, false), new SheetCellUpdate(5, 16, false)], updates);
    }

    [Fact]
    public async Task SaveAsync_NoArchivedRows_WritesNothingElse()
    {
        SheetContains(Row(Convatec, "2026-01-10", 40));

        await CreateService().SaveAsync(StockEvaluationValidatorTests.ValidInput());

        _sheets.Verify(s => s.UpdateCellsAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<SheetCellUpdate>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SaveAsync_InvalidInput_ThrowsAndWritesNothing()
    {
        SheetContains();

        await Assert.ThrowsAsync<StockEvaluationValidationException>(
            () => CreateService().SaveAsync(StockEvaluationValidatorTests.ValidInput(isin: "XX")));

        _sheets.Verify(s => s.AppendRowAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<object>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SaveAsync_AfterARankingRead_NextRankingReadsTheSheetAgain()
    {
        SheetContains(Row(Convatec, "2026-01-10", 40));
        var service = CreateService();
        await service.GetRankingAsync();

        await service.SaveAsync(StockEvaluationValidatorTests.ValidInput());
        await service.GetRankingAsync();

        // First ranking, fresh read before restoring archived rows, second ranking.
        _sheets.Verify(s => s.GetRangeAsync(Sheet, It.IsAny<CancellationToken>()), Times.Exactly(3));
    }

    // --- ArchiveAsync ---

    [Fact]
    public async Task ArchiveAsync_KnownIsin_ArchivesItsActiveRowsAndReturnsRowCount()
    {
        SheetContains(
            Row(Convatec, "2026-01-10", 40, archived: true),
            Row(Porr, "2026-12-12", 70),
            Row(Convatec, "2026-12-12", 46));
        IReadOnlyList<SheetCellUpdate>? updates = null;
        _sheets.Setup(s => s.UpdateCellsAsync(Sheet, It.IsAny<IReadOnlyList<SheetCellUpdate>>(), It.IsAny<CancellationToken>()))
               .Callback<string, IReadOnlyList<SheetCellUpdate>, CancellationToken>((_, u, _) => updates = u)
               .Returns(Task.CompletedTask);

        var found = await CreateService().ArchiveAsync(" gb00bd3vfw73");

        Assert.Equal(2, found);
        Assert.Equal([new SheetCellUpdate(4, 16, true)], updates);
    }

    [Fact]
    public async Task ArchiveAsync_UnknownIsin_ReturnsZeroAndWritesNothing()
    {
        SheetContains(Row(Convatec, "2026-12-12", 46));

        Assert.Equal(0, await CreateService().ArchiveAsync(Porr));

        _sheets.Verify(s => s.UpdateCellsAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<SheetCellUpdate>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ArchiveAsync_AfterARankingRead_RemovesTheStockFromTheNextRanking()
    {
        var active   = Row(Convatec, "2026-12-12", 46);
        var archived = Row(Convatec, "2026-12-12", 46, archived: true);
        IReadOnlyList<IReadOnlyList<object>> before = [Header, active];
        IReadOnlyList<IReadOnlyList<object>> after  = [Header, archived];
        _sheets.SetupSequence(s => s.GetRangeAsync(Sheet, It.IsAny<CancellationToken>()))
               .ReturnsAsync(before).ReturnsAsync(before).ReturnsAsync(after);
        var service = CreateService();
        await service.GetRankingAsync();

        await service.ArchiveAsync(Convatec);

        Assert.Empty(await service.GetRankingAsync());
    }
}

using InvestissementsDashboard.Client.Resources;
using InvestissementsDashboard.Client.Services;
using InvestissementsDashboard.Shared.Constants;
using InvestissementsDashboard.Shared.Models;
using InvestissementsDashboard.Shared.Models.Evaluations;
using Microsoft.Extensions.DependencyInjection;
using InvestissementsDashboard.Client.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace InvestissementsDashboard.Client.Tests.Helpers;

internal static class TestData
{
    private static readonly System.Resources.ResourceManager _rm = new(
        "InvestissementsDashboard.Client.Resources.Translations",
        typeof(Translations).Assembly);

    public static string Translate(string key) => _rm.GetString(key) ?? key;

    public static void AddLocalizationMock(this IServiceCollection services)
    {
        var mock = new Mock<ILocalizationService>();
        mock.Setup(l => l.Translate(It.IsAny<string>()))
            .Returns<string>(key => _rm.GetString(key) ?? key);
        services.AddSingleton(mock.Object);
    }

    public static void AddAgentViewModel(this IServiceCollection services, IAgentRunner? runner = null)
        => services.AddSingleton(new AgentViewModel(NullLogger<AgentViewModel>.Instance, runner));

    public static void AddAssetViewModel(this IServiceCollection services, IAgentRunner? runner = null)
        => services.AddSingleton(new AssetViewModel(runner));

    public static void AddPrivacyModeMock(this IServiceCollection services, bool isHidden = false)
    {
        var mock = new Mock<IPrivacyModeService>();
        mock.SetupGet(p => p.IsHidden).Returns(isHidden);
        services.AddSingleton(mock.Object);
    }

    public static AssetDto Asset(
        string  name         = "Test",
        string  assetClass   = "Stocks",
        string  supportType  = "PEA",
        string  support      = "PEA TR",
        string  assetType    = "ETF_Stocks",
        string  sector       = "",
        string  information  = "",
        string  geography    = "",
        int     risk         = 3,
        decimal currentTotal = 1000m,
        decimal? unrealizedGain = null,
        decimal? roi         = null,
        decimal? yield       = null,
        int     id           = 1,
        decimal? dividends   = null) =>
        new(id, name, assetClass, supportType, support, assetType, sector, information, geography,
            risk, null, null, dividends, currentTotal, unrealizedGain, yield, roi, 0m);

    public static SnapshotDto Snapshot(
        DateOnly? date           = null,
        decimal   netCapital     = 10_000m,
        decimal?  lifeStrategy   = 100m,
        decimal?  msciWorld      = 100m,
        decimal   totalPurchases = 10_000m,
        decimal   totalReturns   = 0m,
        decimal?  totalSales     = null) =>
        new(date ?? new DateOnly(2025, 1, 1), netCapital, lifeStrategy, msciWorld, totalPurchases, totalReturns, totalSales);

    public static readonly IReadOnlyList<AssetTypeReferenceDto> DefaultAssetTypeReference =
    [
        new(1, "Stock",         "Action",                 true),
        new(2, "ETF_Stocks",    "ETF Actions",            true),
        new(3, "ETF_Bunds",     "ETF Obligations",        false),
        new(4, "MarketBonds",   "Obligations cotées",     true),
        new(5, "UnlistedBonds", "Obligations non cotées", true),
        new(6, "Savings",       "Épargne",                false),
    ];

    public static PerformancePointDto PerformancePoint(
        DateOnly? date          = null,
        decimal   roic          = 100m,
        decimal?  lifeStrategy  = 100m,
        decimal?  msciWorld     = 100m) =>
        new(date ?? new DateOnly(2025, 1, 1), roic, lifeStrategy, msciWorld);

    // Fictitious names and ISINs only: the repository is public.
    public static EvaluationRankingRow EvaluationRow(
        string isin = "XX0000000001", string name = "Alpha Industries", int score = 70,
        MoatVerdict verdict = MoatVerdict.Go, DateOnly? date = null, string country = "France",
        Envelope envelope = Envelope.PEA, bool inPortfolio = false, bool inWatchlist = false,
        int? previousScore = null, DateOnly? previousDate = null, string sector = "Industrial") =>
        new(isin, "ALPH", name, country, sector, CapSize.Mid, envelope, EvaluationType.Moat,
            date ?? new DateOnly(2026, 12, 1), score, MoatCriteria.ScoreMax, verdict, null, null, "Synthèse.",
            previousScore, previousDate, inPortfolio, inWatchlist);

    // TimeProvider.System would make the age of a chart depend on the day the tests run.
    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    /// <summary>Clock stopped on 2026-12-21.</summary>
    public static void AddFixedTime(this IServiceCollection services) => services.AddSingleton<TimeProvider>(new FixedTimeProvider());

    /// <summary>The same row scored with the v2 method: Q 80, P 60, T 55 in phase 2.</summary>
    public static EvaluationRankingRow AsV2(this EvaluationRankingRow row, int verdictScore = 66,
        MoatVerdict verdict = MoatVerdict.BuyPossible, DateOnly? chartDate = null) =>
        row with
        {
            Quality = 80, Price = 60, Trend = 55, TrendPhase = 2, VerdictScore = verdictScore, Verdict = verdict,
            ChartDate = chartDate ?? new DateOnly(2026, 12, 15), MethodVersion = VerdictMethod.V2
        };

    /// <summary>The same evaluation scored with the v2 method: Q 80, P 60, T 55 in phase 2.</summary>
    public static StockEvaluation AsV2(this StockEvaluation evaluation, int verdictScore = 66,
        MoatVerdict verdict = MoatVerdict.BuyPossible, DateOnly? chartDate = null) =>
        evaluation with
        {
            Quality = 80, Price = 60, Trend = 55, TrendPhase = 2, VerdictScore = verdictScore, Verdict = verdict,
            ChartDate = chartDate ?? new DateOnly(2026, 12, 15), MethodVersion = VerdictMethod.V2
        };

    public static MoatDetails MoatDetails(int criterionScore = 7, bool partialData = false) =>
        new(MoatCriteria.Keys.ToDictionary(k => k, k => new MoatCriterion(criterionScore, $"Commentaire {k}", partialData)),
            "Faible corrélation.", new MoatValuation(42.5m, 15m, 9m, 38m),
            ["Catalyseur 1"], ["Risque 1"]);

    public static StockEvaluation Evaluation(
        string isin = "XX0000000001", string name = "Alpha Industries", int score = 70,
        MoatVerdict verdict = MoatVerdict.Go, DateOnly? date = null, bool isArchived = false,
        MoatDetails? details = null, string? report = "# Rapport", string sector = "Industrial") =>
        new(Guid.NewGuid().ToString(), isin, "ALPH", name, "France", sector, CapSize.Mid, Envelope.PEA,
            EvaluationType.Moat, date ?? new DateOnly(2026, 12, 1), score, MoatCriteria.ScoreMax, verdict, 38m, "EUR",
            "Synthèse.", isArchived, details ?? MoatDetails(), report);
}

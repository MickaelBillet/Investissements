using InvestissementsDashboard.Shared.Models.Evaluations;

namespace InvestissementsDashboard.Shared.Constants;

/// <summary>
/// Rules of the v2 verdict: a score out of 100 made of quality (Q), price (P) and trend (T), and a veto in Weinstein
/// phase 4. Shared by the Api, which checks them, the MCP schema, which announces them, and the dashboard.
/// </summary>
public static class VerdictMethod
{
    /// <summary>Verdict drawn from the moat score alone. Rows written before v2 have an empty cell, read as v1.</summary>
    public const string V1 = "v1";
    public const string V2 = "v2";

    public static readonly IReadOnlyList<string> Versions = [V1, V2];

    /// <summary>Highest value of Q, P, T and of the verdict score.</summary>
    public const int ScoreMax = 100;

    public const decimal QualityWeight = 0.35m;
    public const decimal PriceWeight   = 0.35m;
    public const decimal TrendWeight   = 0.30m;

    public const int BuyAdvisedThreshold  = 75;
    public const int BuyPossibleThreshold = 60;
    public const int WatchThreshold       = 45;

    public const int FirstTrendPhase = 1;
    public const int LastTrendPhase  = 4;

    /// <summary>Declining phase: the stock is to be avoided whatever its score.</summary>
    public const int VetoTrendPhase = 4;

    /// <summary>Gap accepted between a score computed by the client and ours: it may round differently.</summary>
    public const int RoundingTolerance = 1;

    /// <summary>Beyond this age, the trend read on the chart is no longer reliable.</summary>
    public const int ChartMaxAgeDays = 14;

    /// <summary>The price component moves in steps, one per band of gap between the price and the entry price.</summary>
    public static readonly IReadOnlyList<int> PriceValues = [100, 80, 60, 40, 20, 0];

    /// <summary>Verdicts a new evaluation may carry.</summary>
    public static readonly IReadOnlyList<MoatVerdict> Verdicts =
        [MoatVerdict.BuyAdvised, MoatVerdict.BuyPossible, MoatVerdict.Watch, MoatVerdict.Avoid];

    /// <summary>The moat score, out of <see cref="MoatCriteria.ScoreMax"/>, brought to 100.</summary>
    public static int ComputeQuality(int moatScore) => Round((decimal)moatScore * ScoreMax / MoatCriteria.ScoreMax);

    public static int ComputeScore(int quality, int price, int trend)
        => Round(QualityWeight * quality + PriceWeight * price + TrendWeight * trend);

    public static MoatVerdict ExpectedVerdict(int verdictScore, int trendPhase) => verdictScore switch
    {
        _ when trendPhase == VetoTrendPhase => MoatVerdict.Avoid,
        >= BuyAdvisedThreshold              => MoatVerdict.BuyAdvised,
        >= BuyPossibleThreshold             => MoatVerdict.BuyPossible,
        >= WatchThreshold                   => MoatVerdict.Watch,
        _                                   => MoatVerdict.Avoid,
    };

    public static bool IsLegacy(string? methodVersion)
        => !string.Equals(methodVersion, V2, StringComparison.OrdinalIgnoreCase);

    public static bool IsChartStale(DateOnly chartDate, DateOnly today)
        => today.DayNumber - chartDate.DayNumber > ChartMaxAgeDays;

    // Half up, as a person rounds; the default of .NET would round 62.5 down to 62.
    private static int Round(decimal value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
}

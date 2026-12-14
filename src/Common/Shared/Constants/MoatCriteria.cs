namespace InvestissementsDashboard.Shared.Constants;

/// <summary>
/// The nine criteria of the moat grid, as keys of <c>DetailsJson.criteria</c>. Shared by the Api, which validates
/// them, and the dashboard, which draws them in this order.
/// </summary>
public static class MoatCriteria
{
    public const string SwitchingCost  = "switchingCost";
    public const string PricingPower   = "pricingPower";
    public const string GrowthNature   = "growthNature";
    public const string GuidanceTrack  = "guidanceTrack";
    public const string Competition    = "competition";
    public const string RevenueGrowth7 = "revenueGrowth7";
    public const string FreeCashFlow   = "freeCashFlow";
    public const string Roe15          = "roe15";
    public const string NetDebtEbitda2 = "netDebtEbitda2";

    public static readonly IReadOnlyList<string> Keys =
    [
        SwitchingCost, PricingPower, GrowthNature, GuidanceTrack, Competition,
        RevenueGrowth7, FreeCashFlow, Roe15, NetDebtEbitda2,
    ];

    /// <summary>Highest score of a single criterion.</summary>
    public const int CriterionMax = 10;

    /// <summary>Highest total score: nine criteria scored out of ten.</summary>
    public const int ScoreMax = 90;

    /// <summary>Lowest total score that gives a GO verdict.</summary>
    public const int GoThreshold = 64;
}

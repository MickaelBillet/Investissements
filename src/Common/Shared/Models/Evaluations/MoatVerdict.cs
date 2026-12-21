using System.Text.Json.Serialization;

namespace InvestissementsDashboard.Shared.Models.Evaluations;

/// <summary>
/// Conclusion of an evaluation. The first four belong to the v2 method (<see cref="Constants.VerdictMethod"/>); the
/// others are the v1 verdicts, kept only to read the existing rows: a new evaluation can no longer use them.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<MoatVerdict>))]
public enum MoatVerdict
{
    /// <summary>v2: verdict score of 75 or more.</summary>
    BuyAdvised,

    /// <summary>v2: verdict score from 60 to 74.</summary>
    BuyPossible,

    /// <summary>v2: verdict score from 45 to 59.</summary>
    Watch,

    /// <summary>v2: verdict score below 45, or a stock in Weinstein phase 4 whatever its score.</summary>
    Avoid,

    /// <summary>v1, read only: buy.</summary>
    Go,

    /// <summary>v1, read only: buy only once a price or a catalyst is reached.</summary>
    ConditionalGo,

    /// <summary>v1, read only: good quality, but no catalyst.</summary>
    Neutral,

    /// <summary>v1, read only: do not buy.</summary>
    NoGo,
}

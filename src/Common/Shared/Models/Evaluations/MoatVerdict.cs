using System.Text.Json.Serialization;

namespace InvestissementsDashboard.Shared.Models.Evaluations;

/// <summary>Conclusion of an evaluation, drawn from its verdict score (<see cref="Constants.VerdictMethod"/>).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<MoatVerdict>))]
public enum MoatVerdict
{
    /// <summary>Verdict score of 75 or more.</summary>
    BuyAdvised,

    /// <summary>Verdict score from 60 to 74.</summary>
    BuyPossible,

    /// <summary>Verdict score from 45 to 59.</summary>
    Watch,

    /// <summary>Verdict score below 45, or a stock in Weinstein phase 4 whatever its score.</summary>
    Avoid,
}

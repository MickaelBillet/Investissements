using System.Text.Json.Serialization;

namespace InvestissementsDashboard.Shared.Models.Evaluations;

/// <summary>Conclusion of a moat evaluation.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<MoatVerdict>))]
public enum MoatVerdict
{
    /// <summary>Buy: the score reaches <c>MoatCriteria.GoThreshold</c> and the valuation is acceptable.</summary>
    Go,

    /// <summary>Buy only once a price or a catalyst is reached.</summary>
    ConditionalGo,

    /// <summary>Good quality, but no catalyst.</summary>
    Neutral,

    /// <summary>Do not buy.</summary>
    NoGo,
}

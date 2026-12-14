using System.Text.Json.Serialization;

namespace InvestissementsDashboard.Shared.Models.Evaluations;

/// <summary>Conclusion of a moat evaluation.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<MoatVerdict>))]
public enum MoatVerdict
{
    Go,
    NoGo,
}

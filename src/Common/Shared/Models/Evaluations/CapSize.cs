using System.Text.Json.Serialization;

namespace InvestissementsDashboard.Shared.Models.Evaluations;

/// <summary>Market capitalisation band of an evaluated company.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CapSize>))]
public enum CapSize
{
    Small,
    Mid,
    Large,
}

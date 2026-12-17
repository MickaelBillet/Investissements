using System.Text.Json.Serialization;

namespace InvestissementsDashboard.Shared.Models.Evaluations;

/// <summary>Tax envelope the evaluated stock would be held in.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<Envelope>))]
public enum Envelope
{
    PEA,
    CTO,
    LifeInsurance,
}

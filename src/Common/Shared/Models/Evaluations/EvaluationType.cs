using System.Text.Json.Serialization;

namespace InvestissementsDashboard.Shared.Models.Evaluations;

/// <summary>Grid an evaluation was scored with. Only the moat grid exists so far; the stress test will be added here.</summary>
// Names rather than numbers in JSON and in the sheet: the MCP client writes them, and a human reads the sheet.
[JsonConverter(typeof(JsonStringEnumConverter<EvaluationType>))]
public enum EvaluationType
{
    Moat,
}

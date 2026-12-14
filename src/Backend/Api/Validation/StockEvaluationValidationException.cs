namespace InvestissementsDashboard.Api.Validation;

/// <summary>An evaluation was refused; <see cref="Errors"/> lists every reason, in French, for the MCP client.</summary>
internal sealed class StockEvaluationValidationException(IReadOnlyList<string> errors)
    : Exception("Évaluation refusée : " + string.Join(" ", errors))
{
    public IReadOnlyList<string> Errors { get; } = errors;
}

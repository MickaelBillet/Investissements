using InvestissementsDashboard.Shared.Models.Evaluations;

namespace InvestissementsDashboard.Api.Services;

/// <summary>Optional filters of the ranking; a null criterion does not filter.</summary>
public sealed record EvaluationRankingFilter(MoatVerdict? Verdict = null, bool? InPortfolio = null, bool? InWatchlist = null, string? MethodVersion = null);

/// <summary>
/// Stock evaluations of the <c>StockEvaluations</c> sheet, shared by the REST endpoints and the MCP tools so that both
/// apply the same rules.
/// </summary>
public interface IStockEvaluationService
{
    /// <summary>
    /// One row per ISIN that still has a non-archived evaluation: the latest one, with the previous score of the same
    /// type, sorted by verdict score (v1 rows, which have none, come last), moat score then date, all descending.
    /// </summary>
    /// <param name="includeDetails">Adds the parsed details (never the full report, too large for a list).</param>
    Task<IReadOnlyList<EvaluationRankingRow>> GetRankingAsync(
        EvaluationRankingFilter? filter = null, bool includeDetails = false, CancellationToken ct = default);

    /// <summary>Every evaluation of the ISIN, archived ones included, newest first, with details and report.</summary>
    Task<IReadOnlyList<StockEvaluation>> GetHistoryAsync(string isin, CancellationToken ct = default);

    /// <summary>
    /// Validates and appends an evaluation, then restores the archived evaluations of the same ISIN. Throws
    /// <c>StockEvaluationValidationException</c> when the input is refused.
    /// </summary>
    Task<StockEvaluation> SaveAsync(Validation.StockEvaluationInput input, CancellationToken ct = default);

    /// <summary>Archives every evaluation of the ISIN (nothing is deleted); returns how many rows it found.</summary>
    Task<int> ArchiveAsync(string isin, CancellationToken ct = default);
}

using InvestissementsDashboard.Shared.Models.Evaluations;

namespace InvestissementsDashboard.Client.Services;

/// <summary>Reads and archives the stock evaluations (<c>/api/evaluations</c>). Saving goes through the MCP tool only.</summary>
public interface IEvaluationService
{
    /// <summary>The latest non-archived evaluation of each stock, without details.</summary>
    Task<IReadOnlyList<EvaluationRankingRow>> GetRankingAsync(CancellationToken ct = default);

    /// <summary>Every evaluation of the stock, archived ones included, most recent first; empty when the ISIN is unknown.</summary>
    Task<IReadOnlyList<StockEvaluation>> GetHistoryAsync(string isin, CancellationToken ct = default);

    /// <summary>Removes the stock from the ranking; false when the Api knows no evaluation for this ISIN.</summary>
    Task<bool> ArchiveAsync(string isin, CancellationToken ct = default);
}

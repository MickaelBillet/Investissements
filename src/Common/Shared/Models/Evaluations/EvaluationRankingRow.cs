namespace InvestissementsDashboard.Shared.Models.Evaluations;

/// <summary>
/// One line of the ranking: the latest non-archived evaluation of a stock, with its previous score and whether the
/// stock is held or followed. Holding and following are computed on each read, never stored.
/// </summary>
/// <param name="PreviousScore">Score of the previous non-archived evaluation of the same stock and type, if any.</param>
/// <param name="InPortfolio">An asset with this ISIN has a current value above zero.</param>
/// <param name="InWatchlist">The watchlist holds a stock with the same normalised name.</param>
/// <param name="Details">Only filled when explicitly requested (MCP <c>includeDetails</c>), without the full report.</param>
public record EvaluationRankingRow(
    string Isin,
    string Ticker,
    string Name,
    string Country,
    string Sector,
    CapSize CapSize,
    Envelope Envelope,
    EvaluationType Type,
    DateOnly EvaluationDate,
    int Score,
    int ScoreMax,
    MoatVerdict Verdict,
    decimal? EntryPrice,
    string? Currency,
    string Summary,
    int? PreviousScore,
    DateOnly? PreviousEvaluationDate,
    bool InPortfolio,
    bool InWatchlist,
    MoatDetails? Details = null
);

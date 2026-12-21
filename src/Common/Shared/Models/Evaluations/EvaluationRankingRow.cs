using InvestissementsDashboard.Shared.Constants;

namespace InvestissementsDashboard.Shared.Models.Evaluations;

/// <summary>
/// One line of the ranking: the latest non-archived evaluation of a stock, with its previous score and whether the
/// stock is held or followed. Holding and following are computed on each read, never stored.
/// </summary>
/// <param name="PreviousScore">Score of the previous non-archived evaluation of the same stock and type, if any.</param>
/// <param name="InPortfolio">An asset with this ISIN has a current value above zero.</param>
/// <param name="InWatchlist">The watchlist holds a stock with the same normalised name.</param>
/// <param name="Details">Only filled when explicitly requested (MCP <c>includeDetails</c>), without the full report.</param>
/// <param name="Quality">Q: the moat score brought to 100. Like the next fields, null in v1.</param>
/// <param name="Price">P, out of 100: how the market price compares with the entry price. Not an amount.</param>
/// <param name="Trend">T, out of 100: Weinstein trend.</param>
/// <param name="TrendPhase">Weinstein phase, 1 to 4, read on the chart.</param>
/// <param name="VerdictScore">Weighted sum of Q, P and T, out of 100 (see <see cref="VerdictMethod"/>).</param>
/// <param name="ChartDate">Date of the chart the trend was read on.</param>
/// <param name="MethodVersion"><see cref="VerdictMethod.V1"/> or <see cref="VerdictMethod.V2"/>.</param>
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
    MoatDetails? Details = null,
    int? Quality = null,
    int? Price = null,
    int? Trend = null,
    int? TrendPhase = null,
    int? VerdictScore = null,
    DateOnly? ChartDate = null,
    string MethodVersion = VerdictMethod.V1
);

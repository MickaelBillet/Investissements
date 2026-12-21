using InvestissementsDashboard.Shared.Constants;

namespace InvestissementsDashboard.Shared.Models.Evaluations;

/// <summary>One row of the <c>StockEvaluations</c> sheet: an evaluation of a stock at a given date.</summary>
/// <param name="Details">Parsed <c>DetailsJson</c>; <see langword="null"/> when not requested or unreadable.</param>
/// <param name="ReportMarkdown">Full report; <see langword="null"/> when not requested or empty.</param>
/// <param name="Quality">Q: the moat score brought to 100. Like the next fields, null in v1.</param>
/// <param name="Price">P, out of 100: how the market price compares with the entry price. Not an amount.</param>
/// <param name="Trend">T, out of 100: Weinstein trend.</param>
/// <param name="TrendPhase">Weinstein phase, 1 to 4, read on the chart.</param>
/// <param name="VerdictScore">Weighted sum of Q, P and T, out of 100 (see <see cref="VerdictMethod"/>).</param>
/// <param name="ChartDate">Date of the chart the trend was read on.</param>
/// <param name="MethodVersion"><see cref="VerdictMethod.V1"/> or <see cref="VerdictMethod.V2"/>.</param>
public record StockEvaluation(
    string EvaluationId,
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
    bool IsArchived,
    MoatDetails? Details = null,
    string? ReportMarkdown = null,
    int? Quality = null,
    int? Price = null,
    int? Trend = null,
    int? TrendPhase = null,
    int? VerdictScore = null,
    DateOnly? ChartDate = null,
    string MethodVersion = VerdictMethod.V1
);

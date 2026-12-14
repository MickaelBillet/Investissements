namespace InvestissementsDashboard.Shared.Models.Evaluations;

/// <summary>One row of the <c>StockEvaluations</c> sheet: an evaluation of a stock at a given date.</summary>
/// <param name="Details">Parsed <c>DetailsJson</c>; <see langword="null"/> when not requested or unreadable.</param>
/// <param name="ReportMarkdown">Full report; <see langword="null"/> when not requested or empty.</param>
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
    string? ReportMarkdown = null
);

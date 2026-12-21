using InvestissementsDashboard.Shared.Models.Evaluations;

namespace InvestissementsDashboard.Api.Validation;

// Arguments of the MCP tool save_stock_evaluation, as the client sends them. Everything is nullable and enums are
// strings on purpose: a missing or misspelt field must reach StockEvaluationValidator, which names it in an explicit
// message, instead of failing inside the JSON deserializer with a message the model cannot act on.

/// <summary>Input of <c>save_stock_evaluation</c>.</summary>
/// <param name="EvaluationDate"><c>yyyy-MM-dd</c>; today when omitted, to export an older analysis at its own date.</param>
public sealed record StockEvaluationInput(
    string? Isin,
    string? Ticker,
    string? Name,
    string? Country,
    string? Sector,
    string? CapSize,
    string? Envelope,
    string? Type,
    string? EvaluationDate,
    int? Score,
    int? ScoreMax,
    string? Verdict,
    decimal? EntryPrice,
    string? Currency,
    string? Summary,
    MoatDetailsInput? Details,
    int? Quality = null,
    int? Price = null,
    int? Trend = null,
    int? TrendPhase = null,
    int? VerdictScore = null,
    string? ChartDate = null,
    string? MethodVersion = null
);

/// <summary>The <c>details</c> argument: the structure of <c>DetailsJson</c>, report included.</summary>
public sealed record MoatDetailsInput(
    Dictionary<string, MoatCriterionInput?>? Criteria,
    string? Decorrelation,
    MoatValuation? Valuation,
    List<string>? Catalysts,
    List<string>? CounterThesis,
    string? ReportMarkdown
);

public sealed record MoatCriterionInput(int? Score, string? Comment, bool? PartialData);

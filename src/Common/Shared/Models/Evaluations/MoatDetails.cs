namespace InvestissementsDashboard.Shared.Models.Evaluations;

/// <summary>One criterion of the moat grid.</summary>
/// <param name="Score">Out of <see cref="Constants.MoatCriteria.CriterionMax"/>.</param>
/// <param name="PartialData">The score rests on incomplete data: shown with a warning marker.</param>
public record MoatCriterion(int Score, string Comment, bool PartialData);

/// <summary>Valuation figures quoted by the evaluation; any of them may be unknown.</summary>
public record MoatValuation(decimal? Price, decimal? Per, decimal? EvEbitda, decimal? EntryPrice);

/// <summary>
/// Content of the <c>DetailsJson</c> column for a moat evaluation. The full report is stored in its own column
/// (<see cref="StockEvaluation.ReportMarkdown"/>) because a sheet cell holds at most 50 000 characters.
/// </summary>
/// <param name="Criteria">Keyed by <see cref="Constants.MoatCriteria.Keys"/>.</param>
public record MoatDetails(
    IReadOnlyDictionary<string, MoatCriterion> Criteria,
    string? Decorrelation,
    MoatValuation? Valuation,
    IReadOnlyList<string> Catalysts,
    IReadOnlyList<string> CounterThesis
);

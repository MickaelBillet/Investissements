using InvestissementsDashboard.Shared.Models.Evaluations;

namespace InvestissementsDashboard.Client.Model;

/// <summary>One moat criterion of a stock, as a point of the comparison radar.</summary>
public sealed record CriterionPoint(string Key, int Score);

/// <summary>A stock in the comparison: its latest evaluation, its status and one point per criterion, in grid order.</summary>
public sealed record ComparedEvaluation(StockEvaluation Evaluation, EvaluationStatus Status, IReadOnlyList<CriterionPoint> Points);

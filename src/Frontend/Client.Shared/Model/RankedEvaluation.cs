using InvestissementsDashboard.Shared.Models.Evaluations;

namespace InvestissementsDashboard.Client.Model;

/// <summary>A ranking row with its rank in the whole ranking (filters do not renumber) and its status.</summary>
public sealed record RankedEvaluation(int Rank, EvaluationRankingRow Row, EvaluationStatus Status);

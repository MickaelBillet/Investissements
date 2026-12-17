using InvestissementsDashboard.Client.Model;
using InvestissementsDashboard.Shared.Constants;
using InvestissementsDashboard.Shared.Models.Evaluations;
using MudBlazor;

namespace InvestissementsDashboard.Client.Utils;

/// <summary>Presentation rules of the moat scores and verdicts, shared by the ranking, the details and the comparison.</summary>
public static class ScoreBand
{
    /// <summary>Below this score, a stock is clearly out: the orange band runs from here to the Go threshold.</summary>
    public const int MediumThreshold = 50;

    public static Color ColorFor(int score) => score switch
    {
        >= MoatCriteria.GoThreshold => Color.Success,
        >= MediumThreshold          => Color.Warning,
        _                           => Color.Error,
    };

    // ConditionalGo is a Go held back by price or timing, so it keeps a positive colour, distinct from Go.
    public static Color ColorFor(MoatVerdict verdict) => verdict switch
    {
        MoatVerdict.Go            => Color.Success,
        MoatVerdict.ConditionalGo => Color.Info,
        MoatVerdict.Neutral       => Color.Default,
        _                         => Color.Error,
    };

    /// <summary>Colour of a criterion bar: the criterion scale (0–10) mapped on the same bands as the total.</summary>
    public static Color ColorForCriterion(int score) =>
        ColorFor(score * MoatCriteria.ScoreMax / MoatCriteria.CriterionMax);

    public static string VerdictKey(MoatVerdict verdict) => $"Evaluation_Verdict_{verdict}";

    public static string StatusKey(EvaluationStatus status) => $"Evaluation_Status_{status}";

    public static string EnvelopeKey(Envelope envelope) => $"Evaluation_Envelope_{envelope}";

    public static EvaluationStatus StatusOf(EvaluationRankingRow row) =>
        row.InPortfolio ? EvaluationStatus.Portfolio
        : row.InWatchlist ? EvaluationStatus.Watchlist
        : EvaluationStatus.None;
}

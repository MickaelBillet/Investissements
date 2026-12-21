using InvestissementsDashboard.Client.Model;
using InvestissementsDashboard.Shared.Constants;
using InvestissementsDashboard.Shared.Models.Evaluations;
using MudBlazor;

namespace InvestissementsDashboard.Client.Utils;

/// <summary>Presentation rules of the moat scores and verdicts, shared by the ranking, the details and the comparison.</summary>
public static class ScoreBand
{
    /// <summary>Moat score from which the quality is strong. It only colours the score: it no longer decides the verdict.</summary>
    public const int StrongThreshold = 64;

    /// <summary>Below this score, the quality is weak: the orange band runs from here to <see cref="StrongThreshold"/>.</summary>
    public const int MediumThreshold = 50;

    public static Color ColorFor(int score) => score switch
    {
        >= StrongThreshold => Color.Success,
        >= MediumThreshold => Color.Warning,
        _                  => Color.Error,
    };

    // The v1 verdicts stay grey: a colour would put them on the same scale as the v2 ones, which they are not.
    public static Color ColorFor(MoatVerdict verdict) => verdict switch
    {
        MoatVerdict.BuyAdvised  => Color.Success,
        MoatVerdict.BuyPossible => Color.Info,
        MoatVerdict.Watch       => Color.Warning,
        MoatVerdict.Avoid       => Color.Error,
        _                       => Color.Default,
    };

    /// <summary>Colour of a criterion bar: the criterion scale (0–10) mapped on the same bands as the total.</summary>
    public static Color ColorForCriterion(int score) =>
        ColorFor(score * MoatCriteria.ScoreMax / MoatCriteria.CriterionMax);

    public static string VerdictKey(MoatVerdict verdict) => $"Evaluation_Verdict_{verdict}";

    public static string MethodKey(string methodVersion) => $"Evaluation_Method_{methodVersion}";

    /// <summary>A component of the verdict, or a dash when the evaluation has none (v1).</summary>
    public static string Display(int? value) => value?.ToString() ?? "—";

    public static string StatusKey(EvaluationStatus status) => $"Evaluation_Status_{status}";

    public static string EnvelopeKey(Envelope envelope) => $"Evaluation_Envelope_{envelope}";

    public static EvaluationStatus StatusOf(EvaluationRankingRow row) =>
        row.InPortfolio ? EvaluationStatus.Portfolio
        : row.InWatchlist ? EvaluationStatus.Watchlist
        : EvaluationStatus.None;
}

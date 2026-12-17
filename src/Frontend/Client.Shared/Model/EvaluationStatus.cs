namespace InvestissementsDashboard.Client.Model;

/// <summary>Where an evaluated stock stands for the owner. A stock held and also on the watchlist counts as held.</summary>
public enum EvaluationStatus
{
    Portfolio,
    Watchlist,
    None,
}

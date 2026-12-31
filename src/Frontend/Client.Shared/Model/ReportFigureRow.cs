namespace InvestissementsDashboard.Client.Model;

/// <summary>One line of the net capital or ROI table of the "Rapports" tab: a value and its variations, in %.</summary>
public record ReportFigureRow(
    DateOnly Date,
    decimal? Value,
    decimal? Weekly,
    decimal? Monthly,
    decimal? Ytd,
    decimal? Yearly
);

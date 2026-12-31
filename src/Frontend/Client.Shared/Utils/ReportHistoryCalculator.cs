using InvestissementsDashboard.Client.Model;
using InvestissementsDashboard.Shared.Models.Reports;

namespace InvestissementsDashboard.Client.Utils;

/// <summary>Pure presentation rules of the "Rapports" tab of the Tracking page.</summary>
public static class ReportHistoryCalculator
{
    /// <summary>
    /// Every asset class met in any report, so that a class that appeared or disappeared keeps its column and series.
    /// Ordered by weight in the most recent report (a class absent from it comes last), then by name, so that the
    /// biggest classes come first in the table and at the bottom of the stacked chart.
    /// </summary>
    public static IReadOnlyList<string> AssetClassNames(IReadOnlyList<WeeklyReportEntry> reportsNewestFirst)
    {
        var latest = reportsNewestFirst.Count > 0 ? reportsNewestFirst[0].AssetClasses : [];
        return reportsNewestFirst
            .SelectMany(r => r.AssetClasses.Select(c => c.Name))
            .Distinct()
            .OrderByDescending(name => latest.FirstOrDefault(c => c.Name == name)?.Weight ?? -1m)
            .ThenBy(name => name, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>The class in this report, or <see langword="null"/> when the report does not list it ("—" in the table).</summary>
    public static ReportAssetClass? Find(WeeklyReportEntry report, string assetClass)
        => report.AssetClasses.FirstOrDefault(c => c.Name == assetClass);

    /// <summary>The total is not stored with the report: it is the sum of its classes.</summary>
    public static decimal Total(WeeklyReportEntry report) => report.AssetClasses.Sum(c => c.CurrentTotal);

    /// <summary>A class absent from a report counts as zero in the chart, so that the stacked areas stay continuous.</summary>
    public static decimal ChartValue(WeeklyReportEntry report, string assetClass, bool weight)
        => Find(report, assetClass) is { } c ? (weight ? c.Weight : c.CurrentTotal) : 0m;

    public static IReadOnlyList<ReportFigureRow> NetCapitalRows(IReadOnlyList<WeeklyReportEntry> reports)
        => reports.Select(r => new ReportFigureRow(r.ReportDate, r.NetCapital,
            r.Variations.Weekly?.NetCapital, r.Variations.Monthly?.NetCapital,
            r.Variations.Ytd?.NetCapital, r.Variations.Yearly?.NetCapital)).ToList();

    public static IReadOnlyList<ReportFigureRow> RoiRows(IReadOnlyList<WeeklyReportEntry> reports)
        => reports.Select(r => new ReportFigureRow(r.ReportDate, r.RoiOnCapitalEngaged,
            r.Variations.Weekly?.RoiOnCapitalEngaged, r.Variations.Monthly?.RoiOnCapitalEngaged,
            r.Variations.Ytd?.RoiOnCapitalEngaged, r.Variations.Yearly?.RoiOnCapitalEngaged)).ToList();
}

namespace InvestissementsDashboard.Shared.Models.Reports;

/// <summary>
/// The figures kept from one weekly report email (ReportHistory sheet, written by Apps Script after each send).
/// Percentages are on a 0–100 scale, as in the email.
/// </summary>
/// <param name="SentAt">When the email was sent, in the Apps Script time zone.</param>
/// <param name="ReportDate">Date of the snapshot the report is about.</param>
/// <param name="RoiOnCapitalEngaged"><see langword="null"/> when the snapshot had no returns or no net capital.</param>
public record WeeklyReportEntry(
    DateTime SentAt,
    DateOnly ReportDate,
    decimal NetCapital,
    decimal? RoiOnCapitalEngaged,
    ReportVariations Variations,
    IReadOnlyList<ReportAssetClass> AssetClasses
);

/// <summary>Variations over each period; a period without a reference snapshot is <see langword="null"/> ("—" in the email).</summary>
public record ReportVariations(
    ReportVariation? Weekly,
    ReportVariation? Monthly,
    ReportVariation? Ytd,
    ReportVariation? Yearly
);

/// <param name="NetCapital">Relative variation of the net capital, in %.</param>
/// <param name="RoiOnCapitalEngaged">Relative variation of the ROI, in %; <see langword="null"/> when the reference ROI is zero.</param>
public record ReportVariation(
    decimal? NetCapital,
    decimal? RoiOnCapitalEngaged
);

/// <param name="Weight">Weight in the portfolio, in % (0–100).</param>
public record ReportAssetClass(
    string Name,
    decimal CurrentTotal,
    decimal Weight
);

using InvestissementsDashboard.Shared.Models.Reports;

namespace InvestissementsDashboard.Client.Services;

/// <summary>Reads the figures kept from each weekly report email (<c>/api/reports</c>).</summary>
public interface IReportService
{
    /// <summary>The weekly reports, most recent first; empty before the first report is logged.</summary>
    Task<IReadOnlyList<WeeklyReportEntry>> GetHistoryAsync(CancellationToken ct = default);
}

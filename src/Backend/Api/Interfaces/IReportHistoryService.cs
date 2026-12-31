using InvestissementsDashboard.Shared.Models.Reports;

namespace InvestissementsDashboard.Api.Services;

public interface IReportHistoryService
{
    /// <summary>The weekly reports kept in the ReportHistory sheet, most recent first; unreadable rows are skipped.</summary>
    Task<IReadOnlyList<WeeklyReportEntry>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Drops the cached history, so that the next read goes back to the Sheet.</summary>
    void InvalidateCache();
}

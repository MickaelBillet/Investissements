using System.Net.Http.Json;
using InvestissementsDashboard.Shared.Models.Reports;

namespace InvestissementsDashboard.Client.Services;

internal sealed class ReportService(HttpClient httpClient) : IReportService
{
    public async Task<IReadOnlyList<WeeklyReportEntry>> GetHistoryAsync(CancellationToken ct = default)
    {
        var result = await httpClient.GetFromJsonAsync<WeeklyReportEntry[]>("/api/reports", ct);
        return result ?? [];
    }
}

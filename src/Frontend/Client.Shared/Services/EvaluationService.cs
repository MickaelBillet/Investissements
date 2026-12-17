using System.Net;
using System.Net.Http.Json;
using InvestissementsDashboard.Shared.Models.Evaluations;

namespace InvestissementsDashboard.Client.Services;

internal sealed class EvaluationService(HttpClient httpClient) : IEvaluationService
{
    public async Task<IReadOnlyList<EvaluationRankingRow>> GetRankingAsync(CancellationToken ct = default)
    {
        var result = await httpClient.GetFromJsonAsync<EvaluationRankingRow[]>("/api/evaluations", ct);
        return result ?? [];
    }

    public async Task<IReadOnlyList<StockEvaluation>> GetHistoryAsync(string isin, CancellationToken ct = default)
    {
        using var response = await httpClient.GetAsync($"/api/evaluations/{Uri.EscapeDataString(isin)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return [];
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<StockEvaluation[]>(cancellationToken: ct);
        return result ?? [];
    }

    public async Task<bool> ArchiveAsync(string isin, CancellationToken ct = default)
    {
        using var response = await httpClient.DeleteAsync($"/api/evaluations/{Uri.EscapeDataString(isin)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return false;
        response.EnsureSuccessStatusCode();
        return true;
    }
}

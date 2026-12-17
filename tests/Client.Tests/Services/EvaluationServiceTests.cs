using System.Net;
using System.Text;
using System.Text.Json;
using InvestissementsDashboard.Client.Services;
using InvestissementsDashboard.Client.Tests.Helpers;
using InvestissementsDashboard.Shared.Models.Evaluations;

namespace InvestissementsDashboard.Client.Tests.Services;

public class EvaluationServiceTests
{
    private sealed class StubHandler(HttpStatusCode status, string body = "") : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }

    private static (EvaluationService Service, StubHandler Handler) Create(HttpStatusCode status, object? body = null)
    {
        var handler = new StubHandler(status, body is null ? "" : JsonSerializer.Serialize(body, JsonSerializerOptions.Web));
        return (new EvaluationService(new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") }), handler);
    }

    [Fact]
    public async Task GetRankingAsync_WhenOk_DeserializesRowsWithEnumNames()
    {
        var (service, handler) = Create(HttpStatusCode.OK, new[] { TestData.EvaluationRow(verdict: MoatVerdict.ConditionalGo) });

        var rows = await service.GetRankingAsync();

        Assert.Equal("/api/evaluations", handler.Request!.RequestUri!.AbsolutePath);
        Assert.Equal(MoatVerdict.ConditionalGo, Assert.Single(rows).Verdict);
    }

    [Fact]
    public async Task GetHistoryAsync_WhenOk_ReturnsEvaluationsWithDetails()
    {
        var (service, handler) = Create(HttpStatusCode.OK, new[] { TestData.Evaluation() });

        var history = await service.GetHistoryAsync("XX0000000001");

        Assert.Equal("/api/evaluations/XX0000000001", handler.Request!.RequestUri!.AbsolutePath);
        Assert.Equal(9, Assert.Single(history).Details!.Criteria.Count);
    }

    [Fact]
    public async Task GetHistoryAsync_WhenNotFound_ReturnsEmpty()
    {
        var (service, _) = Create(HttpStatusCode.NotFound);

        Assert.Empty(await service.GetHistoryAsync("XX0000000001"));
    }

    [Fact]
    public async Task GetHistoryAsync_WhenServerError_Throws()
    {
        var (service, _) = Create(HttpStatusCode.InternalServerError);

        await Assert.ThrowsAsync<HttpRequestException>(() => service.GetHistoryAsync("XX0000000001"));
    }

    [Fact]
    public async Task ArchiveAsync_WhenNoContent_SendsDeleteAndReturnsTrue()
    {
        var (service, handler) = Create(HttpStatusCode.NoContent);

        Assert.True(await service.ArchiveAsync("XX0000000001"));
        Assert.Equal(HttpMethod.Delete, handler.Request!.Method);
        Assert.Equal("/api/evaluations/XX0000000001", handler.Request.RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task ArchiveAsync_WhenNotFound_ReturnsFalse()
    {
        var (service, _) = Create(HttpStatusCode.NotFound);

        Assert.False(await service.ArchiveAsync("XX0000000001"));
    }
}

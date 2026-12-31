using System.Net;
using System.Text;
using System.Text.Json;
using InvestissementsDashboard.Client.Services;
using InvestissementsDashboard.Client.Tests.Helpers;

namespace InvestissementsDashboard.Client.Tests.Services;

public class ReportServiceTests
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

    private static (ReportService Service, StubHandler Handler) Create(HttpStatusCode status, object? body = null)
    {
        var handler = new StubHandler(status, body is null ? "" : JsonSerializer.Serialize(body, JsonSerializerOptions.Web));
        return (new ReportService(new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") }), handler);
    }

    [Fact]
    public async Task GetHistoryAsync_WhenOk_DeserializesReports()
    {
        var (service, handler) = Create(HttpStatusCode.OK, new[] { TestData.Report() });

        var reports = await service.GetHistoryAsync();

        Assert.Equal("/api/reports", handler.Request!.RequestUri!.AbsolutePath);
        var report = Assert.Single(reports);
        Assert.Equal(new DateOnly(2026, 12, 28), report.ReportDate);
        Assert.Equal(2, report.AssetClasses.Count);
    }

    [Fact]
    public async Task GetHistoryAsync_WhenServerFails_Throws()
    {
        var (service, _) = Create(HttpStatusCode.InternalServerError);

        await Assert.ThrowsAsync<HttpRequestException>(() => service.GetHistoryAsync());
    }
}

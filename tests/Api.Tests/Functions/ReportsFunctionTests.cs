using InvestissementsDashboard.Api.Functions;
using InvestissementsDashboard.Api.Services;
using InvestissementsDashboard.Shared.Models.Reports;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace InvestissementsDashboard.Api.Tests.Functions;

public class ReportsFunctionTests
{
    private readonly Mock<IReportHistoryService> _service = new();

    private Task<IActionResult> InvokeAsync() =>
        new ReportsFunction(_service.Object, NullLogger<ReportsFunction>.Instance).GetReports(new DefaultHttpContext().Request, CancellationToken.None);

    [Fact]
    public async Task GetReports_ServiceAnswers_ReturnsOkWithEntries()
    {
        IReadOnlyList<WeeklyReportEntry> entries =
        [
            new(new DateTime(2026, 12, 28, 8, 0, 0), new DateOnly(2026, 12, 28), 50000m, 8.5m,
                new ReportVariations(null, null, null, null), [])
        ];
        _service.Setup(s => s.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(entries);

        var ok = Assert.IsType<OkObjectResult>(await InvokeAsync());

        Assert.Same(entries, ok.Value);
    }

    [Fact]
    public async Task GetReports_SheetsUnreachable_Returns502()
    {
        _service.Setup(s => s.GetAllAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException("unreachable"));

        var result = Assert.IsType<StatusCodeResult>(await InvokeAsync());

        Assert.Equal(StatusCodes.Status502BadGateway, result.StatusCode);
    }

    [Fact]
    public async Task GetReports_UnexpectedError_Returns500()
    {
        _service.Setup(s => s.GetAllAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("boom"));

        var result = Assert.IsType<StatusCodeResult>(await InvokeAsync());

        Assert.Equal(StatusCodes.Status500InternalServerError, result.StatusCode);
    }
}

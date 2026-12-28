using InvestissementsDashboard.Api.Functions;
using InvestissementsDashboard.Api.Services;
using InvestissementsDashboard.Shared.Models.Evaluations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace InvestissementsDashboard.Api.Tests.Functions;

public class StockEvaluationsFunctionTests
{
    private const string Isin = "GB00BD3VFW73";

    private readonly Mock<IStockEvaluationService> _service = new();

    private StockEvaluationsFunction CreateFunction() => new(_service.Object, NullLogger<StockEvaluationsFunction>.Instance);

    private static HttpRequest Request() => new DefaultHttpContext().Request;

    private static StockEvaluation Evaluation() => new(
        "id", Isin, "CTEC", "Convatec", "Royaume-Uni", "Healthcare", CapSize.Large, Envelope.CTO, EvaluationType.Moat,
        new DateOnly(2026, 12, 12), 46, 90, MoatVerdict.Avoid, null, null, "Résumé", false,
        51, 40, 50, 2, 47, new DateOnly(2026, 12, 10));

    // --- GET /api/evaluations ---

    [Fact]
    public async Task GetEvaluationRanking_ServiceAnswers_ReturnsOkWithoutDetails()
    {
        IReadOnlyList<EvaluationRankingRow> ranking = [];
        _service.Setup(s => s.GetRankingAsync(null, false, It.IsAny<CancellationToken>())).ReturnsAsync(ranking);

        var ok = Assert.IsType<OkObjectResult>(await CreateFunction().GetEvaluationRanking(Request(), CancellationToken.None));

        Assert.Same(ranking, ok.Value);
    }

    [Fact]
    public async Task GetEvaluationRanking_WhenServiceThrows_ReturnsInternalServerError()
    {
        _service.Setup(s => s.GetRankingAsync(It.IsAny<EvaluationRankingFilter?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("boom"));

        var status = Assert.IsType<StatusCodeResult>(await CreateFunction().GetEvaluationRanking(Request(), CancellationToken.None));

        Assert.Equal(StatusCodes.Status500InternalServerError, status.StatusCode);
    }

    // --- GET /api/evaluations/{isin} ---

    [Fact]
    public async Task GetEvaluationHistory_KnownIsin_ReturnsOkWithHistory()
    {
        IReadOnlyList<StockEvaluation> history = [Evaluation()];
        _service.Setup(s => s.GetHistoryAsync(Isin, It.IsAny<CancellationToken>())).ReturnsAsync(history);

        var ok = Assert.IsType<OkObjectResult>(await CreateFunction().GetEvaluationHistory(Request(), Isin, CancellationToken.None));

        Assert.Same(history, ok.Value);
    }

    [Fact]
    public async Task GetEvaluationHistory_UnknownIsin_ReturnsNotFound()
    {
        _service.Setup(s => s.GetHistoryAsync(Isin, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        Assert.IsType<NotFoundResult>(await CreateFunction().GetEvaluationHistory(Request(), Isin, CancellationToken.None));
    }

    [Fact]
    public async Task GetEvaluationHistory_InvalidIsin_ReturnsBadRequestWithoutCallingService()
    {
        Assert.IsType<BadRequestObjectResult>(await CreateFunction().GetEvaluationHistory(Request(), "GB00BD3VFW74", CancellationToken.None));

        _service.Verify(s => s.GetHistoryAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetEvaluationHistory_WhenServiceThrows_ReturnsInternalServerError()
    {
        _service.Setup(s => s.GetHistoryAsync(Isin, It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("boom"));

        var status = Assert.IsType<StatusCodeResult>(await CreateFunction().GetEvaluationHistory(Request(), Isin, CancellationToken.None));

        Assert.Equal(StatusCodes.Status500InternalServerError, status.StatusCode);
    }

    // --- DELETE /api/evaluations/{isin} ---

    [Fact]
    public async Task ArchiveEvaluations_KnownIsin_ReturnsNoContent()
    {
        _service.Setup(s => s.ArchiveAsync(Isin, It.IsAny<CancellationToken>())).ReturnsAsync(2);

        Assert.IsType<NoContentResult>(await CreateFunction().ArchiveEvaluations(Request(), Isin, CancellationToken.None));
    }

    [Fact]
    public async Task ArchiveEvaluations_LowerCaseIsin_IsAccepted()
    {
        _service.Setup(s => s.ArchiveAsync("gb00bd3vfw73", It.IsAny<CancellationToken>())).ReturnsAsync(1);

        Assert.IsType<NoContentResult>(await CreateFunction().ArchiveEvaluations(Request(), "gb00bd3vfw73", CancellationToken.None));
    }

    [Fact]
    public async Task ArchiveEvaluations_UnknownIsin_ReturnsNotFound()
    {
        _service.Setup(s => s.ArchiveAsync(Isin, It.IsAny<CancellationToken>())).ReturnsAsync(0);

        Assert.IsType<NotFoundResult>(await CreateFunction().ArchiveEvaluations(Request(), Isin, CancellationToken.None));
    }

    [Fact]
    public async Task ArchiveEvaluations_InvalidIsin_ReturnsBadRequestWithoutCallingService()
    {
        Assert.IsType<BadRequestObjectResult>(await CreateFunction().ArchiveEvaluations(Request(), "PORR", CancellationToken.None));

        _service.Verify(s => s.ArchiveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ArchiveEvaluations_WhenServiceThrows_ReturnsInternalServerError()
    {
        _service.Setup(s => s.ArchiveAsync(Isin, It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("boom"));

        var status = Assert.IsType<StatusCodeResult>(await CreateFunction().ArchiveEvaluations(Request(), Isin, CancellationToken.None));

        Assert.Equal(StatusCodes.Status500InternalServerError, status.StatusCode);
    }
}

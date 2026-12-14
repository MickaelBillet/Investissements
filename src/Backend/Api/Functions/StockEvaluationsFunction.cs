using InvestissementsDashboard.Api.Services;
using InvestissementsDashboard.Api.Validation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace InvestissementsDashboard.Api.Functions;

/// <summary>
/// Ranking, history and archiving of the stock evaluations. Saving goes through the MCP tool save_stock_evaluation
/// only: the dashboard reads and archives, it never writes an evaluation. Protected by the dashboard password.
/// </summary>
public sealed class StockEvaluationsFunction
{
    private readonly IStockEvaluationService _service;
    private readonly ILogger<StockEvaluationsFunction> _logger;

    public StockEvaluationsFunction(IStockEvaluationService service, ILogger<StockEvaluationsFunction> logger)
    {
        _service = service;
        _logger  = logger;
    }

    [Function(nameof(GetEvaluationRanking))]
    public async Task<IActionResult> GetEvaluationRanking(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "evaluations")] HttpRequest req,
        CancellationToken ct)
    {
        try
        {
            return new OkObjectResult(await _service.GetRankingAsync(ct: ct));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to read the evaluation ranking.");
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function(nameof(GetEvaluationHistory))]
    public async Task<IActionResult> GetEvaluationHistory(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "evaluations/{isin}")] HttpRequest req,
        string isin,
        CancellationToken ct)
    {
        if (!IsValid(isin))
            return new BadRequestObjectResult("Invalid ISIN.");

        try
        {
            var history = await _service.GetHistoryAsync(isin, ct);
            return history.Count == 0 ? new NotFoundResult() : new OkObjectResult(history);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to read the evaluation history of {Isin}.", isin);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function(nameof(ArchiveEvaluations))]
    public async Task<IActionResult> ArchiveEvaluations(
        [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "evaluations/{isin}")] HttpRequest req,
        string isin,
        CancellationToken ct)
    {
        if (!IsValid(isin))
            return new BadRequestObjectResult("Invalid ISIN.");

        try
        {
            var found = await _service.ArchiveAsync(isin, ct);
            return found == 0 ? new NotFoundResult() : new NoContentResult();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to archive the evaluations of {Isin}.", isin);
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    private static bool IsValid(string isin)
        => StockEvaluationValidator.IsValidIsin(StockEvaluationValidator.NormalizeIsin(isin));
}

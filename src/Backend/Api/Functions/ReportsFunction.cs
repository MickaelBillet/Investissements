using InvestissementsDashboard.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace InvestissementsDashboard.Api.Functions;

/// <summary>
/// The figures kept from each weekly report email, for the "Rapports" tab of the Tracking page. Protected by the
/// dashboard password like every other route.
/// </summary>
public sealed class ReportsFunction
{
    private readonly IReportHistoryService _reportHistoryService;
    private readonly ILogger<ReportsFunction> _logger;

    public ReportsFunction(IReportHistoryService reportHistoryService, ILogger<ReportsFunction> logger)
    {
        _reportHistoryService = reportHistoryService;
        _logger               = logger;
    }

    [Function(nameof(GetReports))]
    public async Task<IActionResult> GetReports(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "reports")] HttpRequest req,
        CancellationToken ct)
    {
        try
        {
            return new OkObjectResult(await _reportHistoryService.GetAllAsync(ct));
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Google Sheets could not be reached while reading the report history.");
            return new StatusCodeResult(StatusCodes.Status502BadGateway);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to read the report history.");
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }
}

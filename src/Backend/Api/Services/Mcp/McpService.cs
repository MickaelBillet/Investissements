using System.Text.Json;
using System.Text.Json.Serialization;
using InvestissementsDashboard.Api.Mcp;
using InvestissementsDashboard.Api.Validation;
using InvestissementsDashboard.GoogleSheets;
using InvestissementsDashboard.Shared.Mcp;
using InvestissementsDashboard.Shared.Constants;
using InvestissementsDashboard.Shared.Models.Evaluations;
using Microsoft.Extensions.Logging;

namespace InvestissementsDashboard.Api.Services.Mcp;

internal sealed class McpService : IMcpService
{
    private readonly IAssetsService           _assets;
    private readonly ISnapshotService         _snapshot;
    private readonly IPortfolioMetricsService _metrics;
    private readonly IGeographyService        _geography;
    private readonly IWatchlistService        _watchlist;
    private readonly IStockEvaluationService  _evaluations;
    private readonly ILogger<McpService>      _logger;

    // The arguments come from a model: field names are matched case-insensitively, as camelCase is not guaranteed.
    // Numbers are also read from text: a conversation opened before a schema change does not know the type of the new
    // fields and sends "40" instead of 40.
    private static readonly JsonSerializerOptions ArgumentsOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling              = JsonNumberHandling.AllowReadingFromString
    };

    public McpService(
        IAssetsService assets,
        ISnapshotService snapshot,
        IPortfolioMetricsService metrics,
        IGeographyService geography,
        IWatchlistService watchlist,
        IStockEvaluationService evaluations,
        ILogger<McpService> logger)
    {
        _assets      = assets;
        _snapshot    = snapshot;
        _metrics     = metrics;
        _geography   = geography;
        _watchlist   = watchlist;
        _evaluations = evaluations;
        _logger      = logger;
    }

    public Task<JsonRpcResponse> HandleAsync(JsonRpcRequest request, CancellationToken ct)
        => request.Method switch
        {
            "initialize"         => this.HandleInitializeAsync(request),
            "tools/list"         => this.HandleToolsListAsync(request),
            "tools/call"         => this.HandleToolsCallAsync(request, ct),
            _                    => Task.FromResult(MethodNotFound(request.Id))
        };

    private Task<JsonRpcResponse> HandleInitializeAsync(JsonRpcRequest request)
    {
        var result = new McpInitializeResult(
            ProtocolVersion: "2024-11-05",
            ServerInfo: new McpServerInfo("investissements-dashboard", "1.0.0"),
            Capabilities: new McpCapabilities(Tools: new { }));
        return Task.FromResult(Ok(request.Id, result));
    }

    private Task<JsonRpcResponse> HandleToolsListAsync(JsonRpcRequest request)
        => Task.FromResult(Ok(request.Id, new McpToolsListResult(McpToolRegistry.Tools)));

    private async Task<JsonRpcResponse> HandleToolsCallAsync(JsonRpcRequest request, CancellationToken ct)
    {
        if (request.Params is not { } paramsEl)
            return Error(request.Id, JsonRpcErrors.InvalidParams, "Missing params.");

        string? toolName;
        JsonElement? arguments;
        try
        {
            toolName  = paramsEl.GetProperty("name").GetString();
            arguments = paramsEl.TryGetProperty("arguments", out var a) ? a : null;
        }
        catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException)
        {
            return Error(request.Id, JsonRpcErrors.InvalidParams, "Invalid params structure.");
        }

        try
        {
            if (toolName == "save_stock_evaluation")
                return Ok(request.Id, await SaveStockEvaluationAsync(arguments, ct));

            var text = toolName switch
            {
                "get_assets" =>
                    Serialize(await _assets.GetAllAsync(ct)),

                "get_assets_distribution" =>
                    Serialize(await _assets.GetDistributionByDimensionAsync(
                        GetRequiredString(arguments, "dimension"), ct)),

                "get_etf_stocks" =>
                    Serialize(await _assets.GetEtfStocksByInformationAsync(ct)),

                "get_portfolio_metrics" =>
                    Serialize(await _metrics.GetMetricsAsync(ct)),

                "get_portfolio_history" =>
                    Serialize(await _metrics.GetIndexedHistoryAsync(ct)),

                "get_snapshot" =>
                    Serialize(await _snapshot.GetLastAsync(ct)),

                "get_snapshot_history" =>
                    Serialize(await _snapshot.GetHistoryAsync(ct)),

                "get_geography_distribution" =>
                    Serialize(await _geography.GetDistributionAsync(
                        GetRequiredString(arguments, "assetClass"), ct)),

                "get_watchlist" =>
                    Serialize(await _watchlist.GetAllAsync(ct)),

                "get_stock_evaluations" =>
                    Serialize(await _evaluations.GetRankingAsync(
                        new EvaluationRankingFilter(
                            Verdict    : GetOptionalVerdict(arguments),
                            InPortfolio: GetOptionalBool(arguments, "inPortfolio"),
                            InWatchlist: GetOptionalBool(arguments, "inWatchlist"),
                            MethodVersion: GetOptionalMethodVersion(arguments)),
                        includeDetails: GetOptionalBool(arguments, "includeDetails") ?? false,
                        ct)),

                _ => null
            };

            if (text is null)
                return Error(request.Id, JsonRpcErrors.MethodNotFound, $"Unknown tool '{toolName}'.");

            return Ok(request.Id, new McpToolsCallResult([new McpContent("text", text)]));
        }
        catch (ArgumentException ex)
        {
            return Error(request.Id, JsonRpcErrors.InvalidParams, ex.Message);
        }
        catch (SheetNotFoundException ex)
        {
            _logger.LogError(ex, "Sheet '{Sheet}' is missing while calling tool '{Tool}'.", ex.SheetName, toolName);
            return Error(request.Id, JsonRpcErrors.InternalError,
                $"Onglet « {ex.SheetName} » introuvable dans le Google Sheet : vérifier qu'il existe et que son nom est exact, sans espace au début ni à la fin.");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Upstream failure while calling tool '{Tool}'.", toolName);
            return Error(request.Id, JsonRpcErrors.InternalError, "Upstream service unavailable.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Unexpected failure while calling tool '{Tool}'.", toolName);
            return Error(request.Id, JsonRpcErrors.InternalError, "Internal error.");
        }
    }

    // A refused input is a tool result flagged isError, not a JSON-RPC error: the model reads the message and fixes
    // its call, whereas a protocol error is usually shown to it as a bare failure.
    private async Task<McpToolsCallResult> SaveStockEvaluationAsync(JsonElement? args, CancellationToken ct)
    {
        StockEvaluationInput? input;
        try
        {
            input = args is { ValueKind: JsonValueKind.Object } el ? el.Deserialize<StockEvaluationInput>(ArgumentsOptions) : null;
        }
        catch (JsonException ex)
        {
            return ToolError($"Arguments illisibles : {ex.Message}");
        }
        if (input is null)
            return ToolError("Arguments manquants : un objet décrivant l'évaluation est attendu.");

        try
        {
            var saved = await _evaluations.SaveAsync(input, ct);
            return new McpToolsCallResult([new McpContent("text", Serialize(new
            {
                saved.EvaluationId,
                saved.Isin,
                saved.Name,
                saved.EvaluationDate,
                saved.Score,
                saved.ScoreMax,
                saved.Quality,
                saved.Price,
                saved.Trend,
                saved.TrendPhase,
                saved.VerdictScore,
                saved.Verdict,
                saved.ChartDate,
                saved.MethodVersion
            }))]);
        }
        catch (StockEvaluationValidationException ex)
        {
            _logger.LogInformation("save_stock_evaluation refused: {Count} problems.", ex.Errors.Count);
            return ToolError("Évaluation refusée, rien n'a été enregistré :\n- " + string.Join("\n- ", ex.Errors));
        }
    }

    private static McpToolsCallResult ToolError(string message)
        => new([new McpContent("text", message)], IsError: true);

    private static MoatVerdict? GetOptionalVerdict(JsonElement? args)
    {
        if (args is not { } el || !el.TryGetProperty("verdict", out var prop) || prop.ValueKind == JsonValueKind.Null)
            return null;
        var value = prop.ValueKind == JsonValueKind.String ? prop.GetString() : null;
        var name  = Enum.GetNames<MoatVerdict>().FirstOrDefault(n => string.Equals(n, value, StringComparison.OrdinalIgnoreCase));
        return name is not null
            ? Enum.Parse<MoatVerdict>(name)
            : throw new ArgumentException($"Invalid argument 'verdict': expected {string.Join(" or ", Enum.GetNames<MoatVerdict>())}.");
    }

    private static string? GetOptionalMethodVersion(JsonElement? args)
    {
        if (args is not { } el || !el.TryGetProperty("methodVersion", out var prop) || prop.ValueKind == JsonValueKind.Null)
            return null;
        var value = prop.ValueKind == JsonValueKind.String ? prop.GetString() : null;
        return VerdictMethod.Versions.FirstOrDefault(v => string.Equals(v, value, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException($"Invalid argument 'methodVersion': expected {string.Join(" or ", VerdictMethod.Versions)}.");
    }

    private static bool? GetOptionalBool(JsonElement? args, string key)
    {
        if (args is not { } el || !el.TryGetProperty(key, out var prop))
            return null;
        return prop.ValueKind switch
        {
            JsonValueKind.True  => true,
            JsonValueKind.False => false,
            JsonValueKind.Null  => null,
            _ => throw new ArgumentException($"Invalid argument '{key}': expected a boolean.")
        };
    }

    private static string GetRequiredString(JsonElement? args, string key)
    {
        if (args is not { } el)
            throw new ArgumentException($"Missing required argument '{key}'.");
        if (!el.TryGetProperty(key, out var prop) || prop.GetString() is not { } value)
            throw new ArgumentException($"Missing or null argument '{key}'.");
        return value;
    }

    private static string Serialize<T>(T data)
        => JsonSerializer.Serialize(data, McpJsonOptions.Default);

    private static JsonRpcResponse Ok(JsonElement? id, object result)
        => new() { Id = id, Result = result };

    private static JsonRpcResponse MethodNotFound(JsonElement? id)
        => Error(id, JsonRpcErrors.MethodNotFound, "Method not found.");

    private static JsonRpcResponse Error(JsonElement? id, int code, string message)
        => new() { Id = id, Error = new JsonRpcError(code, message) };
}

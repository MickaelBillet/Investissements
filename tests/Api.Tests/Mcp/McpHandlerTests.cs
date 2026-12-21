using System.Text.Json;
using InvestissementsDashboard.Api.Services;
using InvestissementsDashboard.Api.Services.Mcp;
using InvestissementsDashboard.Api.Validation;
using InvestissementsDashboard.GoogleSheets;
using InvestissementsDashboard.Shared.Constants;
using InvestissementsDashboard.Shared.Models.Evaluations;
using InvestissementsDashboard.Shared.Mcp;
using InvestissementsDashboard.Shared.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace InvestissementsDashboard.Api.Tests.Mcp;

public class McpHandlerTests
{
    private static McpService CreateHandler(
        Mock<IAssetsService>?           assets    = null,
        Mock<ISnapshotService>?         snapshot  = null,
        Mock<IPortfolioMetricsService>? metrics   = null,
        Mock<IGeographyService>?        geography = null,
        Mock<IWatchlistService>?        watchlist = null,
        Mock<IStockEvaluationService>?  evaluations = null)
        => new(
            (assets    ?? new Mock<IAssetsService>()).Object,
            (snapshot  ?? new Mock<ISnapshotService>()).Object,
            (metrics   ?? new Mock<IPortfolioMetricsService>()).Object,
            (geography ?? new Mock<IGeographyService>()).Object,
            (watchlist ?? new Mock<IWatchlistService>()).Object,
            (evaluations ?? new Mock<IStockEvaluationService>()).Object,
            NullLogger<McpService>.Instance);

    private static JsonRpcRequest Request(string method, object? @params = null) => new()
    {
        Method = method,
        Id     = JsonSerializer.SerializeToElement(1),
        Params = @params is null ? null : JsonSerializer.SerializeToElement(@params)
    };

    private static T AssertSuccessResult<T>(JsonRpcResponse response)
    {
        Assert.Null(response.Error);
        Assert.NotNull(response.Result);
        var json = JsonSerializer.Serialize(response.Result);
        return JsonSerializer.Deserialize<T>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
    }

    // --- initialize ---

    [Fact]
    public async Task HandleAsync_Initialize_ReturnsProtocolVersionAndServerInfo()
    {
        var handler  = CreateHandler();
        var response = await handler.HandleAsync(Request("initialize"), default);

        var result = AssertSuccessResult<McpInitializeResult>(response);
        Assert.Equal("2024-11-05", result.ProtocolVersion);
        Assert.Equal("investissements-dashboard", result.ServerInfo.Name);
    }

    // --- tools/list ---

    [Fact]
    public async Task HandleAsync_ToolsList_ReturnsElevenTools()
    {
        var handler  = CreateHandler();
        var response = await handler.HandleAsync(Request("tools/list"), default);

        var result = AssertSuccessResult<McpToolsListResult>(response);
        Assert.Equal(11, result.Tools.Count);
        Assert.Contains(result.Tools, t => t.Name == "get_watchlist");
        Assert.Contains(result.Tools, t => t.Name == "save_stock_evaluation");
        Assert.Contains(result.Tools, t => t.Name == "get_stock_evaluations");
    }

    [Fact]
    public async Task HandleAsync_ToolsList_OnlySaveStockEvaluationIsNotReadOnly()
    {
        var handler  = CreateHandler();
        var response = await handler.HandleAsync(Request("tools/list"), default);

        var result = AssertSuccessResult<McpToolsListResult>(response);
        foreach (var tool in result.Tools)
        {
            Assert.NotNull(tool.Annotations);
            Assert.Equal(tool.Name != "save_stock_evaluation", tool.Annotations!.ReadOnlyHint);
        }
        var save = result.Tools.Single(t => t.Name == "save_stock_evaluation");
        Assert.False(save.Annotations!.DestructiveHint);
    }

    [Fact]
    public async Task HandleAsync_ToolsList_SerializesAnnotationsInCamelCase()
    {
        var handler  = CreateHandler();
        var response = await handler.HandleAsync(Request("tools/list"), default);

        var json = JsonSerializer.Serialize(response, McpJsonOptions.Default);
        Assert.Contains("\"annotations\":{\"readOnlyHint\":true}", json);
        Assert.Contains("\"readOnlyHint\":false,\"destructiveHint\":false", json);
    }

    [Fact]
    public async Task HandleAsync_ToolsList_EachToolHasNameAndDescription()
    {
        var handler  = CreateHandler();
        var response = await handler.HandleAsync(Request("tools/list"), default);

        var result = AssertSuccessResult<McpToolsListResult>(response);
        foreach (var tool in result.Tools)
        {
            Assert.False(string.IsNullOrEmpty(tool.Name));
            Assert.False(string.IsNullOrEmpty(tool.Description));
        }
    }

    [Theory]
    [InlineData("save_stock_evaluation")]
    [InlineData("get_stock_evaluations")]
    public async Task HandleAsync_ToolsList_AnnouncesTheV2VerdictsFirst(string toolName)
    {
        var response = await CreateHandler().HandleAsync(Request("tools/list"), default);

        var tool   = AssertSuccessResult<McpToolsListResult>(response).Tools.Single(t => t.Name == toolName);
        var schema = JsonSerializer.SerializeToElement(tool.InputSchema, McpJsonOptions.Default);
        var values = schema.GetProperty("properties").GetProperty("verdict").GetProperty("enum")
            .EnumerateArray().Select(v => v.GetString());

        // Reading still accepts the v1 verdicts; saving does not.
        string[] v2 = ["BuyAdvised", "BuyPossible", "Watch", "Avoid"];
        string[] expected = toolName == "get_stock_evaluations" ? [.. v2, "Go", "ConditionalGo", "Neutral", "NoGo"] : v2;
        Assert.Equal(expected, values);
    }

    [Fact]
    public async Task HandleAsync_ToolsList_SaveEvaluationAnnouncesEveryEnvelope()
    {
        var response = await CreateHandler().HandleAsync(Request("tools/list"), default);

        var tool   = AssertSuccessResult<McpToolsListResult>(response).Tools.Single(t => t.Name == "save_stock_evaluation");
        var schema = JsonSerializer.SerializeToElement(tool.InputSchema, McpJsonOptions.Default);
        var values = schema.GetProperty("properties").GetProperty("envelope").GetProperty("enum")
            .EnumerateArray().Select(v => v.GetString());

        Assert.Equal(["PEA", "CTO", "LifeInsurance"], values);
    }

    [Fact]
    public async Task HandleAsync_ToolsList_SaveEvaluationAsksForVerbatimTexts()
    {
        var response = await CreateHandler().HandleAsync(Request("tools/list"), default);

        var tool    = AssertSuccessResult<McpToolsListResult>(response).Tools.Single(t => t.Name == "save_stock_evaluation");
        var details = JsonSerializer.SerializeToElement(tool.InputSchema, McpJsonOptions.Default)
            .GetProperty("properties").GetProperty("details").GetProperty("properties");
        var comment = details.GetProperty("criteria").GetProperty("properties")
            .GetProperty(MoatCriteria.Keys[0]).GetProperty("properties").GetProperty("comment");

        string[] descriptions =
        [
            comment.GetProperty("description").GetString()!,
            details.GetProperty("decorrelation").GetProperty("description").GetString()!,
            details.GetProperty("catalysts").GetProperty("items").GetProperty("description").GetString()!,
            details.GetProperty("counterThesis").GetProperty("items").GetProperty("description").GetString()!
        ];

        Assert.All(descriptions, d =>
        {
            Assert.Contains("verbatim", d);
            Assert.Contains("complete French sentences", d);
            Assert.DoesNotContain("Short", d);
        });
    }

    // --- tools/call happy paths ---

    [Fact]
    public async Task HandleAsync_ToolsCall_GetAssets_ReturnsSerializedContent()
    {
        var assets = new Mock<IAssetsService>();
        assets.Setup(s => s.GetAllAsync(It.IsAny<CancellationToken>()))
              .ReturnsAsync([new AssetDto(1, "MSCI World", "Stocks", "PEA", "PEA TR", "ETF_Stocks", "", "", "", 4, 5000m, 0m, 0m, 6000m, 1000m, 0m, 20m, 60m)]);

        var handler  = CreateHandler(assets: assets);
        var response = await handler.HandleAsync(Request("tools/call", new { name = "get_assets", arguments = new { } }), default);

        var result = AssertSuccessResult<McpToolsCallResult>(response);
        Assert.Single(result.Content);
        Assert.Equal("text", result.Content[0].Type);
        Assert.Contains("MSCI World", result.Content[0].Text);
    }

    [Fact]
    public async Task HandleAsync_ToolsCall_GetAssetsDistribution_PassesDimensionToService()
    {
        var assets = new Mock<IAssetsService>();
        assets.Setup(s => s.GetDistributionByDimensionAsync("assetClass", It.IsAny<CancellationToken>()))
              .ReturnsAsync([new DistributionDto("Stocks", 10000m, 80m, 0)]);

        var handler  = CreateHandler(assets: assets);
        var response = await handler.HandleAsync(
            Request("tools/call", new { name = "get_assets_distribution", arguments = new { dimension = "assetClass" } }), default);

        var result = AssertSuccessResult<McpToolsCallResult>(response);
        Assert.Single(result.Content);
        assets.Verify(s => s.GetDistributionByDimensionAsync("assetClass", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_ToolsCall_GetEtfStocks_ReturnsTextContent()
    {
        var assets = new Mock<IAssetsService>();
        assets.Setup(s => s.GetEtfStocksByInformationAsync(It.IsAny<CancellationToken>()))
              .ReturnsAsync([]);

        var handler  = CreateHandler(assets: assets);
        var response = await handler.HandleAsync(Request("tools/call", new { name = "get_etf_stocks", arguments = new { } }), default);

        var result = AssertSuccessResult<McpToolsCallResult>(response);
        Assert.Equal("text", result.Content[0].Type);
    }

    [Fact]
    public async Task HandleAsync_ToolsCall_GetPortfolioMetrics_ReturnsTextContent()
    {
        var metrics = new Mock<IPortfolioMetricsService>();
        metrics.Setup(s => s.GetMetricsAsync(It.IsAny<CancellationToken>()))
               .ReturnsAsync(new PortfolioMetricsDto(8.3m, 3.2m));

        var handler  = CreateHandler(metrics: metrics);
        var response = await handler.HandleAsync(Request("tools/call", new { name = "get_portfolio_metrics", arguments = new { } }), default);

        var result = AssertSuccessResult<McpToolsCallResult>(response);
        Assert.Contains("8.3", result.Content[0].Text);
    }

    [Fact]
    public async Task HandleAsync_ToolsCall_GetPortfolioHistory_ReturnsTextContent()
    {
        var metrics = new Mock<IPortfolioMetricsService>();
        metrics.Setup(s => s.GetIndexedHistoryAsync(It.IsAny<CancellationToken>()))
               .ReturnsAsync([]);

        var handler  = CreateHandler(metrics: metrics);
        var response = await handler.HandleAsync(Request("tools/call", new { name = "get_portfolio_history", arguments = new { } }), default);

        var result = AssertSuccessResult<McpToolsCallResult>(response);
        Assert.Equal("text", result.Content[0].Type);
    }

    [Fact]
    public async Task HandleAsync_ToolsCall_GetSnapshot_ReturnsTextContent()
    {
        var snapshot = new Mock<ISnapshotService>();
        snapshot.Setup(s => s.GetLastAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new SnapshotDto(new DateOnly(2025, 5, 1), 50000m, null, null, 40000m, 10000m, null));

        var handler  = CreateHandler(snapshot: snapshot);
        var response = await handler.HandleAsync(Request("tools/call", new { name = "get_snapshot", arguments = new { } }), default);

        var result = AssertSuccessResult<McpToolsCallResult>(response);
        Assert.Contains("50000", result.Content[0].Text);
    }

    [Fact]
    public async Task HandleAsync_ToolsCall_GetSnapshotHistory_ReturnsTextContent()
    {
        var snapshot = new Mock<ISnapshotService>();
        snapshot.Setup(s => s.GetHistoryAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);

        var handler  = CreateHandler(snapshot: snapshot);
        var response = await handler.HandleAsync(Request("tools/call", new { name = "get_snapshot_history", arguments = new { } }), default);

        var result = AssertSuccessResult<McpToolsCallResult>(response);
        Assert.Equal("text", result.Content[0].Type);
    }

    [Fact]
    public async Task HandleAsync_ToolsCall_GetGeographyDistribution_PassesAssetClassToService()
    {
        var geography = new Mock<IGeographyService>();
        geography.Setup(s => s.GetDistributionAsync("Stocks", It.IsAny<CancellationToken>()))
                 .ReturnsAsync([new DistributionDto("Europe", 5000m, 50m, 0)]);

        var handler  = CreateHandler(geography: geography);
        var response = await handler.HandleAsync(
            Request("tools/call", new { name = "get_geography_distribution", arguments = new { assetClass = "Stocks" } }), default);

        var result = AssertSuccessResult<McpToolsCallResult>(response);
        Assert.Single(result.Content);
        geography.Verify(s => s.GetDistributionAsync("Stocks", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_ToolsCall_GetWatchlist_ReturnsSerializedItems()
    {
        var watchlist = new Mock<IWatchlistService>();
        watchlist.Setup(s => s.GetAllAsync(It.IsAny<CancellationToken>()))
                 .ReturnsAsync([new WatchlistItemDto("Hermes", "FR0000052292")]);

        var handler  = CreateHandler(watchlist: watchlist);
        var response = await handler.HandleAsync(Request("tools/call", new { name = "get_watchlist", arguments = new { } }), default);

        var result = AssertSuccessResult<McpToolsCallResult>(response);
        Assert.Single(result.Content);
        Assert.Contains("Hermes", result.Content[0].Text);
        Assert.Contains("FR0000052292", result.Content[0].Text);
    }

    // --- tools/call error paths ---

    [Fact]
    public async Task HandleAsync_ToolsCall_UnknownTool_ReturnsMethodNotFoundError()
    {
        var handler  = CreateHandler();
        var response = await handler.HandleAsync(
            Request("tools/call", new { name = "unknown_tool", arguments = new { } }), default);

        Assert.NotNull(response.Error);
        Assert.Equal(JsonRpcErrors.MethodNotFound, response.Error!.Code);
    }

    [Fact]
    public async Task HandleAsync_ToolsCall_MissingParams_ReturnsInvalidParamsError()
    {
        var handler  = CreateHandler();
        var response = await handler.HandleAsync(Request("tools/call"), default);

        Assert.NotNull(response.Error);
        Assert.Equal(JsonRpcErrors.InvalidParams, response.Error!.Code);
    }

    [Fact]
    public async Task HandleAsync_ToolsCall_MissingRequiredArgument_ReturnsInvalidParamsError()
    {
        var handler  = CreateHandler();
        var response = await handler.HandleAsync(
            Request("tools/call", new { name = "get_assets_distribution", arguments = new { } }), default);

        Assert.NotNull(response.Error);
        Assert.Equal(JsonRpcErrors.InvalidParams, response.Error!.Code);
    }

    [Fact]
    public async Task HandleAsync_ToolsCall_ServiceThrowsHttpRequestException_ReturnsInternalError()
    {
        var assets = new Mock<IAssetsService>();
        assets.Setup(s => s.GetAllAsync(It.IsAny<CancellationToken>()))
              .ThrowsAsync(new HttpRequestException("Apps Script unreachable"));

        var handler  = CreateHandler(assets: assets);
        var response = await handler.HandleAsync(
            Request("tools/call", new { name = "get_assets", arguments = new { } }), default);

        Assert.NotNull(response.Error);
        Assert.Equal(JsonRpcErrors.InternalError, response.Error!.Code);
    }

    // --- stock evaluations ---

    private static StockEvaluation SavedEvaluation() => new(
        "id-1", "GB00BD3VFW73", "CTEC", "Convatec Group plc", "Royaume-Uni", "Healthcare", CapSize.Large, Envelope.CTO,
        EvaluationType.Moat, new DateOnly(2026, 12, 12), 46, 90, MoatVerdict.Watch, 215m, "GBX", "Résumé", false,
        Quality: 51, Price: 40, Trend: 50, TrendPhase: 2, VerdictScore: 47, ChartDate: new DateOnly(2026, 12, 10), MethodVersion: "v2");

    [Fact]
    public async Task HandleAsync_SaveStockEvaluation_PassesArgumentsAndReturnsSavedSummary()
    {
        var evaluations = new Mock<IStockEvaluationService>();
        StockEvaluationInput? received = null;
        evaluations.Setup(s => s.SaveAsync(It.IsAny<StockEvaluationInput>(), It.IsAny<CancellationToken>()))
                   .Callback<StockEvaluationInput, CancellationToken>((input, _) => received = input)
                   .ReturnsAsync(SavedEvaluation());

        var handler  = CreateHandler(evaluations: evaluations);
        var response = await handler.HandleAsync(Request("tools/call", new
        {
            name = "save_stock_evaluation",
            arguments = new
            {
                isin = "GB00BD3VFW73", name = "Convatec Group plc", capSize = "Large", envelope = "CTO", type = "Moat",
                score = 46, verdict = "Watch", summary = "Résumé",
                quality = 51, price = 40, trend = 50, trendPhase = 2, verdictScore = 47, chartDate = "2026-12-10", methodVersion = "v2",
                details = new { criteria = new { switchingCost = new { score = 8, comment = "c", partialData = false } }, reportMarkdown = "# R" }
            }
        }), default);

        var result = AssertSuccessResult<McpToolsCallResult>(response);
        Assert.Null(result.IsError);
        Assert.Contains("id-1", result.Content[0].Text);
        using var saved = JsonDocument.Parse(result.Content[0].Text);
        Assert.Equal("Watch", saved.RootElement.GetProperty("verdict").GetString());
        Assert.Equal(47, saved.RootElement.GetProperty("verdictScore").GetInt32());
        Assert.Equal("2026-12-10", saved.RootElement.GetProperty("chartDate").GetString());
        Assert.Equal("v2", saved.RootElement.GetProperty("methodVersion").GetString());
        Assert.NotNull(received);
        Assert.Equal("GB00BD3VFW73", received!.Isin);
        Assert.Equal(46, received.Score);
        Assert.Equal((51, 40, 50, 2, 47), (received.Quality, received.Price, received.Trend, received.TrendPhase, received.VerdictScore));
        Assert.Equal("2026-12-10", received.ChartDate);
        Assert.Equal("v2", received.MethodVersion);
        Assert.Equal(8, received.Details!.Criteria!["switchingCost"]!.Score);
        Assert.Equal("# R", received.Details.ReportMarkdown);
    }

    [Fact]
    public async Task HandleAsync_SaveStockEvaluation_WhenRefused_ReturnsToolErrorListingProblems()
    {
        var evaluations = new Mock<IStockEvaluationService>();
        evaluations.Setup(s => s.SaveAsync(It.IsAny<StockEvaluationInput>(), It.IsAny<CancellationToken>()))
                   .ThrowsAsync(new StockEvaluationValidationException(["ISIN invalide.", "Critères manquants : roe15."]));

        var handler  = CreateHandler(evaluations: evaluations);
        var response = await handler.HandleAsync(
            Request("tools/call", new { name = "save_stock_evaluation", arguments = new { isin = "XX" } }), default);

        var result = AssertSuccessResult<McpToolsCallResult>(response);
        Assert.True(result.IsError);
        Assert.Contains("ISIN invalide.", result.Content[0].Text);
        Assert.Contains("Critères manquants : roe15.", result.Content[0].Text);
    }

    [Fact]
    public async Task HandleAsync_SaveStockEvaluation_WithNumbersSentAsText_ReadsThem()
    {
        var evaluations = new Mock<IStockEvaluationService>();
        StockEvaluationInput? received = null;
        evaluations.Setup(s => s.SaveAsync(It.IsAny<StockEvaluationInput>(), It.IsAny<CancellationToken>()))
                   .Callback<StockEvaluationInput, CancellationToken>((input, _) => received = input)
                   .ReturnsAsync(SavedEvaluation());

        var response = await CreateHandler(evaluations: evaluations).HandleAsync(Request("tools/call", new
        {
            name = "save_stock_evaluation",
            arguments = new
            {
                score = "46", quality = "51", price = "40", trend = "50", trendPhase = "2", verdictScore = "47", entryPrice = "215.5",
                details = new { criteria = new { switchingCost = new { score = "8", comment = "c", partialData = false } } }
            }
        }), default);

        Assert.Null(AssertSuccessResult<McpToolsCallResult>(response).IsError);
        Assert.NotNull(received);
        Assert.Equal((46, 51, 40, 50, 2, 47),
            (received!.Score, received.Quality, received.Price, received.Trend, received.TrendPhase, received.VerdictScore));
        Assert.Equal(215.5m, received.EntryPrice);
        Assert.Equal(8, received.Details!.Criteria!["switchingCost"]!.Score);
    }

    [Fact]
    public async Task HandleAsync_SaveStockEvaluation_WhenArgumentHasWrongType_ReturnsToolErrorWithoutSaving()
    {
        var evaluations = new Mock<IStockEvaluationService>();

        var handler  = CreateHandler(evaluations: evaluations);
        var response = await handler.HandleAsync(
            Request("tools/call", new { name = "save_stock_evaluation", arguments = new { score = "beaucoup" } }), default);

        var result = AssertSuccessResult<McpToolsCallResult>(response);
        Assert.True(result.IsError);
        evaluations.Verify(s => s.SaveAsync(It.IsAny<StockEvaluationInput>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_SaveStockEvaluation_WithoutArguments_ReturnsToolError()
    {
        var handler  = CreateHandler();
        var response = await handler.HandleAsync(Request("tools/call", new { name = "save_stock_evaluation" }), default);

        var result = AssertSuccessResult<McpToolsCallResult>(response);
        Assert.True(result.IsError);
    }

    [Fact]
    public async Task HandleAsync_GetStockEvaluations_PassesFiltersAndIncludeDetails()
    {
        var evaluations = new Mock<IStockEvaluationService>();
        evaluations.Setup(s => s.GetRankingAsync(It.IsAny<EvaluationRankingFilter?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                   .ReturnsAsync([]);

        var handler  = CreateHandler(evaluations: evaluations);
        var response = await handler.HandleAsync(Request("tools/call", new
        {
            name = "get_stock_evaluations",
            arguments = new { verdict = "buyadvised", methodVersion = "V2", inPortfolio = false, includeDetails = true }
        }), default);

        AssertSuccessResult<McpToolsCallResult>(response);
        evaluations.Verify(s => s.GetRankingAsync(
            new EvaluationRankingFilter(MoatVerdict.BuyAdvised, false, null, "v2"), true, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_GetStockEvaluations_WithoutArguments_UsesNoFilterAndNoDetails()
    {
        var evaluations = new Mock<IStockEvaluationService>();
        evaluations.Setup(s => s.GetRankingAsync(It.IsAny<EvaluationRankingFilter?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                   .ReturnsAsync([]);

        var handler  = CreateHandler(evaluations: evaluations);
        await handler.HandleAsync(Request("tools/call", new { name = "get_stock_evaluations" }), default);

        evaluations.Verify(s => s.GetRankingAsync(new EvaluationRankingFilter(null, null, null, null), false, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("save_stock_evaluation")]
    [InlineData("get_stock_evaluations")]
    public async Task HandleAsync_StockEvaluationTool_WhenSheetIsMissing_ReturnsErrorNamingTheSheet(string tool)
    {
        var missing     = new SheetNotFoundException("StockEvaluations", new InvalidOperationException("Unable to parse range"));
        var evaluations = new Mock<IStockEvaluationService>();
        evaluations.Setup(s => s.SaveAsync(It.IsAny<StockEvaluationInput>(), It.IsAny<CancellationToken>())).ThrowsAsync(missing);
        evaluations.Setup(s => s.GetRankingAsync(It.IsAny<EvaluationRankingFilter?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                   .ThrowsAsync(missing);

        var handler  = CreateHandler(evaluations: evaluations);
        var response = await handler.HandleAsync(Request("tools/call", new { name = tool, arguments = new { } }), default);

        Assert.NotNull(response.Error);
        Assert.Equal(JsonRpcErrors.InternalError, response.Error!.Code);
        Assert.Contains("StockEvaluations", response.Error.Message);
        Assert.Contains("introuvable", response.Error.Message);
    }

    [Fact]
    public async Task HandleAsync_GetStockEvaluations_WithUnknownVerdict_ReturnsInvalidParamsError()
    {
        var handler  = CreateHandler();
        var response = await handler.HandleAsync(
            Request("tools/call", new { name = "get_stock_evaluations", arguments = new { verdict = "Maybe" } }), default);

        Assert.NotNull(response.Error);
        Assert.Equal(JsonRpcErrors.InvalidParams, response.Error!.Code);
    }

    [Fact]
    public async Task HandleAsync_GetStockEvaluations_WithUnknownMethodVersion_ReturnsInvalidParamsError()
    {
        var handler  = CreateHandler();
        var response = await handler.HandleAsync(
            Request("tools/call", new { name = "get_stock_evaluations", arguments = new { methodVersion = "v3" } }), default);

        Assert.NotNull(response.Error);
        Assert.Equal(JsonRpcErrors.InvalidParams, response.Error!.Code);
    }

    [Fact]
    public async Task HandleAsync_ToolsList_SaveEvaluationAnnouncesTheV2VerdictsAndRequiresItsFields()
    {
        var response = await CreateHandler().HandleAsync(Request("tools/list"), default);
        var tool     = AssertSuccessResult<McpToolsListResult>(response).Tools.Single(t => t.Name == "save_stock_evaluation");
        var schema   = JsonSerializer.SerializeToElement(tool.InputSchema);

        Assert.Equal(["BuyAdvised", "BuyPossible", "Watch", "Avoid"],
            schema.GetProperty("properties").GetProperty("verdict").GetProperty("enum").EnumerateArray().Select(v => v.GetString()));
        var required = schema.GetProperty("required").EnumerateArray().Select(v => v.GetString()).ToList();
        foreach (var field in new[] { "quality", "price", "trend", "trendPhase", "verdictScore", "chartDate", "methodVersion" })
        {
            Assert.Contains(field, required);
            Assert.True(schema.GetProperty("properties").TryGetProperty(field, out _));
        }
    }

    // --- unknown method ---

    [Fact]
    public async Task HandleAsync_UnknownMethod_ReturnsMethodNotFoundError()
    {
        var handler  = CreateHandler();
        var response = await handler.HandleAsync(Request("does/not/exist"), default);

        Assert.NotNull(response.Error);
        Assert.Equal(JsonRpcErrors.MethodNotFound, response.Error!.Code);
        Assert.Equal(JsonSerializer.SerializeToElement(1).GetInt32(), response.Id!.Value.GetInt32());
    }
}

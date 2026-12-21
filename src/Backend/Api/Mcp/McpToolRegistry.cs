using InvestissementsDashboard.Shared.Constants;
using InvestissementsDashboard.Shared.Mcp;
using InvestissementsDashboard.Shared.Models.Evaluations;

namespace InvestissementsDashboard.Api.Mcp;

internal static class McpToolRegistry
{
    // Every tool reads, except save_stock_evaluation: the hint lets a client ask before a write.
    // Declared before Tools: static fields are initialised in textual order.
    private static readonly McpToolAnnotations ReadOnly = new(ReadOnlyHint: true);

    public static readonly IReadOnlyList<McpToolDefinition> Tools = BuildTools();

    private static IReadOnlyList<McpToolDefinition> BuildTools() =>
    [
        new("get_assets",
            "Returns all assets in the investment portfolio.",
            NoParams(), ReadOnly),

        new("get_assets_distribution",
            "Returns the portfolio distribution grouped by a given dimension.",
            EnumParam("dimension", "Grouping dimension",
                ["assetClass", "assetType", "supportType", "support"]), ReadOnly),

        new("get_etf_stocks",
            "Returns ETF/stock aggregates grouped by information category.",
            NoParams(), ReadOnly),

        new("get_portfolio_metrics",
            "Returns portfolio-level metrics: ROI on purchases, ROI on capital engaged, average risk.",
            NoParams(), ReadOnly),

        new("get_portfolio_history",
            "Returns indexed performance history comparing portfolio vs benchmarks (LifeStrategy 40, MSCI World).",
            NoParams(), ReadOnly),

        new("get_snapshot",
            "Returns the most recent portfolio snapshot.",
            NoParams(), ReadOnly),

        new("get_snapshot_history",
            "Returns the full history of daily portfolio snapshots.",
            NoParams(), ReadOnly),

        new("get_geography_distribution",
            "Returns geographic distribution of assets for a given asset class.",
            EnumParam("assetClass", "Asset class to filter by", ["Stocks", "Bonds"]), ReadOnly),

        new("get_watchlist",
            "Returns the watchlist: stocks being followed (name and ISIN), not held in the portfolio.",
            NoParams(), ReadOnly),

        new("save_stock_evaluation",
            "Saves a stock evaluation: the 9-point moat grid (each criterion out of 10, total out of 90) and the verdict, "
            + "drawn from a score out of 100 made of quality, price and trend, in the StockEvaluations sheet. Every save adds a row: the history is kept. Saving a stock removed from the "
            + "ranking puts it back. If the input is refused, the result lists every problem: fix them all and call again.",
            SaveStockEvaluationSchema(),
            new McpToolAnnotations(ReadOnlyHint: false, DestructiveHint: false)),

        new("get_stock_evaluations",
            "Returns the ranking of evaluated stocks: one row per stock with its latest evaluation, its previous score, "
            + "and whether it is held in the portfolio or in the watchlist. Sorted by verdict score, then moat score, then date; v1 evaluations, which have no verdict score, come last.",
            GetStockEvaluationsSchema(), ReadOnly),
    ];

    private static object NoParams() => new
    {
        type = "object",
        properties = new { },
        required = Array.Empty<string>()
    };

    private static object EnumParam(string name, string description, string[] values) => new
    {
        type = "object",
        properties = new Dictionary<string, object>
        {
            [name] = new { type = "string", description, @enum = values }
        },
        required = new[] { name }
    };

    private static object Text(string description) => new { type = "string", description };

    // The dashboard shows these texts to the owner as they are stored. A request to "justify" or
    // "summarise" made the client compress a clear analysis into terse notes, so the schema asks
    // for a verbatim copy of what the user already read.
    internal const string VerbatimInstruction =
        "Copy verbatim the text as written in the analysis shown to the user: complete French sentences, "
        + "no abbreviations. Do not shorten, summarise or rewrite it.";

    private static object VerbatimText(string what) => Text($"{what} {VerbatimInstruction}");

    private static object VerbatimList(string what) =>
        new { type = "array", description = $"{what} One item per point.", items = Text(VerbatimInstruction) };

    private static object Percent(string description) =>
        new { type = "integer", minimum = 0, maximum = VerdictMethod.ScoreMax, description };

    private static object SaveStockEvaluationSchema()
    {
        var criterion = new
        {
            type = "object",
            properties = new Dictionary<string, object>
            {
                ["score"]       = new { type = "integer", minimum = 0, maximum = MoatCriteria.CriterionMax },
                ["comment"]     = VerbatimText("Justification of the score: the criterion's paragraph of the analysis."),
                ["partialData"] = new { type = "boolean", description = "True when the score rests on incomplete data." }
            },
            required = new[] { "score", "comment", "partialData" }
        };

        return new
        {
            type = "object",
            properties = new Dictionary<string, object>
            {
                ["isin"]           = Text("ISIN code (12 characters, valid check digit)."),
                ["ticker"]         = Text("Stock ticker, e.g. CTEC."),
                ["name"]           = Text("Company name."),
                ["country"]        = Text("Country of the company, in French (e.g. Royaume-Uni)."),
                ["sector"]         = Text("Economic sector (e.g. Healthcare)."),
                ["capSize"]        = new { type = "string", @enum = new[] { "Small", "Mid", "Large" } },
                ["envelope"]       = new { type = "string", @enum = Enum.GetNames<Envelope>(), description = "Tax envelope: PEA, CTO, or LifeInsurance (French assurance vie)." },
                ["type"]           = new { type = "string", @enum = new[] { "Moat" } },
                ["evaluationDate"] = Text("Date of the analysis, yyyy-MM-dd. Omit for today; set it to export an older analysis."),
                ["score"]          = new { type = "integer", minimum = 0, maximum = MoatCriteria.ScoreMax, description = "Total moat score." },
                ["scoreMax"]       = new { type = "integer", @enum = new[] { MoatCriteria.ScoreMax } },
                ["verdict"]        = new
                {
                    type = "string",
                    @enum = VerdictMethod.Verdicts.Select(v => v.ToString()).ToArray(),
                    description = $"Follows from verdictScore: BuyAdvised from {VerdictMethod.BuyAdvisedThreshold}, "
                        + $"BuyPossible from {VerdictMethod.BuyPossibleThreshold}, Watch from {VerdictMethod.WatchThreshold}, Avoid below. "
                        + $"Always Avoid when trendPhase is {VerdictMethod.VetoTrendPhase}. Any other verdict is refused."
                },
                ["quality"]        = Percent($"Q: the moat score out of {MoatCriteria.ScoreMax} brought to 100 and rounded (72/90 gives 80)."),
                ["price"]          = new { type = "integer", @enum = VerdictMethod.PriceValues, description = "P: score of the gap between the market price and the entry price. Not an amount." },
                ["trend"]          = Percent("T: Weinstein trend score."),
                ["trendPhase"]     = new { type = "integer", minimum = VerdictMethod.FirstTrendPhase, maximum = VerdictMethod.LastTrendPhase, description = "Weinstein phase read on the chart." },
                ["verdictScore"]   = Percent("round(0.35 x quality + 0.35 x price + 0.30 x trend), halves rounded up. The server recomputes it and checks the verdict against its own value."),
                ["chartDate"]      = Text("Date of the chart screenshot the trend was read on, yyyy-MM-dd."),
                ["methodVersion"]  = new { type = "string", @enum = new[] { VerdictMethod.V2 } },
                ["entryPrice"]     = new { type = "number", description = "Target entry price." },
                ["currency"]       = Text("Currency of the prices (e.g. EUR, USD, GBX)."),
                ["summary"]        = Text("Summary in 2-3 lines."),
                ["details"] = new
                {
                    type = "object",
                    properties = new Dictionary<string, object>
                    {
                        ["criteria"] = new
                        {
                            type = "object",
                            description = "The 9 criteria of the moat grid, all required.",
                            properties = MoatCriteria.Keys.ToDictionary(k => k, _ => (object)criterion),
                            required = MoatCriteria.Keys
                        },
                        ["decorrelation"] = VerbatimText("How the stock decorrelates from the portfolio."),
                        ["valuation"] = new
                        {
                            type = "object",
                            properties = new Dictionary<string, object>
                            {
                                ["price"]      = new { type = "number" },
                                ["per"]        = new { type = "number" },
                                ["evEbitda"]   = new { type = "number" },
                                ["entryPrice"] = new { type = "number" }
                            }
                        },
                        ["catalysts"]      = VerbatimList("Catalysts of the analysis."),
                        ["counterThesis"]  = VerbatimList("Arguments of the counter-thesis."),
                        ["reportMarkdown"] = Text("Full report in markdown, at most 50 000 characters.")
                    },
                    required = new[] { "criteria" }
                }
            },
            required = new[] { "isin", "name", "capSize", "envelope", "type", "score", "verdict", "summary", "details",
                "quality", "price", "trend", "trendPhase", "verdictScore", "chartDate", "methodVersion" }
        };
    }

    private static object GetStockEvaluationsSchema() => new
    {
        type = "object",
        properties = new Dictionary<string, object>
        {
            ["verdict"]        = new { type = "string", @enum = Enum.GetNames<MoatVerdict>(), description = "Only stocks with this verdict. Go, ConditionalGo, Neutral and NoGo only exist on v1 evaluations." },
            ["methodVersion"]  = new { type = "string", @enum = VerdictMethod.Versions, description = "Only stocks whose latest evaluation uses this method: v2 (verdict score out of 100) or v1 (former verdict, no verdict score)." },
            ["inPortfolio"]    = new { type = "boolean", description = "Only stocks held (true) or not held (false)." },
            ["inWatchlist"]    = new { type = "boolean", description = "Only stocks in the watchlist (true) or not (false)." },
            ["includeDetails"] = new { type = "boolean", description = "Adds the criteria, valuation, catalysts and counter-thesis of the latest evaluation (never the full report). Default false." }
        },
        required = Array.Empty<string>()
    };
}

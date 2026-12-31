using System.Globalization;
using System.Text.Json;
using InvestissementsDashboard.Shared.Models;
using InvestissementsDashboard.Shared.Constants;
using InvestissementsDashboard.Shared.Models.Evaluations;
using InvestissementsDashboard.Shared.Models.Reports;

namespace InvestissementsDashboard.Api.Mappers;

// Pure row-to-DTO mapping and aggregation, ported from Scripts/Router.gs, AssetService.gs,
// AssetTypeService.gs and SnapshotService.gs — same column layout as Scripts/Config.gs.
internal static class SheetMappers
{
    // --- Asset sheet column indexes (0-based), mirrors Scripts/Config.gs ---
    private const int ColId             = 0;
    private const int ColName           = 1;
    private const int ColAssetClass     = 2;
    private const int ColSupportType    = 3;
    private const int ColSupport        = 4;
    private const int ColAssetType      = 5;
    private const int ColSector         = 6;
    private const int ColInformation    = 7;
    private const int ColGeography      = 8;
    private const int ColRisk           = 9;
    private const int ColTotalPurchases = 10;
    private const int ColTotalSales     = 11;
    private const int ColDividends      = 12;
    private const int ColCurrentTotal   = 13;
    private const int ColIsin           = 14;
    private const int ColCouponRate     = 15;

    // --- Snapshot sheet column indexes ---
    private const int ColSnapDate           = 0;
    private const int ColSnapNetCapital     = 1;
    private const int ColSnapLifeStrategy   = 2;
    private const int ColSnapMsciWorld      = 3;
    private const int ColSnapTotalPurchases = 4;
    private const int ColSnapTotalReturns   = 5;
    private const int ColSnapTotalSales     = 6;

    // --- Watchlist sheet column indexes ---
    private const int ColWlName = 0;
    private const int ColWlIsin = 1;

    // --- StockEvaluations sheet column indexes ---
    private const int ColEvId             = 0;
    private const int ColEvIsin           = 1;
    private const int ColEvTicker         = 2;
    private const int ColEvName           = 3;
    private const int ColEvCountry        = 4;
    private const int ColEvSector         = 5;
    private const int ColEvCapSize        = 6;
    private const int ColEvEnvelope       = 7;
    private const int ColEvType           = 8;
    private const int ColEvDate           = 9;
    private const int ColEvScore          = 10;
    private const int ColEvScoreMax       = 11;
    private const int ColEvEntryPrice     = 12;
    private const int ColEvCurrency       = 13;
    private const int ColEvSummary        = 14;
    private const int ColEvDetailsJson    = 15;
    private const int ColEvIsArchived     = 16;
    // The report has its own column: inside DetailsJson it would share the 50 000-character limit of one cell.
    private const int ColEvReportMarkdown = 17;
    // No column for the verdict score: it is computed from these three on each read.
    private const int ColEvQuality        = 18;
    private const int ColEvPrice          = 19;
    private const int ColEvTrend          = 20;
    private const int ColEvTrendPhase     = 21;
    private const int ColEvVerdict        = 22;
    private const int ColEvChartDate      = 23;
    // Column Y (MethodVersion) belongs to a former method: it is no longer read or written.
    private const int StockEvaluationColumnCount = 24;

    private static readonly JsonSerializerOptions DetailsJsonOptions = new()
    {
        PropertyNamingPolicy        = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    // --- ReportHistory sheet column indexes, mirrors COL_RH_* in Scripts/Config.gs ---
    private const int ColRhSentAt     = 0;
    private const int ColRhReportDate = 1;
    private const int ColRhPayload    = 2;

    // --- AssetType sheet column indexes ---
    private const int ColAtId                = 0;
    private const int ColAtName              = 1;
    private const int ColAtLabelFr           = 3;
    private const int ColAtGeoSectorEligible = 4;

    // --- Row filtering (skip header, skip "Not Defined" rows) ---

    public static IReadOnlyList<IReadOnlyList<object>> GetAssetRows(IReadOnlyList<IReadOnlyList<object>> rawRows)
        => rawRows.Skip(1).Where(row => AsString(Cell(row, ColName)) != "Not Defined").ToList();

    public static IReadOnlyList<IReadOnlyList<object>> GetAssetTypeRows(IReadOnlyList<IReadOnlyList<object>> rawRows)
        => rawRows.Skip(1).Where(row => !string.IsNullOrEmpty(AsString(Cell(row, ColAtName)))).ToList();

    public static IReadOnlyList<IReadOnlyList<object>> GetSnapshotRows(IReadOnlyList<IReadOnlyList<object>> rawRows)
        => rawRows.Skip(1).Where(row => !string.IsNullOrEmpty(AsString(Cell(row, ColSnapDate)))).ToList();

    // Rows left blank (e.g. a test row cleared by hand) are not reports: only rows with a payload are read.
    public static IReadOnlyList<IReadOnlyList<object>> GetReportHistoryRows(IReadOnlyList<IReadOnlyList<object>> rawRows)
        => rawRows.Skip(1).Where(row => !string.IsNullOrWhiteSpace(AsString(Cell(row, ColRhPayload)))).ToList();

    public static IReadOnlyList<IReadOnlyList<object>> GetWatchlistRows(IReadOnlyList<IReadOnlyList<object>> rawRows)
        => rawRows.Skip(1).Where(row => !string.IsNullOrWhiteSpace(AsString(Cell(row, ColWlName)))).ToList();

    // --- Asset ---

    public static decimal GetPortfolioTotal(IReadOnlyList<IReadOnlyList<object>> rows)
        => rows.Sum(row => IsNd(Cell(row, ColCurrentTotal)) ? 0m : AsDecimalOrZero(Cell(row, ColCurrentTotal)));

    public static AssetDto BuildAssetRow(IReadOnlyList<object> row, decimal portfolioTotal)
    {
        var totalPurchases = Cell(row, ColTotalPurchases);
        var totalSales      = Cell(row, ColTotalSales);
        var dividends        = Cell(row, ColDividends);
        var currentTotalCell = Cell(row, ColCurrentTotal);

        var hasFinancialData = IsTruthy(totalPurchases) && !IsNd(totalPurchases) && !IsNd(totalSales);

        var ct         = AsDecimalOrNull(currentTotalCell);
        var hasCurrent = ct is not null;

        var tp = hasFinancialData ? AsDecimalOrZero(totalPurchases) : 0m;
        var ts = hasFinancialData ? AsDecimalOrZero(totalSales) : 0m;
        var div = hasFinancialData ? AsDecimalOrZero(dividends) : 0m;
        var netInvested = tp - ts;

        return new AssetDto(
            Id            : (int)AsDecimalOrZero(Cell(row, ColId)),
            Name          : AsString(Cell(row, ColName)) ?? "",
            AssetClass    : AsString(Cell(row, ColAssetClass)) ?? "",
            SupportType   : AsString(Cell(row, ColSupportType)) ?? "",
            Support       : AsString(Cell(row, ColSupport)) ?? "",
            AssetType     : AsString(Cell(row, ColAssetType)) ?? "",
            Sector        : AsString(Cell(row, ColSector)) ?? "",
            Information   : AsString(Cell(row, ColInformation)) ?? "",
            Geography     : AsString(Cell(row, ColGeography)) ?? "",
            Risk          : (int)AsDecimalOrZero(Cell(row, ColRisk)),
            TotalPurchases: hasFinancialData ? tp : null,
            TotalSales    : hasFinancialData ? ts : null,
            Dividends     : hasFinancialData ? div : null,
            CurrentTotal  : ct,
            UnrealizedGain: hasFinancialData && hasCurrent && netInvested != 0 ? ct!.Value - netInvested : null,
            Yield         : hasFinancialData && netInvested != 0 ? Math.Round(div / netInvested * 10000m, 0) / 100m : null,
            Roi           : hasFinancialData && tp != 0 ? Math.Round((ct.GetValueOrDefault() + ts + div - tp) / tp * 10000m, 0) / 100m : null,
            WeightInPortfolio: portfolioTotal != 0 ? Math.Round(AsDecimalOrZero(currentTotalCell) / portfolioTotal * 10000m, 0) / 100m : 0m,
            Isin             : AsString(Cell(row, ColIsin))?.Trim() ?? "",
            // A percent-formatted cell comes back as a fraction with UNFORMATTED_VALUE ("8,50%" → 0.085).
            CouponRate       : AsDecimalOrNull(Cell(row, ColCouponRate))
        );
    }

    // --- Snapshot ---

    public static SnapshotDto BuildSnapshotRow(IReadOnlyList<object> row) => new(
        Date          : AsDate(Cell(row, ColSnapDate)),
        NetCapital    : AsDecimalOrZero(Cell(row, ColSnapNetCapital)),
        LifeStrategy  : AsDecimalOrNull(Cell(row, ColSnapLifeStrategy)),
        MsciWorld     : AsDecimalOrNull(Cell(row, ColSnapMsciWorld)),
        TotalPurchases: AsDecimalOrZero(Cell(row, ColSnapTotalPurchases)),
        TotalReturns  : AsDecimalOrZero(Cell(row, ColSnapTotalReturns)),
        TotalSales    : AsDecimalOrNull(Cell(row, ColSnapTotalSales))
    );

    // --- Watchlist ---

    public static WatchlistItemDto BuildWatchlistItem(IReadOnlyList<object> row) => new(
        Name: AsString(Cell(row, ColWlName))?.Trim() ?? "",
        Isin: AsString(Cell(row, ColWlIsin))?.Trim() ?? ""
    );

    // --- ReportHistory ---

    // Shape of the PayloadJson column written by buildReportHistoryPayload() (Scripts/ReportHistoryService.gs).
    private sealed record ReportPayload(
        decimal? NetCapital,
        decimal? RoiOnCapitalEngaged,
        ReportVariations? Variations,
        IReadOnlyList<ReportAssetClass>? AssetClasses);

    /// <summary>
    /// Maps one report row. Returns <see langword="null"/> for a row the caller must log and skip: unreadable
    /// send time or report date, invalid JSON, or no net capital (always written by the script).
    /// </summary>
    public static WeeklyReportEntry? BuildWeeklyReportEntry(IReadOnlyList<object> row)
    {
        var sentAt     = AsDateTimeOrNull(Cell(row, ColRhSentAt));
        var reportDate = AsDateOrNull(Cell(row, ColRhReportDate));
        if (sentAt is null || reportDate is null) return null;

        ReportPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<ReportPayload>(AsString(Cell(row, ColRhPayload))!, DetailsJsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
        if (payload?.NetCapital is not { } netCapital) return null;

        return new WeeklyReportEntry(
            SentAt             : sentAt.Value,
            ReportDate         : reportDate.Value,
            NetCapital         : netCapital,
            RoiOnCapitalEngaged: payload.RoiOnCapitalEngaged,
            Variations         : payload.Variations ?? new ReportVariations(null, null, null, null),
            AssetClasses       : (payload.AssetClasses ?? [])
                .Where(c => !string.IsNullOrWhiteSpace(c?.Name))
                .ToList());
    }

    // --- StockEvaluations ---

    public static int StockEvaluationIsArchivedColumn => ColEvIsArchived;

    public static string GetStockEvaluationIsin(IReadOnlyList<object> row)
        => AsString(Cell(row, ColEvIsin))?.Trim().ToUpperInvariant() ?? "";

    public static bool IsStockEvaluationArchived(IReadOnlyList<object> row) => AsBool(Cell(row, ColEvIsArchived));

    /// <summary>
    /// Maps the scalar columns of an evaluation row; details and report are left out (see
    /// <see cref="GetStockEvaluationDetailsJson"/>). Returns <see langword="null"/> for a row edited by hand into an
    /// unreadable state (unknown enum value, bad date or score), which the caller logs and skips.
    /// </summary>
    public static StockEvaluation? BuildStockEvaluation(IReadOnlyList<object> row)
    {
        var date       = AsDateOrNull(Cell(row, ColEvDate));
        var score      = AsDecimalOrNull(Cell(row, ColEvScore));
        var scoreMax   = AsDecimalOrNull(Cell(row, ColEvScoreMax));
        var quality    = AsIntOrNull(Cell(row, ColEvQuality));
        var price      = AsIntOrNull(Cell(row, ColEvPrice));
        var trend      = AsIntOrNull(Cell(row, ColEvTrend));
        var trendPhase = AsIntOrNull(Cell(row, ColEvTrendPhase));
        var chartDate  = AsDateOrNull(Cell(row, ColEvChartDate));
        // A row of the former method has neither the components nor a verdict of today's list: it is unreadable.
        if (date is null || score is null || scoreMax is null
            || quality is null || price is null || trend is null || trendPhase is null || chartDate is null
            || !TryParseEnum(Cell(row, ColEvCapSize), out CapSize capSize)
            || !TryParseEnum(Cell(row, ColEvEnvelope), out Envelope envelope)
            || !TryParseEnum(Cell(row, ColEvType), out EvaluationType type)
            || !TryParseEnum(Cell(row, ColEvVerdict), out MoatVerdict verdict))
            return null;

        var currency = AsString(Cell(row, ColEvCurrency))?.Trim();
        return new StockEvaluation(
            EvaluationId  : AsString(Cell(row, ColEvId))?.Trim() ?? "",
            Isin          : GetStockEvaluationIsin(row),
            Ticker        : AsString(Cell(row, ColEvTicker))?.Trim() ?? "",
            Name          : AsString(Cell(row, ColEvName))?.Trim() ?? "",
            Country       : AsString(Cell(row, ColEvCountry))?.Trim() ?? "",
            Sector        : AsString(Cell(row, ColEvSector))?.Trim() ?? "",
            CapSize       : capSize,
            Envelope      : envelope,
            Type          : type,
            EvaluationDate: date.Value,
            Score         : (int)score.Value,
            ScoreMax      : (int)scoreMax.Value,
            Verdict       : verdict,
            EntryPrice    : AsDecimalOrNull(Cell(row, ColEvEntryPrice)),
            Currency      : string.IsNullOrEmpty(currency) ? null : currency,
            Summary       : AsString(Cell(row, ColEvSummary)) ?? "",
            IsArchived    : IsStockEvaluationArchived(row),
            Quality       : quality.Value,
            Price         : price.Value,
            Trend         : trend.Value,
            TrendPhase    : trendPhase.Value,
            VerdictScore  : VerdictMethod.ComputeScore(quality.Value, price.Value, trend.Value),
            ChartDate     : chartDate.Value);
    }

    private static int? AsIntOrNull(object? v) => AsDecimalOrNull(v) is { } value ? (int)value : null;

    public static string? GetStockEvaluationDetailsJson(IReadOnlyList<object> row)
        => AsString(Cell(row, ColEvDetailsJson)) is { Length: > 0 } json ? json : null;

    public static string? GetStockEvaluationReport(IReadOnlyList<object> row)
        => AsString(Cell(row, ColEvReportMarkdown)) is { Length: > 0 } report ? report : null;

    /// <summary>Throws <see cref="JsonException"/> when the cell does not hold the expected JSON.</summary>
    public static MoatDetails? DeserializeMoatDetails(string json)
        => JsonSerializer.Deserialize<MoatDetails>(json, DetailsJsonOptions);

    public static string SerializeMoatDetails(MoatDetails details)
        => JsonSerializer.Serialize(details, DetailsJsonOptions);

    /// <summary>The 24 cells (A–X) of a new row. Dates are written as <c>yyyy-MM-dd</c> text, empty values as "".</summary>
    public static IReadOnlyList<object> ToStockEvaluationRow(StockEvaluation evaluation)
    {
        var row = new object[StockEvaluationColumnCount];
        row[ColEvId]             = evaluation.EvaluationId;
        row[ColEvIsin]           = evaluation.Isin;
        row[ColEvTicker]         = evaluation.Ticker;
        row[ColEvName]           = evaluation.Name;
        row[ColEvCountry]        = evaluation.Country;
        row[ColEvSector]         = evaluation.Sector;
        row[ColEvCapSize]        = evaluation.CapSize.ToString();
        row[ColEvEnvelope]       = evaluation.Envelope.ToString();
        row[ColEvType]           = evaluation.Type.ToString();
        row[ColEvDate]           = evaluation.EvaluationDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        row[ColEvScore]          = evaluation.Score;
        row[ColEvScoreMax]       = evaluation.ScoreMax;
        row[ColEvVerdict]        = evaluation.Verdict.ToString();
        row[ColEvEntryPrice]     = (object?)evaluation.EntryPrice ?? "";
        row[ColEvCurrency]       = evaluation.Currency ?? "";
        row[ColEvSummary]        = evaluation.Summary;
        row[ColEvDetailsJson]    = evaluation.Details is null ? "" : SerializeMoatDetails(evaluation.Details);
        row[ColEvIsArchived]     = evaluation.IsArchived;
        row[ColEvReportMarkdown] = evaluation.ReportMarkdown ?? "";
        row[ColEvQuality]        = evaluation.Quality;
        row[ColEvPrice]          = evaluation.Price;
        row[ColEvTrend]          = evaluation.Trend;
        row[ColEvTrendPhase]     = evaluation.TrendPhase;
        row[ColEvChartDate]      = evaluation.ChartDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return row;
    }

    // --- AssetType reference ---

    public static AssetTypeReferenceDto BuildAssetTypeReference(IReadOnlyList<object> row)
    {
        var labelFr = AsString(Cell(row, ColAtLabelFr));
        var geo     = Cell(row, ColAtGeoSectorEligible);

        return new AssetTypeReferenceDto(
            Id               : AsDecimalOrNull(Cell(row, ColAtId)) is { } id ? (int)id : null,
            Name             : AsString(Cell(row, ColAtName)) ?? "",
            LabelFr          : string.IsNullOrEmpty(labelFr) ? null : labelFr,
            GeoSectorEligible: geo is bool b
                ? b
                : string.Equals(AsString(geo)?.Trim(), "TRUE", StringComparison.OrdinalIgnoreCase)
                  || string.Equals(AsString(geo)?.Trim(), "OUI", StringComparison.OrdinalIgnoreCase)
        );
    }

    // --- Grouping / aggregation (Router.gs: groupBy, sumColumn, aggregateGroup) ---

    public static IReadOnlyList<DistributionDto> GetDistributionByColumn(
        IReadOnlyList<IReadOnlyList<object>> rows, int colIndex, decimal portfolioTotal)
        => GroupBy(rows, colIndex).Select(g =>
        {
            var currentTotal = SumColumn(g.Value, ColCurrentTotal);
            return new DistributionDto(
                Name             : g.Key,
                CurrentTotal     : currentTotal,
                WeightInPortfolio: portfolioTotal != 0 ? Math.Round(currentTotal / portfolioTotal * 10000m, 0) / 100m : 0m,
                Id               : null);
        }).ToList();

    public static AggregateDto AggregateGroup(
        string name, IReadOnlyList<IReadOnlyList<object>> rows, decimal groupTotal, decimal portfolioTotal)
    {
        decimal totalPurchases = 0, totalSales = 0, dividends = 0, currentTotal = 0;
        var hasNd = false;

        foreach (var row in rows)
        {
            var tp = Cell(row, ColTotalPurchases);
            var ts = Cell(row, ColTotalSales);
            var div = Cell(row, ColDividends);
            var ct = Cell(row, ColCurrentTotal);

            if (IsNd(tp)) hasNd = true;

            totalPurchases += IsTruthy(tp) && !IsNd(tp) ? AsDecimalOrZero(tp) : 0m;
            totalSales     += IsTruthy(ts) && !IsNd(ts) ? AsDecimalOrZero(ts) : 0m;
            dividends      += IsTruthy(div) && !IsNd(div) ? AsDecimalOrZero(div) : 0m;
            currentTotal   += IsTruthy(ct) && !IsNd(ct) ? AsDecimalOrZero(ct) : 0m;
        }

        var netInvested = totalPurchases - totalSales;

        return new AggregateDto(
            Name             : name,
            TotalPurchases   : totalPurchases,
            TotalSales       : totalSales,
            Dividends        : dividends,
            CurrentTotal     : currentTotal,
            HasIncompleteData: hasNd,
            UnrealizedGain   : !hasNd && netInvested != 0 ? currentTotal - netInvested : null,
            Yield            : !hasNd && netInvested != 0 ? Math.Round(dividends / netInvested * 10000m, 0) / 100m : null,
            Roi              : !hasNd && totalPurchases != 0 ? Math.Round((currentTotal + totalSales + dividends - totalPurchases) / totalPurchases * 10000m, 0) / 100m : null,
            WeightInGroup    : groupTotal != 0 ? Math.Round(currentTotal / groupTotal * 10000m, 0) / 100m : 0m,
            WeightInPortfolio: portfolioTotal != 0 ? Math.Round(currentTotal / portfolioTotal * 10000m, 0) / 100m : 0m
        );
    }

    public static IReadOnlyDictionary<string, List<IReadOnlyList<object>>> GroupBy(
        IReadOnlyList<IReadOnlyList<object>> rows, int colIndex)
    {
        var acc = new Dictionary<string, List<IReadOnlyList<object>>>();
        foreach (var row in rows)
        {
            var key = AsString(Cell(row, colIndex)) ?? "";
            if (!acc.TryGetValue(key, out var list))
                acc[key] = list = [];
            list.Add(row);
        }
        return acc;
    }

    public static decimal SumColumn(IReadOnlyList<IReadOnlyList<object>> rows, int colIndex)
        => rows.Sum(row => AsDecimalOrZero(Cell(row, colIndex)));

    // --- Column indexes used by AssetsService for the distribution-by-dimension endpoint ---
    public static int AssetClassColumn  => ColAssetClass;
    public static int SupportTypeColumn => ColSupportType;
    public static int SupportColumn     => ColSupport;
    public static int AssetTypeColumn   => ColAssetType;
    public static int InformationColumn => ColInformation;
    public static int CurrentTotalColumn => ColCurrentTotal;

    // --- Cell helpers ---

    private static object? Cell(IReadOnlyList<object> row, int index) => index < row.Count ? row[index] : null;

    private static bool IsNd(object? v) => v is string s && s == "ND";

    private static bool IsTruthy(object? v) => v switch
    {
        null   => false,
        string s => s.Length > 0,
        double d => d != 0,
        bool b   => b,
        _        => true
    };

    private static string? AsString(object? v) => v?.ToString();

    // Google Sheets stores date-looking text as a real date internally, so with
    // UNFORMATTED_VALUE it comes back as a serial number (days since 1899-12-30),
    // not the "yyyy-MM-dd" string the ETL originally wrote.
    private static readonly DateTime SheetsEpoch = new(1899, 12, 30);

    private static DateOnly AsDate(object? v) => v switch
    {
        double d => DateOnly.FromDateTime(SheetsEpoch.AddDays(d)),
        long l   => DateOnly.FromDateTime(SheetsEpoch.AddDays(l)),
        int i    => DateOnly.FromDateTime(SheetsEpoch.AddDays(i)),
        _        => DateOnly.Parse(AsString(v)!)
    };

    // Same as AsDate, but a cell edited by hand into an unreadable date gives null instead of throwing.
    private static DateOnly? AsDateOrNull(object? v) => v switch
    {
        null or "" => null,
        // Date-only text stays a string, but text carrying a time is parsed by Google's client library (see AsDateTimeOrNull).
        DateTime dt        => DateOnly.FromDateTime(dt),
        DateTimeOffset dto => DateOnly.FromDateTime(dto.DateTime),
        double or long or int => AsDate(v),
        _ => DateOnly.TryParseExact(AsString(v)!.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null
    };

    // The script writes the send time as plain text, but Google's client library (Newtonsoft, default date parsing)
    // turns ISO text such as "2026-12-31T09:34:50" into a DateTime before it reaches us. A cell reformatted by hand
    // comes back as a serial number.
    private static DateTime? AsDateTimeOrNull(object? v) => v switch
    {
        null or "" => null,
        DateTime dt        => dt,
        DateTimeOffset dto => dto.DateTime,
        double d => SheetsEpoch.AddDays(d),
        long l   => SheetsEpoch.AddDays(l),
        int i    => SheetsEpoch.AddDays(i),
        _ => DateTime.TryParseExact(AsString(v)!.Trim(), "yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null
    };

    private static bool AsBool(object? v) => v switch
    {
        bool b   => b,
        string s => string.Equals(s.Trim(), "TRUE", StringComparison.OrdinalIgnoreCase),
        _        => false
    };

    private static bool TryParseEnum<TEnum>(object? v, out TEnum value) where TEnum : struct, Enum
    {
        var name = Enum.GetNames<TEnum>().FirstOrDefault(n => string.Equals(n, AsString(v)?.Trim(), StringComparison.OrdinalIgnoreCase));
        value = name is null ? default : Enum.Parse<TEnum>(name);
        return name is not null;
    }

    private static decimal AsDecimalOrZero(object? v) => AsDecimalOrNull(v) ?? 0m;

    private static decimal? AsDecimalOrNull(object? v) => v switch
    {
        null           => null,
        double d       => (decimal)d,
        long l         => l,
        int i          => i,
        string s when decimal.TryParse(s, out var d) => d,
        _              => null
    };
}

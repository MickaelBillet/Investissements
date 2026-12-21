using System.Net;
using Google;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;
using Microsoft.Extensions.Configuration;

namespace InvestissementsDashboard.GoogleSheets;

public sealed class GoogleSheetsClient : IGoogleSheetsClient, IDisposable
{
    private const string SheetIdKey             = "GOOGLE_SHEET_ID";
    private const string ServiceAccountEmailKey  = "GOOGLE_SERVICE_ACCOUNT_EMAIL";
    private const string ServiceAccountKeyKey    = "GOOGLE_SERVICE_ACCOUNT_KEY";

    // Google cannot grant write access to a single tab: the service account is an editor of the whole spreadsheet.
    // This list is therefore the only barrier between a bug (or a leaked key used through this code) and the sheets
    // the ETL owns (Asset, Snapshot...). Callers pass a constant sheet name, never one coming from a request.
    private static readonly HashSet<string> WritableSheets = new(StringComparer.Ordinal) { "StockEvaluations" };

    private readonly SheetsService _sheetsService;
    private readonly string _sheetId;

    public GoogleSheetsClient(IConfiguration configuration)
    {
        _sheetId = configuration[SheetIdKey]
            ?? throw new InvalidOperationException($"{SheetIdKey} is not configured.");
        var email = configuration[ServiceAccountEmailKey]
            ?? throw new InvalidOperationException($"{ServiceAccountEmailKey} is not configured.");
        var privateKey = configuration[ServiceAccountKeyKey]
            ?? throw new InvalidOperationException($"{ServiceAccountKeyKey} is not configured.");

        // App settings store the PEM key as a single line with literal "\n" sequences.
        var credential = new ServiceAccountCredential(
            new ServiceAccountCredential.Initializer(email)
            {
                Scopes = [SheetsService.Scope.Spreadsheets]
            }.FromPrivateKey(privateKey.Replace("\\n", "\n")));

        _sheetsService = new SheetsService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName       = "InvestissementsDashboard"
        });
    }

    public async Task<IReadOnlyList<IReadOnlyList<object>>> GetRangeAsync(string sheetName, CancellationToken ct = default)
    {
        // StockEvaluations fills 25 of these 26 columns: beyond Z, a column would be silently left out until this is widened.
        var request = _sheetsService.Spreadsheets.Values.Get(_sheetId, $"{sheetName}!A:Z");
        // Raw typed values (numbers as numbers, no locale/currency formatting) — mirrors
        // what Apps Script's getValues() returns, unlike the API's formatted-string default.
        request.ValueRenderOption = SpreadsheetsResource.ValuesResource.GetRequest.ValueRenderOptionEnum.UNFORMATTEDVALUE;

        var response = await ExecuteAsync(sheetName, () => request.ExecuteAsync(ct));

        return response.Values?
            .Select(row => (IReadOnlyList<object>)row.ToList())
            .ToList()
            ?? [];
    }

    public async Task AppendRowAsync(string sheetName, IReadOnlyList<object> values, CancellationToken ct = default)
    {
        EnsureWritable(sheetName);

        var body    = new ValueRange { Values = [values.ToList()] };
        var request = _sheetsService.Spreadsheets.Values.Append(body, _sheetId, $"{sheetName}!A1");
        // RAW: text written by an MCP client must never be interpreted as a formula (e.g. "=IMPORTXML(...)").
        request.ValueInputOption = SpreadsheetsResource.ValuesResource.AppendRequest.ValueInputOptionEnum.RAW;
        request.InsertDataOption = SpreadsheetsResource.ValuesResource.AppendRequest.InsertDataOptionEnum.INSERTROWS;

        await ExecuteAsync(sheetName, () => request.ExecuteAsync(ct));
    }

    public async Task UpdateCellsAsync(string sheetName, IReadOnlyList<SheetCellUpdate> updates, CancellationToken ct = default)
    {
        EnsureWritable(sheetName);
        if (updates.Count == 0)
            return;

        var body = new BatchUpdateValuesRequest
        {
            ValueInputOption = "RAW",
            Data = updates.Select(u => new ValueRange
            {
                Range  = $"{sheetName}!{ColumnLetter(u.ColumnIndex)}{u.RowNumber}",
                Values = [[u.Value]]
            }).ToList()
        };

        var request = _sheetsService.Spreadsheets.Values.BatchUpdate(body, _sheetId);
        await ExecuteAsync(sheetName, () => request.ExecuteAsync(ct));
    }

    public void Dispose() => _sheetsService.Dispose();

    private static async Task<T> ExecuteAsync<T>(string sheetName, Func<Task<T>> call)
    {
        try
        {
            return await call();
        }
        catch (GoogleApiException ex) when (IsMissingSheet(ex))
        {
            throw new SheetNotFoundException(sheetName, ex);
        }
    }

    // Google has no dedicated error for a missing tab: it rejects the range as unparseable. Every range built here is
    // well formed, so the only part it can fail to resolve is the tab name.
    internal static bool IsMissingSheet(GoogleApiException ex)
        => ex.HttpStatusCode == HttpStatusCode.BadRequest
           && (ex.Error?.Message ?? ex.Message).Contains("Unable to parse range", StringComparison.OrdinalIgnoreCase);

    private static void EnsureWritable(string sheetName)
    {
        if (!WritableSheets.Contains(sheetName))
            throw new InvalidOperationException($"Writing to sheet '{sheetName}' is not allowed.");
    }

    // 0 → A, 25 → Z, 26 → AA.
    private static string ColumnLetter(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        var letters = "";
        for (var n = index + 1; n > 0; n = (n - 1) / 26)
            letters = (char)('A' + (n - 1) % 26) + letters;
        return letters;
    }
}

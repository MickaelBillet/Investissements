using InvestissementsDashboard.Api.Services;
using InvestissementsDashboard.GoogleSheets;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace InvestissementsDashboard.Api.Tests.Services;

// Fictitious figures: the repository is public.
public class ReportHistoryServiceTests
{
    private static readonly IReadOnlyList<object> Header = ["SentAt", "ReportDate", "PayloadJson"];

    private const string FullPayload = """
        {"netCapital":50000,"roiOnCapitalEngaged":8.5,
         "variations":{"weekly":{"netCapital":0.4,"roiOnCapitalEngaged":1.2},
                       "monthly":{"netCapital":1.5,"roiOnCapitalEngaged":-3.4},
                       "ytd":{"netCapital":6,"roiOnCapitalEngaged":null},
                       "yearly":null},
         "assetClasses":[{"name":"Stocks","currentTotal":30000,"weight":60},{"name":"Bonds","currentTotal":20000,"weight":40}]}
        """;

    private static string Payload(decimal netCapital) => $$"""{"netCapital":{{netCapital}},"roiOnCapitalEngaged":null,"variations":{"weekly":null,"monthly":null,"ytd":null,"yearly":null},"assetClasses":[]}""";

    private static ReportHistoryService CreateService(Mock<IGoogleSheetsClient> mock, ILogger<ReportHistoryService>? logger = null)
        => new(mock.Object, new MemoryCache(new MemoryCacheOptions()), logger ?? NullLogger<ReportHistoryService>.Instance);

    private static Mock<IGoogleSheetsClient> MockSheet(params IReadOnlyList<object>[] rows)
    {
        var mock = new Mock<IGoogleSheetsClient>();
        IReadOnlyList<IReadOnlyList<object>> sheet = [Header, .. rows];
        mock.Setup(s => s.GetRangeAsync("ReportHistory", It.IsAny<CancellationToken>())).ReturnsAsync(sheet);
        return mock;
    }

    private static void VerifyWarningLogged(Mock<ILogger<ReportHistoryService>> logger, Times times)
        => logger.Verify(l => l.Log(LogLevel.Warning, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception?>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), times);

    // ── Mapping ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_FullRow_MapsEveryField()
    {
        var mock = MockSheet(["2026-12-28T08:00:05", "2026-12-28", FullPayload]);

        var entry = Assert.Single(await CreateService(mock).GetAllAsync());

        Assert.Equal(new DateTime(2026, 12, 28, 8, 0, 5), entry.SentAt);
        Assert.Equal(new DateOnly(2026, 12, 28), entry.ReportDate);
        Assert.Equal(50000m, entry.NetCapital);
        Assert.Equal(8.5m, entry.RoiOnCapitalEngaged);
        Assert.Equal(0.4m, entry.Variations.Weekly!.NetCapital);
        Assert.Equal(1.2m, entry.Variations.Weekly.RoiOnCapitalEngaged);
        Assert.Equal(-3.4m, entry.Variations.Monthly!.RoiOnCapitalEngaged);
        Assert.Equal(2, entry.AssetClasses.Count);
        Assert.Equal("Stocks", entry.AssetClasses[0].Name);
        Assert.Equal(30000m, entry.AssetClasses[0].CurrentTotal);
        Assert.Equal(60m, entry.AssetClasses[0].Weight);
    }

    [Fact]
    public async Task GetAllAsync_PeriodWithoutReference_KeepsNullVariation()
    {
        var mock = MockSheet(["2026-12-28T08:00:05", "2026-12-28", FullPayload]);

        var entry = Assert.Single(await CreateService(mock).GetAllAsync());

        Assert.Null(entry.Variations.Yearly);
        Assert.Equal(6m, entry.Variations.Ytd!.NetCapital);
        Assert.Null(entry.Variations.Ytd.RoiOnCapitalEngaged);
    }

    [Fact]
    public async Task GetAllAsync_NoRoi_KeepsNullRoi()
    {
        var mock = MockSheet(["2026-12-28T08:00:05", "2026-12-28", Payload(50000m)]);

        var entry = Assert.Single(await CreateService(mock).GetAllAsync());

        Assert.Null(entry.RoiOnCapitalEngaged);
        Assert.Empty(entry.AssetClasses);
    }

    [Fact]
    public async Task GetAllAsync_VariationsMissingFromJson_GivesNullPeriods()
    {
        var mock = MockSheet(["2026-12-28T08:00:05", "2026-12-28", """{"netCapital":50000}"""]);

        var entry = Assert.Single(await CreateService(mock).GetAllAsync());

        Assert.Null(entry.Variations.Weekly);
        Assert.Null(entry.Variations.Yearly);
        Assert.Empty(entry.AssetClasses);
    }

    [Fact]
    public async Task GetAllAsync_SentAtParsedAsDateTimeByGoogleClient_IsRead()
    {
        // Google's client library turns the ISO text written by the script into a DateTime: this is what the Api receives.
        var mock = MockSheet([new DateTime(2026, 12, 31, 9, 34, 50), "2026-12-28", Payload(50000m)]);

        var entry = Assert.Single(await CreateService(mock).GetAllAsync());

        Assert.Equal(new DateTime(2026, 12, 31, 9, 34, 50), entry.SentAt);
        Assert.Equal(new DateOnly(2026, 12, 28), entry.ReportDate);
    }

    [Fact]
    public async Task GetAllAsync_DatesAsDateTimeOffset_AreRead()
    {
        var mock = MockSheet([new DateTimeOffset(2026, 12, 31, 9, 34, 50, TimeSpan.FromHours(1)),
                              new DateTimeOffset(2026, 12, 28, 0, 0, 0, TimeSpan.FromHours(1)), Payload(50000m)]);

        var entry = Assert.Single(await CreateService(mock).GetAllAsync());

        Assert.Equal(new DateTime(2026, 12, 31, 9, 34, 50), entry.SentAt);
        Assert.Equal(new DateOnly(2026, 12, 28), entry.ReportDate);
    }

    [Fact]
    public async Task GetAllAsync_DatesStoredAsSerialNumbers_AreRead()
    {
        // A cell reformatted by hand comes back as a serial number (days since 1899-12-30).
        var mock = MockSheet([46384.5, 46384L, Payload(50000m)]);

        var entry = Assert.Single(await CreateService(mock).GetAllAsync());

        Assert.Equal(new DateOnly(2026, 12, 28), entry.ReportDate);
        Assert.Equal(new DateTime(2026, 12, 28, 12, 0, 0), entry.SentAt);
    }

    [Fact]
    public async Task GetAllAsync_AssetClassWithoutName_IsSkipped()
    {
        var payload = """{"netCapital":50000,"assetClasses":[{"name":"","currentTotal":10,"weight":1},{"name":"Cash","currentTotal":5000,"weight":10}]}""";
        var mock = MockSheet(["2026-12-28T08:00:05", "2026-12-28", payload]);

        var entry = Assert.Single(await CreateService(mock).GetAllAsync());

        Assert.Equal("Cash", Assert.Single(entry.AssetClasses).Name);
    }

    // ── Unreadable rows ───────────────────────────────────────────────────────

    [Theory]
    [InlineData("not a date", "2026-12-28", """{"netCapital":50000}""")]
    [InlineData("2026-12-28T08:00:05", "28/12/2026", """{"netCapital":50000}""")]
    [InlineData("2026-12-28T08:00:05", "2026-12-28", "{not json")]
    [InlineData("2026-12-28T08:00:05", "2026-12-28", """{"roiOnCapitalEngaged":8.5}""")]
    [InlineData("2026-12-28T08:00:05", "2026-12-28", "null")]
    public async Task GetAllAsync_UnreadableRow_IsSkippedAndLogged(string sentAt, string reportDate, string payload)
    {
        var mock = MockSheet(
            [sentAt, reportDate, payload],
            ["2026-12-21T08:00:02", "2026-12-21", Payload(49000m)]);
        var logger = new Mock<ILogger<ReportHistoryService>>();

        var result = await CreateService(mock, logger.Object).GetAllAsync();

        Assert.Equal(49000m, Assert.Single(result).NetCapital);
        VerifyWarningLogged(logger, Times.Once());
    }

    [Fact]
    public async Task GetAllAsync_BlankRow_IsIgnoredWithoutWarning()
    {
        var mock = MockSheet(
            ["", "", ""],
            ["2026-12-21T08:00:02", "2026-12-21", Payload(49000m)]);
        var logger = new Mock<ILogger<ReportHistoryService>>();

        var result = await CreateService(mock, logger.Object).GetAllAsync();

        Assert.Single(result);
        VerifyWarningLogged(logger, Times.Never());
    }

    // ── Order ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_RowsInAnyOrder_ReturnsMostRecentFirst()
    {
        var mock = MockSheet(
            ["2026-12-14T08:00:00", "2026-12-14", Payload(48000m)],
            ["2026-12-28T08:00:00", "2026-12-28", Payload(50000m)],
            ["2026-12-21T08:00:00", "2026-12-21", Payload(49000m)]);

        var result = await CreateService(mock).GetAllAsync();

        Assert.Equal([50000m, 49000m, 48000m], result.Select(e => e.NetCapital));
    }

    [Fact]
    public async Task GetAllAsync_SameReportDate_LatestSentFirst()
    {
        // A report sent twice for the same snapshot (e.g. a manual run of rapportHebdomadaire).
        var mock = MockSheet(
            ["2026-12-28T08:00:00", "2026-12-28", Payload(50000m)],
            ["2026-12-28T10:30:00", "2026-12-28", Payload(50100m)]);

        var result = await CreateService(mock).GetAllAsync();

        Assert.Equal([50100m, 50000m], result.Select(e => e.NetCapital));
    }

    // ── Empty and missing sheet ───────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_HeaderOnly_ReturnsEmpty()
    {
        Assert.Empty(await CreateService(MockSheet()).GetAllAsync());
    }

    [Fact]
    public async Task GetAllAsync_SheetDoesNotExistYet_ReturnsEmpty()
    {
        var mock = new Mock<IGoogleSheetsClient>();
        mock.Setup(s => s.GetRangeAsync("ReportHistory", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new SheetNotFoundException("ReportHistory", new InvalidOperationException("Unable to parse range")));

        Assert.Empty(await CreateService(mock).GetAllAsync());
    }

    [Fact]
    public async Task GetAllAsync_SheetsUnreachable_Throws()
    {
        var mock = new Mock<IGoogleSheetsClient>();
        mock.Setup(s => s.GetRangeAsync("ReportHistory", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("unreachable"));

        await Assert.ThrowsAsync<HttpRequestException>(() => CreateService(mock).GetAllAsync());
    }

    // ── Cache ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_CalledTwice_ReadsTheSheetOnce()
    {
        var mock = MockSheet(["2026-12-28T08:00:05", "2026-12-28", Payload(50000m)]);
        var service = CreateService(mock);

        await service.GetAllAsync();
        await service.GetAllAsync();

        mock.Verify(s => s.GetRangeAsync("ReportHistory", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAllAsync_ConcurrentCalls_ReadTheSheetOnce()
    {
        var mock = MockSheet(["2026-12-28T08:00:05", "2026-12-28", Payload(50000m)]);
        var service = CreateService(mock);

        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => service.GetAllAsync()));

        mock.Verify(s => s.GetRangeAsync("ReportHistory", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task InvalidateCache_AfterRead_ReadsTheSheetAgain()
    {
        var mock = MockSheet(["2026-12-28T08:00:05", "2026-12-28", Payload(50000m)]);
        var service = CreateService(mock);

        await service.GetAllAsync();
        service.InvalidateCache();
        await service.GetAllAsync();

        mock.Verify(s => s.GetRangeAsync("ReportHistory", It.IsAny<CancellationToken>()), Times.Exactly(2));
    }
}

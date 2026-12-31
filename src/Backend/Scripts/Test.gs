// =====================================================================
// Test.gs — Manual test functions. Run individually in the Apps Script
// editor (Run > select function), check Logs (Ctrl+Entrée).
//
// No more doGet-based tests — there is no HTTP entry point anymore.
// These call the remaining handlers directly, exactly as
// rapportHebdomadaire() does.
// =====================================================================

function testSnapshotGetHistory() {
  Logger.log(JSON.stringify(handleSnapshot("getHistory", {})));
}

function testAssetClassGetDistribution() {
  Logger.log(JSON.stringify(handleAssetClass("getDistribution", {})));
}

function testSupportTypeGetDistribution() {
  Logger.log(JSON.stringify(handleSupportType("getDistribution", {})));
}

function testAssetGetDistributionByRisk() {
  Logger.log(JSON.stringify(handleAsset("getDistributionByRisk", {})));
}

function testRapportHebdomadaire() {
  rapportHebdomadaire(); // Sends real email — check Gmail inbox
}

function testGetNextAssetId() {
  // Mixed number/text-typed IDs — the text-typed max (103) must still be found,
  // otherwise the next ID (should be 104) collides with the existing row 103.
  const assetData = [
    [], // header
    buildAssetRow(0, "Novo Nordisk"),
    buildAssetRow(102, "Melvan Horizon"),
    buildAssetRow("103", "Melvan Horizon T3") // text-typed ID
  ];

  const nextId = getNextAssetId(assetData);
  Logger.log(nextId); // Expected: 104
}

function buildAssetRow(id, name) {
  const row = [];
  row[COL_ID]   = id;
  row[COL_NAME] = name;
  return row;
}

function testFindNewAssetsToAdd() {
  // Header row + 4 source rows:
  // - "ETF World"    → already in destination, must be excluded
  // - "Cash Livret"  → new, current = 0, must be excluded
  // - "Crypto Kraken"→ new, current > 0, must be included
  // - "Crypto Kraken"→ duplicate name in source, must not create a second entry
  const resultData = [
    [], // header
    buildBilanRow("ETF World", 2, 1000, 0, 0, 5000),
    buildBilanRow("Cash Livret", 0, "ND", 0, 0, 0),
    buildBilanRow("Crypto Kraken", 4, 200, 0, 0, 350),
    buildBilanRow("Crypto Kraken", 4, 200, 0, 0, 350)
  ];

  const existingNames = new Set(["ETF World"]);

  const result = findNewAssetsToAdd(resultData, existingNames);
  Logger.log(JSON.stringify(result)); // Expected: only "Crypto Kraken", once
}

function buildBilanRow(name, risk, totalPurchases, totalSales, dividends, current) {
  const row = [];
  row[COL_SOURCE_ASSETS]         = name;
  row[COL_SOURCE_RISK]           = risk;
  row[COL_SOURCE_TOTAL_PURCHASES] = totalPurchases;
  row[COL_SOURCE_TOTAL_SALES]    = totalSales;
  row[COL_SOURCE_DIVIDEND]       = dividends;
  row[COL_SOURCE_CURRENT_TOTAL]  = current;
  return row;
}

function testBuildNewAssetRow() {
  const asset = { name: "Crypto Kraken", risk: 4, totalPurchases: 200, totalSales: 0, dividends: 0, current: 350 };
  const row   = buildNewAssetRow(42, asset);

  Logger.log(JSON.stringify(row));
  // Expected: row[COL_ID] === "42" (text, not a number), row[COL_NAME] === "Crypto Kraken",
  // classification columns (AssetClass, SupportType, Support, AssetType, Sector, Geography) === "Not Defined",
  // row[COL_CURRENT_TOTAL] === 350
}

function testBuildSnapshotRow() {
  // Full row — all fields populated
  const rowComplete = ["2026-05-04", 78450.00, 42.15, 87.30, 65000.00, 83200.00, 1200.00];
  Logger.log("complete   : " + JSON.stringify(buildSnapshotRow(rowComplete)));

  // Missing lifeStrategy/msciWorld — must fall back to null, not 0
  const rowMissingRefs = ["2026-05-05", 79000.00, "", "", 65000.00, 83200.00, 1250.00];
  Logger.log("missingRefs: " + JSON.stringify(buildSnapshotRow(rowMissingRefs)));

  // Missing netCapital — must fall back to 0
  const rowNoNetCapital = ["2026-05-06", "", 42.20, 87.35, 65000.00, 83200.00, 1300.00];
  Logger.log("noNetCapital: " + JSON.stringify(buildSnapshotRow(rowNoNetCapital)));
}

function testReadSourceWatchlistNames() {
  // Header + blank cell + padded name + duplicate: the header and the blank
  // cell are dropped, the padded name is trimmed, the duplicate is kept once.
  const sourceData = [
    ["Nom"],
    ["Novo Nordisk"],
    [""],
    ["  ASML  "],
    ["Novo Nordisk"]
  ];

  Logger.log(JSON.stringify(readSourceWatchlistNames(sourceData)));
  // Expected: ["Novo Nordisk","ASML"]
}

function testBuildWatchlistRows() {
  // "ASML" keeps its hand-entered ISIN, "Hermès" is new (empty ISIN),
  // "LVMH" was removed from the source and must not appear.
  const destData = [
    ["Name", "ISIN"],
    ["ASML", "NL0010273215"],
    ["LVMH", "FR0000121014"]
  ];

  const isinsByName = getExistingIsinsByName(destData);
  const rows        = buildWatchlistRows(["ASML", "Hermès"], isinsByName);

  Logger.log(JSON.stringify(rows));
  // Expected: [["ASML","NL0010273215"],["Hermès",""]]
}

// Fictitious figures (the repository is public): never paste real report data here.
function buildSampleReportData() {
  return {
    date        : "2026-12-28",
    netCapital  : 50000,
    assetCount  : 12,
    averageRisk : 2.1,
    roi         : { roiOnCapitalEngaged: 8.5 },
    variations  : {
      weekly : { portfolio: 0.4, roiOnCapitalEngaged: 1.2 },
      monthly: { portfolio: 1.5, roiOnCapitalEngaged: -3.4 },
      ytd    : { portfolio: 6.0, roiOnCapitalEngaged: 12.0 },
      yearly : null
    },
    assetClassDist : [
      { id: 0, name: "Stocks", currentTotal: 30000, weightInPortfolio: 60 },
      { id: 1, name: "Bonds",  currentTotal: 20000, weightInPortfolio: 40 }
    ],
    supportTypeDist: [{ id: 0, name: "PEA", currentTotal: 50000, weightInPortfolio: 100 }],
    riskDist       : []
  };
}

function testBuildReportHistoryPayload() {
  Logger.log(JSON.stringify(buildReportHistoryPayload(buildSampleReportData())));
  // Expected: netCapital 50000, roiOnCapitalEngaged 8.5,
  // variations.weekly = {netCapital: 0.4, roiOnCapitalEngaged: 1.2}, variations.yearly = null,
  // assetClasses = [{name:"Stocks", currentTotal:30000, weight:60}, {name:"Bonds", currentTotal:20000, weight:40}],
  // and no assetCount, averageRisk, supportTypeDist or riskDist.

  const noRoi = buildSampleReportData();
  noRoi.roi = null;
  noRoi.variations = { weekly: null, monthly: null, ytd: null, yearly: null };
  Logger.log(JSON.stringify(buildReportHistoryPayload(noRoi)));
  // Expected: roiOnCapitalEngaged null, every variation null.
}

function testBuildReportHistoryRow() {
  Logger.log(JSON.stringify(buildReportHistoryRow(new Date(2026, 11, 28, 8, 0, 5), buildSampleReportData())));
  // Expected: ["2026-12-28T08:00:05", "2026-12-28", "{\"netCapital\":50000,...}"]
}

function testLogWeeklyReport() {
  // Writes a real row in the ReportHistory sheet (created if missing), with fictitious figures:
  // check that the three cells are plain text, then delete the row by hand.
  logWeeklyReport(buildSampleReportData());
}

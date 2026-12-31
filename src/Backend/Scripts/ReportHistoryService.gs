// =====================================================================
// ReportHistoryService.gs — Keeps the figures of each weekly report
// (ReportHistory sheet, DEST), read by the Api for the dashboard.
// =====================================================================

// --- Extracts the kept figures from the report data (pure function) ---
// Only net capital, ROI, their variations and the asset class distribution are kept:
// the other blocks of the email are either not wanted in the history or already
// available elsewhere (see Docs/PLAN-FONCTIONNALITES.md §1.1).
function buildReportHistoryPayload(reportData) {
  const variations = reportData.variations || {};

  // "portfolio" in computeVariations() is the net capital variation: the payload names it explicitly.
  function variation(key) {
    const v = variations[key];
    if (!v) return null;
    return {
      netCapital         : v.portfolio !== undefined ? v.portfolio : null,
      roiOnCapitalEngaged: v.roiOnCapitalEngaged !== undefined ? v.roiOnCapitalEngaged : null
    };
  }

  const assetClasses = Array.isArray(reportData.assetClassDist)
    ? reportData.assetClassDist.map(item => ({
        name        : item.name,
        currentTotal: item.currentTotal,
        weight      : item.weightInPortfolio // percentage (0–100), as in the email
      }))
    : [];

  return {
    netCapital         : reportData.netCapital,
    roiOnCapitalEngaged: reportData.roi ? reportData.roi.roiOnCapitalEngaged : null,
    variations: {
      weekly : variation("weekly"),
      monthly: variation("monthly"),
      ytd    : variation("ytd"),
      yearly : variation("yearly")
    },
    assetClasses
  };
}

// --- Builds the sheet row [SentAt, ReportDate, PayloadJson] (pure function) ---
function buildReportHistoryRow(sentAt, reportData) {
  const row = [];
  row[COL_RH_SENT_AT]     = Utilities.formatDate(sentAt, Session.getScriptTimeZone(), "yyyy-MM-dd'T'HH:mm:ss");
  row[COL_RH_REPORT_DATE] = reportData.date;
  row[COL_RH_PAYLOAD]     = JSON.stringify(buildReportHistoryPayload(reportData));
  return row;
}

// --- Appends one row per sent report; never throws ---
// Called after the email is sent: a failure here must not hide the fact that the
// report went out, so it is logged and swallowed.
function logWeeklyReport(reportData) {
  try {
    const sheet = getOrCreateReportHistorySheet();
    const row   = buildReportHistoryRow(new Date(), reportData);
    const range = sheet.getRange(sheet.getLastRow() + 1, 1, 1, row.length);

    // Plain text: otherwise Sheets turns the dates into date values and could read the JSON as input.
    range.setNumberFormat("@");
    range.setValues([row]);
    Logger.log("Weekly report logged in " + SHEET_REPORT_HISTORY + " for " + reportData.date);
  } catch (e) {
    Logger.log("Logging the weekly report failed: " + e);
  }
}

// --- The sheet is created with its header on first use, so nothing has to be prepared by hand ---
function getOrCreateReportHistorySheet() {
  const spreadsheet = SpreadsheetApp.openById(DEST_ID);
  let sheet = spreadsheet.getSheetByName(SHEET_REPORT_HISTORY);
  if (sheet) return sheet;

  sheet = spreadsheet.insertSheet(SHEET_REPORT_HISTORY);
  sheet.getRange(1, 1, 1, 3).setValues([["SentAt", "ReportDate", "PayloadJson"]]);
  return sheet;
}

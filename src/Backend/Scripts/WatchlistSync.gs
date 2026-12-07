// =====================================================================
// WatchlistSync.gs — ETL step: copy the watchlist from the source sheet
// ("Investissements" › Watchlist) into the destination Watchlist tab
// read by the Api. The source is the single source of truth for names;
// ISINs only exist in the destination, so they are carried over by name.
// =====================================================================

function syncWatchlist() {
  const source = SpreadsheetApp.openById(SOURCE_ID);
  const dest   = SpreadsheetApp.openById(DEST_ID);

  const sourceSheet = source.getSheetByName(SOURCE_WATCHLIST);
  const destSheet   = dest.getSheetByName(SHEET_WATCHLIST);

  // A missing tab is a configuration error, not an empty watchlist: bail out
  // without touching the destination, otherwise a renamed tab would wipe it.
  if (!sourceSheet || !destSheet) {
    Logger.log("⚠️ Watchlist sync skipped — tab not found (source: " + !!sourceSheet + ", dest: " + !!destSheet + ")");
    return;
  }

  const names       = readSourceWatchlistNames(sourceSheet.getDataRange().getValues());
  const isinsByName = getExistingIsinsByName(destSheet.getDataRange().getValues());
  const rows        = buildWatchlistRows(names, isinsByName);

  const lastRow = destSheet.getLastRow();
  if (lastRow > 1) {
    destSheet.getRange(2, COL_WL_NAME + 1, lastRow - 1, 2).clearContent();
  }

  if (rows.length > 0) {
    destSheet.getRange(2, COL_WL_NAME + 1, rows.length, 2).setValues(rows);
  }

  Logger.log("✅ Watchlist synced: " + rows.length + " stock(s)");
}

// --- Trimmed, non-empty, de-duplicated names from the source, in source order (header skipped) ---
function readSourceWatchlistNames(sourceData) {
  const seen  = new Set();
  const names = [];

  for (let i = 1; i < sourceData.length; i++) {
    const name = String(sourceData[i][COL_SOURCE_WL_NAME] ?? "").trim();
    if (!name || seen.has(name)) continue;

    seen.add(name);
    names.push(name);
  }

  return names;
}

// --- ISINs already entered by hand in the destination, keyed by trimmed name (header skipped) ---
function getExistingIsinsByName(destData) {
  const isins = new Map();

  for (let i = 1; i < destData.length; i++) {
    const name = String(destData[i][COL_WL_NAME] ?? "").trim();
    const isin = String(destData[i][COL_WL_ISIN] ?? "").trim();
    if (name && isin) isins.set(name, isin);
  }

  return isins;
}

// --- Destination rows [name, isin]; a stock new to the watchlist gets an empty ISIN ---
function buildWatchlistRows(names, isinsByName) {
  return names.map(name => {
    const row = [];
    row[COL_WL_NAME] = name;
    row[COL_WL_ISIN] = isinsByName.get(name) || "";
    return row;
  });
}

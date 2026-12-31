// =====================================================================
// Config.gs — Shared enumerations and constants
// =====================================================================


const SOURCE_ID    = "188bNY_oSVrHZKZ1Vadj7SxnCosDDw2g-oG8UjDARMAI";
const DEST_ID      = "1Dvhz3AME0WoGkmiJQ5eBQ4FYno4l_kuyiShk75TZZNE";
const REPORT_EMAIL = "mickael.billet@gmail.com";

const NET_PURCHASES = "C49";
const TOTAL_PURCHASES = "F70";
const TOTAL_SALES = "F72";
const TOTAL_RETURNS = "F62";
const CASH_PEA = "B70";
const SMART_CASH_MINTOS ="B72";

// --- SOURCE - Sheet name
const SOURCE_RESULTS = "Bilan";
const SOURCE_WATCHLIST = "Watchlist";

// --- SOURCE - Watchlist sheet column (0-based) ---
const COL_SOURCE_WL_NAME = 0; // A — names start at row 2, no ISIN in the source

// --- SOURCE - Column
const COL_SOURCE_ASSETS = 13;
const COL_SOURCE_TOTAL_PURCHASES = 19;
const COL_SOURCE_DIVIDEND = 21;
const COL_SOURCE_TOTAL_SALES = 20;
const COL_SOURCE_CURRENT_TOTAL= 22;
const COL_SOURCE_RISK = 17;

// --- Sheet names ---
const SHEET_ASSETS       = "Asset";
const SHEET_SNAPSHOT     = "Snapshot";
const SHEET_ASSET_CLASS  = "AssetClass";
const SHEET_ASSET_TYPE   = "AssetType";
const SHEET_SUPPORT_TYPE = "SupportType";
const SHEET_SUPPORT      = "Support";
const SHEET_WATCHLIST    = "Watchlist";
const SHEET_REPORT_HISTORY = "ReportHistory";

// --- ReportHistory sheet column indexes (0-based) — layout read by the Api ---
const COL_RH_SENT_AT     = 0; // A — "yyyy-MM-ddTHH:mm:ss", script time zone
const COL_RH_REPORT_DATE = 1; // B — "yyyy-MM-dd", date of the snapshot the report is about
const COL_RH_PAYLOAD     = 2; // C — JSON, see buildReportHistoryPayload()

// --- Watchlist sheet column indexes (0-based) — layout read by the Api (SheetMappers) ---
const COL_WL_NAME = 0; // A
const COL_WL_ISIN = 1; // B — filled manually, preserved by the ETL

// --- Assets sheet column indexes (0-based) ---
const COL_ID              = 0;  // A
const COL_NAME            = 1;  // B
const COL_ASSET_CLASS     = 2;  // C
const COL_SUPPORT_TYPE    = 3;  // D
const COL_SUPPORT         = 4;  // E
const COL_ASSET_TYPE      = 5;  // F
const COL_SECTOR          = 6;  // G
const COL_INFORMATION     = 7;  // H
const COL_GEOGRAPHY       = 8;  // I
const COL_RISK            = 9;  // J
const COL_TOTAL_PURCHASES = 10; // K
const COL_TOTAL_SALES     = 11; // L
const COL_DIVIDENDS       = 12; // M
const COL_CURRENT_TOTAL   = 13; // N
const COL_ISIN            = 14; // O — filled manually, never written by the ETL

// --- AssetClass enumeration ---
const ASSET_CLASS = {
  STOCKS       : "Stocks",
  BONDS        : "Bonds",
  CASH         : "Cash",
  PRIVATE_DEBT : "PrivateDebt",
  REAL_ESTATE  : "RealEstate",
  COMMODITIES  : "Commodities",
  CRYPTO       : "Crypto",
  MISCELLANEOUS: "Miscellaneous"
};

// --- AssetType enumeration ---
const ASSET_TYPE = {
  STOCK           : "Stock",
  ETF_STOCKS      : "ETF_Stocks",
  ETF_BONDS       : "ETF_Bunds",
  CASH_DEPOSIT    : "Cash_Deposite",
  MARKET_BONDS    : "MarketBonds",
  SAVINGS         : "Savings",
  DIRECT_LOANS    : "Direct loans (P2P)",
  SCI_SCPI        : "SCI_SCPI",
  ETC_COMMODITIES : "ETC_ETC_Commodities",
  CRYPTO          : "Crypto",
  UNLISTED_BONDS  : "UnlistedBonds",
  OPCVM           : "OPCVM",
  EURO_FUNDS      : "EuroFunds",
  MONEY_MARKET_ETF: "MoneyMarketETF"
};

// --- SupportType enumeration ---
const SUPPORT_TYPE = {
  ACCOUNT_BANK  : "AccountBank",
  BOOKLET       : "Booklet",
  PLATFORM      : "Platform",
  CTO           : "CTO",
  PEA           : "PEA",
  LIFE_INSURANCE: "LifeInsurance"
};

// --- Support enumeration ---
const SUPPORT = {
  CTO_TR     : "CTO TR",
  LIVRET_A   : "Livret A",
  LDD        : "LDD",
  TRADE_REP  : "Trade Republic",
  PEA_TR     : "PEA TR",
  SPIRICA    : "Spirica",
  GENERALI   : "Generali",
  PERRBERRY  : "PerrBerry",
  MINTOS     : "Mintos",
  ENERFIP    : "Enerfip",
  BIENPRETER : "BienPrêter",
  LENDOSPHERE: "Lendosphère",
  KRAKEN     : "Kraken"
};

// --- Geography filter: asset classes eligible for geographic breakdown ---
// Asset type eligibility is read dynamically from the AssetType sheet (GeoSectorEligible column) — see getAssetTypeMeta().
const GEOGRAPHY_ASSET_CLASSES = [ASSET_CLASS.STOCKS, ASSET_CLASS.BONDS];

/// --- Risk scale (0=risk free, 1=very low, 4=high) ---
const RISK = {
  RISK_FREE: 0,
  VERY_LOW : 1,
  LOW      : 2,
  MEDIUM   : 3,
  HIGH     : 4
};
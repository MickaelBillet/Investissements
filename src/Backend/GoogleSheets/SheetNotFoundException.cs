namespace InvestissementsDashboard.GoogleSheets;

/// <summary>
/// The spreadsheet has no tab with the expected name. Kept apart from other Google failures because the owner can fix
/// it by renaming the tab, and Google's own message ("Unable to parse range") does not point to the cause.
/// </summary>
public sealed class SheetNotFoundException(string sheetName, Exception innerException)
    : Exception($"Sheet '{sheetName}' was not found in the spreadsheet.", innerException)
{
    public string SheetName { get; } = sheetName;
}

namespace InvestissementsDashboard.GoogleSheets;

public interface IGoogleSheetsClient
{
    Task<IReadOnlyList<IReadOnlyList<object>>> GetRangeAsync(string sheetName, CancellationToken ct = default);

    /// <summary>
    /// Appends one row after the last row of the sheet. Values are stored as given (RAW): a text starting with
    /// <c>=</c> stays text, never a formula. Throws <see cref="InvalidOperationException"/> for a sheet that is not
    /// writable.
    /// </summary>
    Task AppendRowAsync(string sheetName, IReadOnlyList<object> values, CancellationToken ct = default);

    /// <summary>
    /// Writes single cells in one call, values stored as given (RAW). Throws <see cref="InvalidOperationException"/>
    /// for a sheet that is not writable.
    /// </summary>
    Task UpdateCellsAsync(string sheetName, IReadOnlyList<SheetCellUpdate> updates, CancellationToken ct = default);
}

/// <summary>A value to write in one cell.</summary>
/// <param name="RowNumber">Sheet row number, 1-based (row 1 is the header).</param>
/// <param name="ColumnIndex">Column index, 0-based (A = 0), like the column constants of the Api mappers.</param>
public sealed record SheetCellUpdate(int RowNumber, int ColumnIndex, object Value);

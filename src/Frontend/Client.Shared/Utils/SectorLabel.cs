namespace InvestissementsDashboard.Client.Utils;

/// <summary>
/// French label of a sector, from the same translation keys as the dashboard's sector donuts (Technology, Consumer_Staples…).
/// Evaluation sectors are free text written by an MCP client, so the spelling of the key is not guaranteed.
/// </summary>
public static class SectorLabel
{
    /// <summary>The translation of the sector, or the sector as written when no key matches.</summary>
    public static string Translate(string? sector, Func<string, string> translate)
    {
        if (string.IsNullOrWhiteSpace(sector)) return sector ?? string.Empty;

        var trimmed = sector.Trim();
        // The translation service returns the key itself when it does not know it.
        foreach (var key in new[] { trimmed, trimmed.Replace(' ', '_').Replace('-', '_') })
        {
            var label = translate(key);
            if (label != key) return label;
        }

        return trimmed;
    }
}

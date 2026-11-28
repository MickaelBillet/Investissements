namespace InvestissementsDashboard.Shared;

public static class SectorParser
{
    // The Sector column holds either a single sector ("Energy") or, for funds, a breakdown in the same
    // "Name : X% - Name : Y%" format as Geography. Percentages are kept as entered (no normalisation),
    // consistent with the geography distribution.
    public static IEnumerable<(string Sector, decimal Pct)> Parse(string sector)
    {
        if (string.IsNullOrWhiteSpace(sector)) return [];

        if (!sector.Contains(':')) return [(sector.Trim(), 1m)];

        // Zero-weight entries are dropped so they produce neither an empty donut slice nor a 0 % drill-down row.
        return GeographyParser.Parse(sector).Where(p => p.Pct > 0m);
    }
}

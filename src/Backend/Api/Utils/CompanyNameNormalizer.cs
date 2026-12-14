using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace InvestissementsDashboard.Api.Utils;

/// <summary>
/// Reduces a company name to a comparable key, so an evaluation matches its watchlist entry despite legal suffixes,
/// accents, case and punctuation ("Convatec Group plc" and "ConvaTec" give the same key). The watchlist is matched
/// by name only: its ISIN column is filled by hand and was found unreliable.
/// </summary>
internal static partial class CompanyNameNormalizer
{
    public static string Normalize(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "";

        return NoiseRegex().Replace(RemoveDiacritics(name).ToLowerInvariant(), "");
    }

    private static string RemoveDiacritics(string text)
    {
        var decomposed = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                builder.Append(c);
        }
        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    [GeneratedRegex(@"\b(ab|sa|se|plc|group|groupe|oyj|ag|nv|inc|corp|ltd|spa)\b|[^a-z0-9]")]
    private static partial Regex NoiseRegex();
}

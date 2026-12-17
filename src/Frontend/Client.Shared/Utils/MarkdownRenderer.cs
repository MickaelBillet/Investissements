using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace InvestissementsDashboard.Client.Utils;

/// <summary>
/// Renders the evaluation reports. They are written by an MCP client, so they are untrusted: raw HTML is escaped
/// and a link or image can only point to http(s), mailto or a relative address.
/// </summary>
public static class MarkdownRenderer
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .DisableHtml()
        .Build();

    public static string ToSafeHtml(string? markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown)) return string.Empty;

        var document = Markdown.Parse(markdown, Pipeline);
        foreach (var link in document.Descendants<LinkInline>())
        {
            if (!IsSafeUrl(link.Url)) link.Url = "#";
        }
        // "<javascript:...>" is a valid CommonMark autolink.
        foreach (var autolink in document.Descendants<AutolinkInline>())
        {
            if (!IsSafeUrl(autolink.Url)) autolink.Url = "#";
        }

        return Markdown.ToHtml(document, Pipeline);
    }

    // DisableHtml does not touch link targets: "javascript:" would still run on click. The scheme is read by hand,
    // with an allow list, because Uri parses "/path" as an absolute file URI on some platforms.
    internal static bool IsSafeUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return true;

        var trimmed = url.Trim();
        var end = trimmed.IndexOfAny([':', '/', '?', '#']);
        if (end < 0 || trimmed[end] != ':') return true; // relative address: no scheme

        return trimmed[..end].ToLowerInvariant() is "http" or "https" or "mailto";
    }
}

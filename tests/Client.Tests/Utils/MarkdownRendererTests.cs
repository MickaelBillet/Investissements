using InvestissementsDashboard.Client.Utils;

namespace InvestissementsDashboard.Client.Tests.Utils;

public class MarkdownRendererTests
{
    [Fact]
    public void ToSafeHtml_Markdown_RendersHeadingsAndTables()
    {
        var html = MarkdownRenderer.ToSafeHtml("# Titre\n\n| A | B |\n|---|---|\n| 1 | 2 |");

        Assert.Contains("<h1", html);
        Assert.Contains("<table>", html);
    }

    [Fact]
    public void ToSafeHtml_RawHtml_IsEscaped()
    {
        var html = MarkdownRenderer.ToSafeHtml("<script>alert(1)</script>\n\ntexte <img src=x onerror=alert(1)>");

        Assert.DoesNotContain("<script", html);
        Assert.DoesNotContain("<img", html);
        Assert.Contains("&lt;script&gt;", html);
    }

    [Theory]
    [InlineData("[clic](javascript:alert(1))")]
    [InlineData("[clic](JavaScript:alert(1))")]
    [InlineData("[clic](data:text/html,x)")]
    [InlineData("<javascript:alert(1)>")]
    [InlineData("![img](javascript:alert(1))")]
    public void ToSafeHtml_UnsafeLink_IsNeutralised(string markdown)
    {
        var html = MarkdownRenderer.ToSafeHtml(markdown);

        Assert.DoesNotContain("javascript:", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("data:", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ToSafeHtml_HttpsLink_IsKept()
    {
        var html = MarkdownRenderer.ToSafeHtml("[source](https://example.com/page)");

        Assert.Contains("href=\"https://example.com/page\"", html);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ToSafeHtml_Empty_ReturnsEmpty(string? markdown) => Assert.Equal(string.Empty, MarkdownRenderer.ToSafeHtml(markdown));

    [Theory]
    [InlineData("https://example.com", true)]
    [InlineData("mailto:a@example.com", true)]
    [InlineData("/evaluations", true)]
    [InlineData("#section", true)]
    [InlineData("page?a=b:c", true)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData(" vbscript:x", false)]
    [InlineData("file:///c:/x", false)]
    public void IsSafeUrl_Url_AllowsOnlyWebSchemesAndRelative(string url, bool expected)
        => Assert.Equal(expected, MarkdownRenderer.IsSafeUrl(url));
}

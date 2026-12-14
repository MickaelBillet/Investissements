using InvestissementsDashboard.Api.Utils;
using Xunit;

namespace InvestissementsDashboard.Api.Tests.Utils;

public class CompanyNameNormalizerTests
{
    [Theory]
    [InlineData("Convatec Group plc", "convatec")]
    [InlineData("ConvaTec", "convatec")]
    [InlineData("Lifco AB", "lifco")]
    [InlineData("Hermès International", "hermesinternational")]
    [InlineData("L'Oréal SA", "loreal")]
    [InlineData("Kone Oyj", "kone")]
    [InlineData("Porr AG", "porr")]
    [InlineData("ASML Holding N.V.", "asmlholdingnv")]
    [InlineData("Apple Inc.", "apple")]
    public void Normalize_CompanyName_ReturnsComparableKey(string name, string expected)
        => Assert.Equal(expected, CompanyNameNormalizer.Normalize(name));

    [Fact]
    public void Normalize_SuffixInsideAWord_IsKept()
        => Assert.Equal("sage", CompanyNameNormalizer.Normalize("Sage"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Normalize_Empty_ReturnsEmpty(string? name)
        => Assert.Equal("", CompanyNameNormalizer.Normalize(name));
}

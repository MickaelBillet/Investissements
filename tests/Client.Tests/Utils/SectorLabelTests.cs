using InvestissementsDashboard.Client.Utils;

namespace InvestissementsDashboard.Client.Tests.Utils;

public class SectorLabelTests
{
    // Same contract as ILocalizationService.Translate: an unknown key comes back unchanged.
    private static readonly Dictionary<string, string> Labels = new()
    {
        ["Healthcare"] = "Santé",
        ["Consumer_Staples"] = "Conso. courante",
    };

    private static string Translate(string key) => Labels.TryGetValue(key, out var label) ? label : key;

    [Theory]
    [InlineData("Healthcare", "Santé")]
    [InlineData(" Healthcare ", "Santé")]
    [InlineData("Consumer_Staples", "Conso. courante")]
    [InlineData("Consumer Staples", "Conso. courante")]
    [InlineData("Consumer-Staples", "Conso. courante")]
    public void Translate_KnownSector_ReturnsFrenchLabel(string sector, string expected)
        => Assert.Equal(expected, SectorLabel.Translate(sector, Translate));

    [Theory]
    [InlineData("Medical Devices", "Medical Devices")]
    [InlineData(" Semi-conducteurs ", "Semi-conducteurs")]
    public void Translate_UnknownSector_ReturnsItAsWritten(string sector, string expected)
        => Assert.Equal(expected, SectorLabel.Translate(sector, Translate));

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("  ", "  ")]
    public void Translate_Empty_ReturnsItUnchanged(string? sector, string expected)
        => Assert.Equal(expected, SectorLabel.Translate(sector, Translate));

    [Fact]
    public void Translate_RealResources_TranslatesDashboardSectors()
    {
        Assert.Equal("Santé", SectorLabel.Translate("Healthcare", Helpers.TestData.Translate));
        Assert.Equal("Conso. cyclique", SectorLabel.Translate("Consumer Discretionary", Helpers.TestData.Translate));
        Assert.Equal("Défense", SectorLabel.Translate("Defense", Helpers.TestData.Translate));
    }
}

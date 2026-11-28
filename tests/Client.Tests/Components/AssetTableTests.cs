using Bunit;
using InvestissementsDashboard.Client.Extensions;
using InvestissementsDashboard.Client.Shared;
using InvestissementsDashboard.Client.Tests.Helpers;
using InvestissementsDashboard.Client.Services;
using InvestissementsDashboard.Shared.Models;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor.Services;

namespace InvestissementsDashboard.Client.Tests.Components;

public class AssetTableTests : BunitContext
{
    public AssetTableTests()
    {
        Services.AddMudServices(opt => opt.PopoverOptions.CheckForPopoverProvider = false);
        Services.AddLocalizationMock();
        Services.AddPrivacyModeMock();
        Services.AddAssetViewModel();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void AssetTable_WhenNoAssets_DisplaysNoRecordsMessage()
    {
        var cut = Render<AssetTable>(p => p.Add(c => c.Assets, []));

        Assert.Contains("Aucun actif", cut.Markup);
    }

    [Fact]
    public void AssetTable_WhenAssetsProvided_DisplaysAssetNames()
    {
        var assets = new[]
        {
            TestData.Asset(name: "MSCI World", currentTotal: 5_000m),
            TestData.Asset(name: "Livret A",   currentTotal: 3_000m)
        };

        var cut = Render<AssetTable>(p => p.Add(c => c.Assets, assets));

        Assert.Contains("MSCI World", cut.Markup);
        Assert.Contains("Livret A",   cut.Markup);
    }

    [Fact]
    public void AssetTable_WhenRoiIsPositive_AppliesPositiveCssClass()
    {
        var assets = new[] { TestData.Asset(roi: 15.5m, currentTotal: 1_000m) };

        var cut = Render<AssetTable>(p => p.Add(c => c.Assets, assets));

        Assert.Contains("roi-positive", cut.Markup);
    }

    [Fact]
    public void AssetTable_WhenRoiIsNegative_AppliesNegativeCssClass()
    {
        var assets = new[] { TestData.Asset(roi: -5m, currentTotal: 1_000m) };

        var cut = Render<AssetTable>(p => p.Add(c => c.Assets, assets));

        Assert.Contains("roi-negative", cut.Markup);
    }

    [Fact]
    public void AssetTable_WhenCurrentTotalIsNull_DisplaysDash()
    {
        var nullAsset = new AssetDto(
            1, "NullAsset", "Stocks", "PEA", "PEA TR", "ETF_Stocks", "", "", "", 3,
            null, null, null, null, null, null, null, 0m);

        var cut = Render<AssetTable>(p => p.Add(c => c.Assets, [nullAsset]));

        Assert.Contains("—", cut.Markup);
    }

    [Fact]
    public void AssetTable_FooterDisplaysSumOfCurrentTotal()
    {
        var assets = new[]
        {
            TestData.Asset(name: "A", currentTotal: 5_000m),
            TestData.Asset(name: "B", currentTotal: 3_000m)
        };

        var cut = Render<AssetTable>(p => p.Add(c => c.Assets, assets));

        Assert.Contains("Total", cut.Markup);
        Assert.Contains("8",     cut.Markup); // 8 000
        Assert.Contains("€",     cut.Markup);
    }

    [Fact]
    public void AssetTable_WhenCoefficientsProvided_DisplaysCoefficientColumn()
    {
        var assets = new[] { TestData.Asset(id: 1, name: "MSCI World", currentTotal: 1_000m) };
        var coefficients = new Dictionary<int, decimal> { [1] = 0.41m };

        var cut = Render<AssetTable>(p => p
            .Add(c => c.Assets, assets)
            .Add(c => c.Coefficients, coefficients));

        Assert.Contains("Coefficient zone", cut.Markup);
        Assert.Contains("41", cut.Markup);
    }

    [Fact]
    public void AssetTable_WhenSectorHeaderKeyProvided_DisplaysSectorCoefficientHeader()
    {
        var assets = new[] { TestData.Asset(id: 1, name: "MSCI World", currentTotal: 1_000m) };
        var coefficients = new Dictionary<int, decimal> { [1] = 0.27m };

        var cut = Render<AssetTable>(p => p
            .Add(c => c.Assets, assets)
            .Add(c => c.Coefficients, coefficients)
            .Add(c => c.CoefficientHeaderKey, "Col_SectorCoefficient"));

        Assert.Contains("Coefficient secteur", cut.Markup);
        Assert.DoesNotContain("Coefficient zone", cut.Markup);
    }

    [Fact]
    public void AssetTable_WhenCoefficientsProvided_FooterUsesWeightedTotal()
    {
        var assets = new[]
        {
            TestData.Asset(id: 1, name: "A", currentTotal: 1_000m), // 41% → 410
            TestData.Asset(id: 2, name: "B", currentTotal: 2_000m)  // 24% → 480
        };
        var coefficients = new Dictionary<int, decimal> { [1] = 0.41m, [2] = 0.24m };

        var cut = Render<AssetTable>(p => p
            .Add(c => c.Assets, assets)
            .Add(c => c.Coefficients, coefficients));

        Assert.Contains((890m).ToEurAmount(), cut.Markup);
        Assert.DoesNotContain((3_000m).ToEurAmount(), cut.Markup);
    }

    [Fact]
    public void AssetTable_WhenCoefficientsNull_FooterUsesRawTotal()
    {
        var assets = new[]
        {
            TestData.Asset(name: "A", currentTotal: 1_000m),
            TestData.Asset(name: "B", currentTotal: 2_000m)
        };

        var cut = Render<AssetTable>(p => p.Add(c => c.Assets, assets));

        Assert.DoesNotContain("Coefficient zone", cut.Markup);
        Assert.Contains((3_000m).ToEurAmount(), cut.Markup);
    }

    [Fact]
    public void AssetTable_WhenPrivacyModeIsHidden_MasksAmounts()
    {
        Services.AddPrivacyModeMock(isHidden: true);
        var assets = new[] { TestData.Asset(name: "MSCI World", currentTotal: 5_000m, unrealizedGain: 100m, dividends: 42m) };

        var cut = Render<AssetTable>(p => p.Add(c => c.Assets, assets));

        Assert.Contains("*****", cut.Markup);
        Assert.DoesNotContain((5_000m).ToEurAmount(), cut.Markup);
        Assert.DoesNotContain((100m).ToEurAmount(), cut.Markup);
        Assert.DoesNotContain((42m).ToEurAmount(), cut.Markup);
    }

    [Fact]
    public void AssetTable_WhenDividendsProvided_DisplaysYieldInEuros()
    {
        var assets = new[] { TestData.Asset(currentTotal: 5_000m, yield: 7.25m, dividends: 42m) };

        var cut = Render<AssetTable>(p => p.Add(c => c.Assets, assets));

        Assert.Contains((42m).ToEurAmount(), cut.Markup);
        Assert.DoesNotContain((7.25m).ToPercentage(), cut.Markup);
    }

    [Fact]
    public void AssetTable_WithoutAgentRunner_ShowsNoAgentButton()
    {
        var assets = new[] { TestData.Asset(assetType: "Stock") };

        var cut = Render<AssetTable>(p => p.Add(c => c.Assets, assets));

        Assert.Empty(cut.FindAll("button[aria-label='Lancer un agent']"));
    }

    [Fact]
    public void AssetTable_WithAgentRunnerAndStockRow_ShowsAgentButton()
    {
        Services.AddAssetViewModel(new Mock<IAgentRunner>().Object);
        var assets = new[] { TestData.Asset(assetType: "Stock") };

        var cut = Render<AssetTable>(p => p.Add(c => c.Assets, assets));

        Assert.Single(cut.FindAll("button[aria-label='Lancer un agent']"));
    }

    [Fact]
    public void AssetTable_WithAgentRunnerAndNonStockRow_ShowsNoAgentButton()
    {
        Services.AddAssetViewModel(new Mock<IAgentRunner>().Object);
        var assets = new[] { TestData.Asset(assetType: "ETF_Stocks") };

        var cut = Render<AssetTable>(p => p.Add(c => c.Assets, assets));

        Assert.Empty(cut.FindAll("button[aria-label='Lancer un agent']"));
    }
}

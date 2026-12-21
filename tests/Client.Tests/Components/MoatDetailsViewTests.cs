using Bunit;
using InvestissementsDashboard.Client.Shared;
using InvestissementsDashboard.Client.Tests.Helpers;
using InvestissementsDashboard.Shared.Constants;
using InvestissementsDashboard.Shared.Models.Evaluations;
using MudBlazor.Services;

namespace InvestissementsDashboard.Client.Tests.Components;

public class MoatDetailsViewTests : BunitContext, IAsyncLifetime
{
    public MoatDetailsViewTests()
    {
        Services.AddMudServices(opt => opt.PopoverOptions.CheckForPopoverProvider = false);
        Services.AddLocalizationMock();
        Services.AddFixedTime();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    public Task InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => base.DisposeAsync().AsTask();

    [Fact]
    public void MoatDetailsView_WithDetails_ShowsNineTranslatedCriteriaInGridOrder()
    {
        var cut = Render<MoatDetailsView>(p => p.Add(c => c.Evaluation, TestData.Evaluation()));

        var criteria = cut.FindAll("[data-criterion]");
        Assert.Equal(MoatCriteria.Keys, criteria.Select(c => c.GetAttribute("data-criterion")));
        Assert.Contains(TestData.Translate("Moat_Criterion_pricingPower"), criteria[1].TextContent);
        Assert.Contains("7/10", criteria[0].TextContent);
        Assert.Contains("Commentaire switchingCost", criteria[0].TextContent);
    }

    [Fact]
    public void MoatDetailsView_PartialData_ShowsTheMarker()
    {
        var cut = Render<MoatDetailsView>(p => p.Add(c => c.Evaluation, TestData.Evaluation(details: TestData.MoatDetails(partialData: true))));

        Assert.Equal(MoatCriteria.Keys.Count, cut.FindAll("[data-partial]").Count);
    }

    [Fact]
    public void MoatDetailsView_CompleteData_ShowsNoMarker()
    {
        var cut = Render<MoatDetailsView>(p => p.Add(c => c.Evaluation, TestData.Evaluation()));

        Assert.Empty(cut.FindAll("[data-partial]"));
    }

    [Fact]
    public void MoatDetailsView_WithDetails_ShowsValuationCatalystsCounterThesisAndDecorrelation()
    {
        var cut = Render<MoatDetailsView>(p => p.Add(c => c.Evaluation, TestData.Evaluation(verdict: MoatVerdict.ConditionalGo)));

        Assert.Contains("42.5 EUR", cut.Markup.Replace(',', '.'));
        Assert.Contains("Catalyseur 1", cut.Markup);
        Assert.Contains("Risque 1", cut.Markup);
        Assert.Contains("Faible corrélation.", cut.Markup);
        Assert.Contains(TestData.Translate("Evaluation_Verdict_ConditionalGo"), cut.Markup);
    }

    [Fact]
    public void MoatDetailsView_V2_ShowsTheComponentsOfTheVerdict()
    {
        var cut = Render<MoatDetailsView>(p => p.Add(c => c.Evaluation, TestData.Evaluation().AsV2()));

        var text = cut.Find(".verdict-components").TextContent;
        foreach (var expected in new[] { "80", "60", "55 · phase 2 (hausse)", "66", "15/12/2026" })
            Assert.Contains(expected, text);
    }

    [Fact]
    public void MoatDetailsView_V1_HidesTheComponents()
    {
        var cut = Render<MoatDetailsView>(p => p.Add(c => c.Evaluation, TestData.Evaluation()));

        Assert.Empty(cut.FindAll(".verdict-components"));
    }

    [Fact]
    public void MoatDetailsView_WithoutDetails_ShowsPlaceholder()
    {
        var evaluation = TestData.Evaluation() with { Details = null };

        var cut = Render<MoatDetailsView>(p => p.Add(c => c.Evaluation, evaluation));

        Assert.Contains(TestData.Translate("Evaluation_NoDetails"), cut.Markup);
    }

    [Fact]
    public void MoatDetailsView_WithoutReport_DisablesTheReportTab()
    {
        var cut = Render<MoatDetailsView>(p => p.Add(c => c.Evaluation, TestData.Evaluation(report: null)));

        var reportTab = cut.FindAll(".mud-tab").Single(t => t.TextContent.Contains(TestData.Translate("Evaluation_Tab_Report")));
        Assert.Contains("mud-disabled", reportTab.ClassName);
    }

    [Fact]
    public void MarkdownView_RawHtml_IsEscaped()
    {
        var cut = Render<MarkdownView>(p => p.Add(c => c.Markdown, "**gras** <b onclick=\"x\">brut</b>"));

        Assert.NotNull(cut.Find(".markdown-body strong"));
        Assert.Empty(cut.FindAll(".markdown-body b"));
        Assert.Contains("&lt;b", cut.Markup);
    }
}

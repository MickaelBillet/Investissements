using ApexCharts;
using Bunit;
using InvestissementsDashboard.Client.Model;
using InvestissementsDashboard.Client.Shared.Dialogs;
using InvestissementsDashboard.Client.Tests.Helpers;
using InvestissementsDashboard.Shared.Constants;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

namespace InvestissementsDashboard.Client.Tests.Components;

public class CompareEvaluationsDialogTests : BunitContext, IAsyncLifetime
{
    public CompareEvaluationsDialogTests()
    {
        Services.AddMudServices(opt => opt.PopoverOptions.CheckForPopoverProvider = false);
        Services.AddLocalizationMock();
        Services.AddFixedTime();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    // MudBlazor's dialog services only implement IAsyncDisposable: dispose asynchronously.
    public Task InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => base.DisposeAsync().AsTask();

    private static ComparedEvaluation Compared(string isin, string name, int score, int criterionScore, EvaluationStatus status) =>
        new(TestData.Evaluation(isin: isin, name: name, score: score),
            status,
            MoatCriteria.Keys.Select(k => new CriterionPoint(k, criterionScore)).ToList());

    private async Task<IRenderedComponent<MudDialogProvider>> OpenAsync(params ComparedEvaluation[] evaluations)
    {
        var provider = Render<MudDialogProvider>();
        var dialogs = Services.GetRequiredService<IDialogService>();
        await provider.InvokeAsync(() => dialogs.ShowAsync<CompareEvaluationsDialog>(
            "title", new DialogParameters<CompareEvaluationsDialog> { { x => x.Evaluations, evaluations } }));
        return provider;
    }

    [Fact]
    public async Task CompareEvaluationsDialog_TwoStocks_ShowsOneColumnPerStockAndEveryCriterion()
    {
        var provider = await OpenAsync(
            Compared("XX0000000001", "Alpha Industries", 72, 8, EvaluationStatus.Portfolio),
            Compared("XX0000000002", "Beta Services", 55, 6, EvaluationStatus.Watchlist));

        var headers = provider.FindAll(".compare-table thead th").Select(h => h.TextContent.Trim()).ToList();
        Assert.Equal(["", "Alpha Industries", "Beta Services"], headers);
        Assert.Contains("72/90", provider.Find("tr[data-row='moat']").TextContent);
        Assert.Contains("Watchlist", provider.Find("tr[data-row='status']").TextContent);
        foreach (var key in MoatCriteria.Keys)
            Assert.NotNull(provider.Find($"tr[data-row='{key}']"));
        var roe = provider.FindAll($"tr[data-row='{MoatCriteria.Roe15}'] td").Select(td => td.TextContent.Trim()).ToList();
        Assert.Equal(["8", "6"], roe.Skip(1));
    }

    [Fact]
    public async Task CompareEvaluationsDialog_TwoStocks_ShowsTheComponentsOfEach()
    {
        var beta = Compared("XX0000000002", "Beta Services", 55, 6, EvaluationStatus.None);
        var provider = await OpenAsync(
            Compared("XX0000000001", "Alpha Industries", 72, 8, EvaluationStatus.None),
            beta with { Evaluation = beta.Evaluation with { Quality = 61, VerdictScore = 59 } });

        string[] Cells(string row) => provider.FindAll($"tr[data-row='{row}'] td").Skip(1).Select(td => td.TextContent.Trim()).ToArray();

        Assert.Equal(["80", "61"], Cells("quality"));
        Assert.Equal(["60", "60"], Cells("price"));
        Assert.Equal(["55", "55"], Cells("trend"));
        Assert.Equal(["66", "59"], Cells("score"));
        Assert.Equal(["15/12/2026", "15/12/2026"], Cells("chartDate"));
    }

    [Fact]
    public async Task CompareEvaluationsDialog_Rendered_ContainsTheRadar()
    {
        var provider = await OpenAsync(
            Compared("XX0000000001", "Alpha Industries", 72, 8, EvaluationStatus.None),
            Compared("XX0000000002", "Beta Services", 55, 6, EvaluationStatus.None));

        Assert.NotNull(provider.Find(".compare-radar"));
    }

    [Fact]
    public async Task CompareEvaluationsDialog_Rendered_RadarIsTallEnoughToRead()
    {
        var provider = await OpenAsync(
            Compared("XX0000000001", "Alpha Industries", 72, 8, EvaluationStatus.None),
            Compared("XX0000000002", "Beta Services", 55, 6, EvaluationStatus.None));

        var chart = provider.FindComponent<ApexChart<CriterionPoint>>();
        Assert.True(int.Parse(chart.Instance.Height!.ToString()!) >= 500);
    }
}

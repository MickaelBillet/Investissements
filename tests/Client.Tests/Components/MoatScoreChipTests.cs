using Bunit;
using InvestissementsDashboard.Client.Shared;
using InvestissementsDashboard.Client.Tests.Helpers;
using MudBlazor.Services;

namespace InvestissementsDashboard.Client.Tests.Components;

public class MoatScoreChipTests : BunitContext, IAsyncLifetime
{
    public MoatScoreChipTests()
    {
        Services.AddMudServices(opt => opt.PopoverOptions.CheckForPopoverProvider = false);
        Services.AddLocalizationMock();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    public Task InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => base.DisposeAsync().AsTask();

    [Fact]
    public void MoatScoreChip_WithoutPreviousScore_ShowsScoreWithoutTrend()
    {
        var cut = Render<MoatScoreChip>(p => p.Add(c => c.Score, 70).Add(c => c.ScoreMax, 90));

        Assert.Contains("70/90", cut.Markup);
        Assert.Empty(cut.FindAll("[data-trend]"));
        Assert.Contains("mud-chip-color-success", cut.Markup);
    }

    [Theory]
    [InlineData(60, "up")]
    [InlineData(80, "down")]
    public void MoatScoreChip_WithPreviousScore_ShowsTrend(int previous, string trend)
    {
        var cut = Render<MoatScoreChip>(p => p.Add(c => c.Score, 70).Add(c => c.PreviousScore, previous)
            .Add(c => c.PreviousEvaluationDate, new DateOnly(2026, 3, 15)));

        Assert.Equal(trend, cut.Find("[data-trend]").GetAttribute("data-trend"));
    }

    [Fact]
    public void MoatScoreChip_SamePreviousScore_ShowsNoTrend()
    {
        var cut = Render<MoatScoreChip>(p => p.Add(c => c.Score, 70).Add(c => c.PreviousScore, 70));

        Assert.Empty(cut.FindAll("[data-trend]"));
    }

    [Fact]
    public void MoatScoreChip_LowScore_UsesErrorColor()
    {
        var cut = Render<MoatScoreChip>(p => p.Add(c => c.Score, 40));

        Assert.Contains("mud-chip-color-error", cut.Markup);
    }

    [Fact]
    public void MoatScoreChip_WithHandler_InvokesItOnClick()
    {
        var clicked = false;
        var cut = Render<MoatScoreChip>(p => p.Add(c => c.Score, 70).Add(c => c.OnClick, () => clicked = true));

        cut.Find(".mud-chip").Click();

        Assert.True(clicked);
    }
}

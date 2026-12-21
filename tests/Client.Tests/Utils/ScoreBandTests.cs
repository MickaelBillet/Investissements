using InvestissementsDashboard.Client.Model;
using InvestissementsDashboard.Client.Tests.Helpers;
using InvestissementsDashboard.Client.Utils;
using InvestissementsDashboard.Shared.Models.Evaluations;
using MudBlazor;

namespace InvestissementsDashboard.Client.Tests.Utils;

public class ScoreBandTests
{
    [Theory]
    [InlineData(90, Color.Success)]
    [InlineData(64, Color.Success)]
    [InlineData(63, Color.Warning)]
    [InlineData(50, Color.Warning)]
    [InlineData(49, Color.Error)]
    [InlineData(0, Color.Error)]
    public void ColorFor_Score_ReturnsBandColor(int score, Color expected)
        => Assert.Equal(expected, ScoreBand.ColorFor(score));

    [Theory]
    [InlineData(MoatVerdict.BuyAdvised, Color.Success)]
    [InlineData(MoatVerdict.BuyPossible, Color.Info)]
    [InlineData(MoatVerdict.Watch, Color.Warning)]
    [InlineData(MoatVerdict.Avoid, Color.Error)]
    [InlineData(MoatVerdict.Go, Color.Default)]
    [InlineData(MoatVerdict.ConditionalGo, Color.Default)]
    [InlineData(MoatVerdict.Neutral, Color.Default)]
    [InlineData(MoatVerdict.NoGo, Color.Default)]
    public void ColorFor_Verdict_ReturnsVerdictColor(MoatVerdict verdict, Color expected)
        => Assert.Equal(expected, ScoreBand.ColorFor(verdict));

    [Theory]
    [InlineData(8, Color.Success)]  // 72/90
    [InlineData(6, Color.Warning)]  // 54/90
    [InlineData(5, Color.Error)]    // 45/90
    public void ColorForCriterion_Score_MapsOnTotalBands(int score, Color expected)
        => Assert.Equal(expected, ScoreBand.ColorForCriterion(score));

    [Theory]
    [InlineData(true, true, EvaluationStatus.Portfolio)]
    [InlineData(true, false, EvaluationStatus.Portfolio)]
    [InlineData(false, true, EvaluationStatus.Watchlist)]
    [InlineData(false, false, EvaluationStatus.None)]
    public void StatusOf_Flags_PortfolioTakesPrecedence(bool inPortfolio, bool inWatchlist, EvaluationStatus expected)
        => Assert.Equal(expected, ScoreBand.StatusOf(TestData.EvaluationRow(inPortfolio: inPortfolio, inWatchlist: inWatchlist)));

    [Fact]
    public void VerdictKey_EveryVerdict_HasATranslation()
    {
        foreach (var verdict in Enum.GetValues<MoatVerdict>())
            Assert.NotEqual(ScoreBand.VerdictKey(verdict), TestData.Translate(ScoreBand.VerdictKey(verdict)));
    }

    [Fact]
    public void StatusKey_EveryStatus_HasATranslation()
    {
        foreach (var status in Enum.GetValues<EvaluationStatus>())
            Assert.NotEqual(ScoreBand.StatusKey(status), TestData.Translate(ScoreBand.StatusKey(status)));
    }

    [Fact]
    public void EnvelopeKey_EveryEnvelope_HasATranslation()
    {
        foreach (var envelope in Enum.GetValues<Envelope>())
            Assert.NotEqual(ScoreBand.EnvelopeKey(envelope), TestData.Translate(ScoreBand.EnvelopeKey(envelope)));
        Assert.Equal("Assurance vie", TestData.Translate(ScoreBand.EnvelopeKey(Envelope.LifeInsurance)));
    }
}

using InvestissementsDashboard.Shared.Constants;
using InvestissementsDashboard.Shared.Models.Evaluations;
using Xunit;

namespace InvestissementsDashboard.Api.Tests.Validation;

public class VerdictMethodTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(46, 51)]
    [InlineData(64, 71)]
    [InlineData(72, 80)]
    [InlineData(90, 100)]
    public void ComputeQuality_MoatScore_IsBroughtTo100(int moatScore, int expected)
        => Assert.Equal(expected, VerdictMethod.ComputeQuality(moatScore));

    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(100, 100, 100, 100)]
    [InlineData(80, 60, 60, 67)]
    [InlineData(50, 0, 0, 18)]  // 17.5 rounds up
    [InlineData(70, 0, 0, 25)]  // 24.5 rounds up, where banker's rounding gives 24
    public void ComputeScore_Components_AreWeightedAndRounded(int quality, int price, int trend, int expected)
        => Assert.Equal(expected, VerdictMethod.ComputeScore(quality, price, trend));

    [Theory]
    [InlineData(100, MoatVerdict.BuyAdvised)]
    [InlineData(75, MoatVerdict.BuyAdvised)]
    [InlineData(74, MoatVerdict.BuyPossible)]
    [InlineData(60, MoatVerdict.BuyPossible)]
    [InlineData(59, MoatVerdict.Watch)]
    [InlineData(45, MoatVerdict.Watch)]
    [InlineData(44, MoatVerdict.Avoid)]
    [InlineData(0, MoatVerdict.Avoid)]
    public void ExpectedVerdict_OutsidePhase4_FollowsTheScore(int verdictScore, MoatVerdict expected)
    {
        foreach (var phase in new[] { 1, 2, 3 })
            Assert.Equal(expected, VerdictMethod.ExpectedVerdict(verdictScore, phase));
        Assert.Equal(MoatVerdict.Avoid, VerdictMethod.ExpectedVerdict(verdictScore, 4));
    }

    [Theory]
    [InlineData("2026-12-21", false)]
    [InlineData("2026-12-07", false)]  // 14 days
    [InlineData("2026-12-06", true)]   // 15 days
    public void IsChartStale_Age_IsStaleBeyondFourteenDays(string chartDate, bool expected)
        => Assert.Equal(expected, VerdictMethod.IsChartStale(DateOnly.Parse(chartDate), new DateOnly(2026, 12, 21)));
}

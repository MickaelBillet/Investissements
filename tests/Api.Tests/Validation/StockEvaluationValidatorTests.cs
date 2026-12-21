using InvestissementsDashboard.Api.Validation;
using InvestissementsDashboard.Shared.Constants;
using InvestissementsDashboard.Shared.Models.Evaluations;
using Xunit;

namespace InvestissementsDashboard.Api.Tests.Validation;

public class StockEvaluationValidatorTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    internal static StockEvaluationInput ValidInput(
        string? isin = "GB00BD3VFW73",
        int? score = 46,
        int? scoreMax = null,
        string? type = "Moat",
        string? evaluationDate = null,
        Dictionary<string, MoatCriterionInput?>? criteria = null,
        string? report = "# Rapport",
        string? summary = "Bonne entreprise, trop chère.",
        string? envelope = "CTO")
    {
        // P, T and the phase are fixed; the rest follows from the moat score so that any score gives a valid input.
        var quality      = VerdictMethod.ComputeQuality(Math.Clamp(score ?? 46, 0, MoatCriteria.ScoreMax));
        var verdictScore = VerdictMethod.ComputeScore(quality, 40, 50);
        return new(
            Isin: isin, Ticker: " CTEC ", Name: " Convatec Group plc ", Country: "Royaume-Uni", Sector: "Healthcare",
            CapSize: "large", Envelope: envelope, Type: type, EvaluationDate: evaluationDate,
            Score: score, ScoreMax: scoreMax, Verdict: VerdictMethod.ExpectedVerdict(verdictScore, 2).ToString(), EntryPrice: 215m, Currency: "GBX", Summary: summary,
            Details: new MoatDetailsInput(
                Criteria: criteria ?? AllCriteria(5),
                Decorrelation: "Faible corrélation",
                Valuation: new MoatValuation(278m, 19m, 12m, 215m),
                Catalysts: ["Lancement produit"],
                CounterThesis: ["Concurrence"],
                ReportMarkdown: report),
            Quality: quality, Price: 40, Trend: 50, TrendPhase: 2, VerdictScore: verdictScore,
            ChartDate: "2026-12-10", MethodVersion: "v2");
    }

    internal static Dictionary<string, MoatCriterionInput?> AllCriteria(int score)
        => MoatCriteria.Keys.ToDictionary(k => k, _ => (MoatCriterionInput?)new MoatCriterionInput(score, "ok", false));

    private static StockEvaluationValidationException Refused(StockEvaluationInput input)
        => Assert.Throws<StockEvaluationValidationException>(() => StockEvaluationValidator.Validate(input, "id", Today));

    // --- ISIN ---

    [Theory]
    [InlineData("GB00BD3VFW73")]
    [InlineData("AT0000609607")]
    [InlineData("FR0000121667")]
    [InlineData("US0378331005")]
    [InlineData("NL0010273215")]
    public void IsValidIsin_RealIsin_ReturnsTrue(string isin)
        => Assert.True(StockEvaluationValidator.IsValidIsin(isin));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("GB00BD3VFW7")]    // 11 characters
    [InlineData("GB00BD3VFW734")]  // 13 characters
    [InlineData("GB00BD3VFW74")]   // wrong check digit
    [InlineData("1B00BD3VFW73")]   // country prefix not letters
    [InlineData("gb00bd3vfw73")]   // not normalised
    [InlineData("GB00BD3VFW7X")]   // check character not a digit
    [InlineData("GB00BD3VF-73")]   // not alphanumeric
    public void IsValidIsin_InvalidIsin_ReturnsFalse(string? isin)
        => Assert.False(StockEvaluationValidator.IsValidIsin(isin));

    [Fact]
    public void NormalizeIsin_LowerCaseWithSpaces_ReturnsUpperTrimmed()
        => Assert.Equal("GB00BD3VFW73", StockEvaluationValidator.NormalizeIsin(" gb00bd3vfw73 "));

    // --- Valid input ---

    [Fact]
    public void Validate_ValidInput_ReturnsNormalisedEvaluation()
    {
        var evaluation = StockEvaluationValidator.Validate(ValidInput(isin: " gb00bd3vfw73 "), "id-1", Today);

        Assert.Equal("id-1", evaluation.EvaluationId);
        Assert.Equal("GB00BD3VFW73", evaluation.Isin);
        Assert.Equal("CTEC", evaluation.Ticker);
        Assert.Equal("Convatec Group plc", evaluation.Name);
        Assert.Equal(CapSize.Large, evaluation.CapSize);
        Assert.Equal(Envelope.CTO, evaluation.Envelope);
        Assert.Equal(EvaluationType.Moat, evaluation.Type);
        Assert.Equal(MoatVerdict.Watch, evaluation.Verdict);
        Assert.Equal(90, evaluation.ScoreMax);
        Assert.False(evaluation.IsArchived);
        Assert.Equal(9, evaluation.Details!.Criteria.Count);
        Assert.Equal("# Rapport", evaluation.ReportMarkdown);
    }

    [Fact]
    public void Validate_WithoutDate_UsesToday()
        => Assert.Equal(Today, StockEvaluationValidator.Validate(ValidInput(), "id", Today).EvaluationDate);

    [Fact]
    public void Validate_WithPastDate_KeepsIt()
        => Assert.Equal(new DateOnly(2025, 3, 1),
            StockEvaluationValidator.Validate(ValidInput(evaluationDate: "2025-03-01"), "id", Today).EvaluationDate);

    [Fact]
    public void Validate_WithEmptyReport_StoresNoReport()
        => Assert.Null(StockEvaluationValidator.Validate(ValidInput(report: "  "), "id", Today).ReportMarkdown);

    [Theory]
    [InlineData(0)]
    [InlineData(90)]
    public void Validate_ScoreAtBounds_IsAccepted(int score)
        => Assert.Equal(score, StockEvaluationValidator.Validate(ValidInput(score: score), "id", Today).Score);

    [Fact]
    public void Validate_V2Fields_AreKept()
    {
        var evaluation = StockEvaluationValidator.Validate(ValidInput(), "id", Today);

        Assert.Equal(51, evaluation.Quality);
        Assert.Equal(40, evaluation.Price);
        Assert.Equal(50, evaluation.Trend);
        Assert.Equal(2, evaluation.TrendPhase);
        Assert.Equal(47, evaluation.VerdictScore);
        Assert.Equal(new DateOnly(2026, 12, 10), evaluation.ChartDate);
        Assert.Equal("v2", evaluation.MethodVersion);
    }

    // Q = 80 for a moat score of 72/90, P = 60, T = 60: 28 + 21 + 18 = 67.
    private static StockEvaluationInput Conclusion(int verdictScore = 67, string verdict = "BuyPossible", int phase = 2, int quality = 80, int trend = 60)
        => ValidInput(score: 72) with
        {
            Quality = quality, Price = 60, Trend = trend, TrendPhase = phase, VerdictScore = verdictScore, Verdict = verdict
        };

    // The trend is chosen so that the formula gives the verdict score: 0.35 x 80 + 0.35 x P + 0.30 x T.
    [Theory]
    [InlineData(100, 40, 75, "BuyAdvised")]
    [InlineData(100, 37, 74, "BuyPossible")]
    [InlineData(60, 37, 60, "BuyPossible")]
    [InlineData(60, 33, 59, "Watch")]
    [InlineData(20, 33, 45, "Watch")]
    [InlineData(20, 30, 44, "Avoid")]
    [InlineData(20, 30, 44, "avoid")]
    public void Validate_VerdictMatchingItsScore_IsAccepted(int price, int trend, int verdictScore, string verdict)
    {
        var input = Conclusion(verdictScore, verdict, trend: trend) with { Price = price };

        Assert.Equal(verdict, StockEvaluationValidator.Validate(input, "id", Today).Verdict.ToString(), ignoreCase: true);
    }

    [Fact]
    public void Validate_Phase4WithAHighScore_AcceptsAvoidOnly()
    {
        Assert.Equal(MoatVerdict.Avoid, StockEvaluationValidator.Validate(Conclusion(verdict: "Avoid", phase: 4), "id", Today).Verdict);
        Assert.Contains("phase 4", Assert.Single(Refused(Conclusion(phase: 4)).Errors));
    }

    [Theory]
    [InlineData(66)]
    [InlineData(68)]
    public void Validate_VerdictScoreOnePointOff_KeepsTheComputedOne(int verdictScore)
        => Assert.Equal(67, StockEvaluationValidator.Validate(Conclusion(verdictScore), "id", Today).VerdictScore);

    [Fact]
    public void Validate_VerdictFollowingARoundingGap_IsRefused()
    {
        // The formula gives 74: 75 is within the tolerance, but the dashboard will show 74, which is not BuyAdvised.
        var input = Conclusion(75, "BuyAdvised", trend: 37) with { Price = 100 };

        Assert.Contains("« BuyPossible » attendu", Assert.Single(Refused(input).Errors));
    }

    [Theory]
    [InlineData(79, 67)]
    [InlineData(81, 67)]
    public void Validate_QualityOnePointOff_IsAccepted(int quality, int verdictScore)
        => Assert.Equal(quality, StockEvaluationValidator.Validate(Conclusion(verdictScore, quality: quality), "id", Today).Quality);

    // --- Refusals ---

    [Theory]
    [InlineData(65)]
    [InlineData(69)]
    public void Validate_VerdictScoreTwoPointsOff_IsRefusedGivingTheExpectedValue(int verdictScore)
        => Assert.Contains("attendu 67", Assert.Single(Refused(Conclusion(verdictScore)).Errors));

    [Theory]
    [InlineData(78, 66)]
    [InlineData(82, 68)]
    public void Validate_QualityTwoPointsOff_IsRefusedGivingTheExpectedValue(int quality, int verdictScore)
        => Assert.Contains("attendu 80", Assert.Single(Refused(Conclusion(verdictScore, quality: quality)).Errors));

    [Theory]
    [InlineData("BuyAdvised")]
    [InlineData("Watch")]
    [InlineData("Avoid")]
    public void Validate_VerdictNotMatchingItsScore_IsRefusedNamingTheExpectedOne(string verdict)
        => Assert.Contains("« BuyPossible » attendu", Assert.Single(Refused(Conclusion(verdict: verdict)).Errors));

    [Theory]
    [InlineData("Go")]
    [InlineData("ConditionalGo")]
    [InlineData("Neutral")]
    [InlineData("NoGo")]
    [InlineData("Maybe")]
    [InlineData(null)]
    public void Validate_VerdictOutsideV2_ReportsOnlyTheVerdict(string? verdict)
        => Assert.Contains("« verdict »", Assert.Single(Refused(ValidInput() with { Verdict = verdict }).Errors));

    [Theory]
    [InlineData(50)]
    [InlineData(-20)]
    [InlineData(120)]
    [InlineData(null)]
    public void Validate_PriceOutsideTheSteps_ReportsOnlyThePrice(int? price)
        => Assert.Contains("« price »", Assert.Single(Refused(Conclusion() with { Price = price }).Errors));

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(null)]
    public void Validate_UnknownTrendPhase_ReportsOnlyThePhase(int? phase)
        => Assert.Contains("« trendPhase »", Assert.Single(Refused(Conclusion() with { TrendPhase = phase }).Errors));

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    [InlineData(null)]
    public void Validate_ComponentOutOfBounds_ReportsEachOnce(int? value)
    {
        Assert.Contains("« quality »", Assert.Single(Refused(Conclusion() with { Quality = value }).Errors));
        Assert.Contains("« trend »", Assert.Single(Refused(Conclusion() with { Trend = value }).Errors));
        Assert.Contains("« verdictScore »", Assert.Single(Refused(Conclusion() with { VerdictScore = value }).Errors));
    }

    [Theory]
    [InlineData(null, "obligatoire")]
    [InlineData(" ", "obligatoire")]
    [InlineData("10/12/2026", "yyyy-MM-dd")]
    [InlineData("2026-12-15", "futur")]
    public void Validate_UnusableChartDate_IsRefused(string? chartDate, string reason)
    {
        var error = Assert.Single(Refused(ValidInput() with { ChartDate = chartDate }).Errors);

        Assert.Contains("« chartDate »", error);
        Assert.Contains(reason, error);
    }

    [Theory]
    [InlineData("v1")]
    [InlineData("v3")]
    [InlineData(null)]
    public void Validate_MethodOtherThanV2_IsRefused(string? version)
        => Assert.Contains("« methodVersion »", Assert.Single(Refused(ValidInput() with { MethodVersion = version }).Errors));

    [Fact]
    public void Validate_FormerV1Call_ListsEveryMissingField()
    {
        var errors = Refused(ValidInput() with
        {
            Verdict = "Go", Quality = null, Price = null, Trend = null, TrendPhase = null, VerdictScore = null,
            ChartDate = null, MethodVersion = null
        }).Errors;

        Assert.Equal(8, errors.Count);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(-1)]
    public void Validate_UnusableScore_ReportsOnlyTheScore(int? score)
        => Assert.Single(Refused(ValidInput() with { Score = score }).Errors);

    [Fact]
    public void Validate_InvalidIsin_IsRefusedWithExplicitMessage()
        => Assert.Contains(Refused(ValidInput(isin: "GB00BD3VFW74")).Errors, e => e.Contains("ISIN") && e.Contains("Luhn"));

    [Theory]
    [InlineData(-1)]
    [InlineData(91)]
    public void Validate_ScoreOutOfBounds_IsRefused(int score)
        => Assert.Contains(Refused(ValidInput(score: score)).Errors, e => e.Contains("hors bornes"));

    [Fact]
    public void Validate_MissingScore_IsRefused()
        => Assert.Contains(Refused(ValidInput(score: null)).Errors, e => e.Contains("« score »"));

    [Fact]
    public void Validate_ScoreMaxOtherThan90_IsRefused()
        => Assert.Contains(Refused(ValidInput(scoreMax: 100)).Errors, e => e.Contains("scoreMax"));

    [Theory]
    [InlineData("StressTest")]
    [InlineData("0")]
    [InlineData(null)]
    public void Validate_TypeOtherThanMoat_IsRefused(string? type)
        => Assert.Contains(Refused(ValidInput(type: type)).Errors, e => e.Contains("« type »") && e.Contains("Moat"));

    [Theory]
    [InlineData("1")]
    [InlineData("Watch, Avoid")]
    public void Validate_UnknownVerdict_IsRefused(string verdict)
        => Assert.Contains(Refused(ValidInput() with { Verdict = verdict }).Errors, e => e.Contains("« verdict »"));

    [Theory]
    [InlineData("12/12/2026")]
    [InlineData("2026-13-01")]
    public void Validate_BadDateFormat_IsRefused(string date)
        => Assert.Contains(Refused(ValidInput(evaluationDate: date)).Errors, e => e.Contains("yyyy-MM-dd"));

    [Fact]
    public void Validate_FutureDate_IsRefused()
        => Assert.Contains(Refused(ValidInput(evaluationDate: "2026-12-15")).Errors, e => e.Contains("futur"));

    [Fact]
    public void Validate_MissingCriterion_IsRefusedNamingIt()
    {
        var criteria = AllCriteria(5);
        criteria.Remove(MoatCriteria.Roe15);

        Assert.Contains(Refused(ValidInput(criteria: criteria)).Errors, e => e.Contains("manquants") && e.Contains("roe15"));
    }

    [Fact]
    public void Validate_UnknownCriterion_IsRefusedNamingIt()
    {
        var criteria = AllCriteria(5);
        criteria["dividendGrowth"] = new MoatCriterionInput(5, "", false);

        Assert.Contains(Refused(ValidInput(criteria: criteria)).Errors, e => e.Contains("inconnus") && e.Contains("dividendGrowth"));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(11)]
    public void Validate_CriterionOutOfBounds_IsRefused(int score)
    {
        var criteria = AllCriteria(5);
        criteria[MoatCriteria.PricingPower] = new MoatCriterionInput(score, "", false);

        Assert.Contains(Refused(ValidInput(criteria: criteria)).Errors, e => e.Contains("pricingPower") && e.Contains("entre 0 et 10"));
    }

    [Fact]
    public void Validate_CriterionWithoutScore_IsRefused()
    {
        var criteria = AllCriteria(5);
        criteria[MoatCriteria.Competition] = new MoatCriterionInput(null, "", false);

        Assert.Contains(Refused(ValidInput(criteria: criteria)).Errors, e => e.Contains("competition") && e.Contains("pas de note"));
    }

    [Fact]
    public void Validate_WithoutDetails_IsRefused()
        => Assert.Contains(Refused(ValidInput() with { Details = null }).Errors, e => e.Contains("details.criteria"));

    [Fact]
    public void Validate_ReportLongerThanACell_IsRefusedWithItsLength()
    {
        var report = new string('x', StockEvaluationValidator.MaxCellLength + 1);

        Assert.Contains(Refused(ValidInput(report: report)).Errors, e => e.Contains("reportMarkdown") && e.Contains("50001"));
    }

    [Fact]
    public void Validate_ReportOfExactlyACell_IsAccepted()
    {
        var report = new string('x', StockEvaluationValidator.MaxCellLength);

        Assert.Equal(report, StockEvaluationValidator.Validate(ValidInput(report: report), "id", Today).ReportMarkdown);
    }

    [Fact]
    public void Validate_DetailsLongerThanACell_IsRefused()
    {
        var criteria = AllCriteria(5);
        criteria[MoatCriteria.Roe15] = new MoatCriterionInput(5, new string('c', StockEvaluationValidator.MaxCellLength), false);

        Assert.Contains(Refused(ValidInput(criteria: criteria)).Errors, e => e.Contains("details (hors reportMarkdown)"));
    }

    [Fact]
    public void Validate_MissingSummaryAndName_ListsBothProblems()
    {
        var errors = Refused(ValidInput(summary: " ") with { Name = null }).Errors;

        Assert.Contains(errors, e => e.Contains("« name »"));
        Assert.Contains(errors, e => e.Contains("« summary »"));
    }

    [Theory]
    [InlineData("PEA", Envelope.PEA)]
    [InlineData("cto", Envelope.CTO)]
    [InlineData("LifeInsurance", Envelope.LifeInsurance)]
    public void Validate_KnownEnvelope_IsAccepted(string envelope, Envelope expected)
        => Assert.Equal(expected, StockEvaluationValidator.Validate(ValidInput(envelope: envelope), "id", Today).Envelope);
}

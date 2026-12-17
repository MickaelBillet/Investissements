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
        string? verdict = "NoGo",
        string? evaluationDate = null,
        Dictionary<string, MoatCriterionInput?>? criteria = null,
        string? report = "# Rapport",
        string? summary = "Bonne entreprise, trop chère.",
        string? envelope = "CTO")
        => new(
            Isin: isin, Ticker: " CTEC ", Name: " Convatec Group plc ", Country: "Royaume-Uni", Sector: "Healthcare",
            CapSize: "large", Envelope: envelope, Type: type, EvaluationDate: evaluationDate,
            Score: score, ScoreMax: scoreMax, Verdict: verdict, EntryPrice: 215m, Currency: "GBX", Summary: summary,
            Details: new MoatDetailsInput(
                Criteria: criteria ?? AllCriteria(5),
                Decorrelation: "Faible corrélation",
                Valuation: new MoatValuation(278m, 19m, 12m, 215m),
                Catalysts: ["Lancement produit"],
                CounterThesis: ["Concurrence"],
                ReportMarkdown: report));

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
        Assert.Equal(MoatVerdict.NoGo, evaluation.Verdict);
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

    [Theory]
    [InlineData("Go", 64, MoatVerdict.Go)]
    [InlineData("ConditionalGo", 63, MoatVerdict.ConditionalGo)]
    [InlineData("ConditionalGo", 70, MoatVerdict.ConditionalGo)]
    [InlineData("Neutral", 63, MoatVerdict.Neutral)]
    [InlineData("neutral", 70, MoatVerdict.Neutral)]
    [InlineData("NoGo", 63, MoatVerdict.NoGo)]
    [InlineData("NoGo", 70, MoatVerdict.NoGo)]
    public void Validate_VerdictAllowedForScore_IsAccepted(string verdict, int score, MoatVerdict expected)
        => Assert.Equal(expected, StockEvaluationValidator.Validate(ValidInput(verdict: verdict, score: score), "id", Today).Verdict);

    // --- Refusals ---

    [Fact]
    public void Validate_GoBelowThreshold_IsRefused()
        => Assert.Contains("au moins 64", Assert.Single(Refused(ValidInput(verdict: "Go", score: 63)).Errors));

    [Fact]
    public void Validate_UnknownVerdictWithLowScore_ReportsOnlyTheVerdict()
        => Assert.Contains("« verdict »", Assert.Single(Refused(ValidInput(verdict: "Maybe", score: 30)).Errors));

    [Theory]
    [InlineData(null)]
    [InlineData(-1)]
    public void Validate_GoWithUnusableScore_ReportsOnlyTheScore(int? score)
        => Assert.DoesNotContain("au moins 64", Assert.Single(Refused(ValidInput(verdict: "Go", score: score)).Errors));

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
    [InlineData("Maybe")]
    [InlineData("1")]
    [InlineData("Go, NoGo")]
    public void Validate_UnknownVerdict_IsRefused(string verdict)
        => Assert.Contains(Refused(ValidInput(verdict: verdict)).Errors, e => e.Contains("« verdict »"));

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

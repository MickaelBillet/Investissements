using System.Globalization;
using InvestissementsDashboard.Api.Mappers;
using InvestissementsDashboard.Shared.Constants;
using InvestissementsDashboard.Shared.Models.Evaluations;

namespace InvestissementsDashboard.Api.Validation;

/// <summary>
/// Checks an evaluation sent by an MCP client before it is written, and collects every problem at once so the client
/// can fix them in a single retry.
/// </summary>
internal static class StockEvaluationValidator
{
    /// <summary>Most characters a Google Sheets cell accepts.</summary>
    public const int MaxCellLength = 50_000;

    private const string DateFormat = "yyyy-MM-dd";

    /// <summary>
    /// 12 characters: 2-letter country prefix, 9 alphanumeric characters, 1 check digit (Luhn over the digits obtained
    /// by replacing each letter with its value, A = 10 … Z = 35).
    /// </summary>
    public static bool IsValidIsin(string? isin)
    {
        if (isin is null || isin.Length != 12)
            return false;
        if (!char.IsAsciiLetterUpper(isin[0]) || !char.IsAsciiLetterUpper(isin[1]))
            return false;
        if (!isin.Take(11).All(c => char.IsAsciiDigit(c) || char.IsAsciiLetterUpper(c)) || !char.IsAsciiDigit(isin[11]))
            return false;

        var digits = string.Concat(isin.Select(c => char.IsAsciiDigit(c) ? c.ToString() : (c - 'A' + 10).ToString(CultureInfo.InvariantCulture)));

        // Luhn: from the rightmost digit (the check digit), double every second digit.
        var sum = 0;
        for (var i = 0; i < digits.Length; i++)
        {
            var digit = digits[digits.Length - 1 - i] - '0';
            if (i % 2 == 1)
            {
                digit *= 2;
                if (digit > 9) digit -= 9;
            }
            sum += digit;
        }
        return sum % 10 == 0;
    }

    /// <summary>Normalises an ISIN as typed by a person or a model (spaces, lower case).</summary>
    public static string NormalizeIsin(string? isin) => (isin ?? "").Trim().ToUpperInvariant();

    /// <summary>
    /// Builds the evaluation to store, or throws <see cref="StockEvaluationValidationException"/> listing every problem.
    /// </summary>
    public static StockEvaluation Validate(StockEvaluationInput input, string evaluationId, DateOnly today)
    {
        var errors = new List<string>();

        var isin = NormalizeIsin(input.Isin);
        if (!IsValidIsin(isin))
            errors.Add($"ISIN « {input.Isin} » invalide : 12 caractères attendus (préfixe pays de 2 lettres, 9 caractères alphanumériques, chiffre de contrôle Luhn correct).");

        var name = input.Name?.Trim() ?? "";
        if (name.Length == 0)
            errors.Add("Le champ « name » est obligatoire.");

        var summary = input.Summary?.Trim() ?? "";
        if (summary.Length == 0)
            errors.Add("Le champ « summary » (synthèse de 2-3 lignes) est obligatoire.");

        var type      = ParseEnum<EvaluationType>(input.Type, "type", errors);
        var capSize   = ParseEnum<CapSize>(input.CapSize, "capSize", errors);
        var envelope  = ParseEnum<Envelope>(input.Envelope, "envelope", errors);

        // An unreadable verdict falls back to Go, the enum's default: it must not also be reported as below the threshold.
        var errorsBeforeVerdict = errors.Count;
        var verdict             = ParseEnum<MoatVerdict>(input.Verdict, "verdict", errors);
        var isVerdictReadable   = errors.Count == errorsBeforeVerdict;

        var date = today;
        if (!string.IsNullOrWhiteSpace(input.EvaluationDate))
        {
            if (!DateOnly.TryParseExact(input.EvaluationDate.Trim(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
                errors.Add($"Date « {input.EvaluationDate} » invalide : format attendu {DateFormat}.");
            else if (date > today)
                errors.Add($"La date d'évaluation {input.EvaluationDate} est dans le futur.");
        }

        // v1 only knows the moat grid, scored out of 90: the ranking colours and the GO threshold assume it.
        var scoreMax = input.ScoreMax ?? MoatCriteria.ScoreMax;
        if (scoreMax != MoatCriteria.ScoreMax)
            errors.Add($"« scoreMax » vaut {scoreMax} : la grille moat est notée sur {MoatCriteria.ScoreMax}.");
        if (input.Score is not { } score)
        {
            errors.Add("Le champ « score » est obligatoire.");
            score = 0;
        }
        else if (score < 0 || score > scoreMax)
            errors.Add($"Score {score} hors bornes : attendu entre 0 et {scoreMax}.");
        else if (isVerdictReadable && verdict == MoatVerdict.Go && score < MoatCriteria.GoThreshold)
            errors.Add($"Le verdict « {MoatVerdict.Go} » demande un score d'au moins {MoatCriteria.GoThreshold} : il est de {score}.");

        if (input.EntryPrice is < 0)
            errors.Add("« entryPrice » ne peut pas être négatif.");

        var details = ValidateDetails(input.Details, errors);
        var report  = string.IsNullOrWhiteSpace(input.Details?.ReportMarkdown) ? null : input.Details.ReportMarkdown;

        CheckLength(report, "details.reportMarkdown", errors);
        CheckLength(summary, "summary", errors);
        if (details is not null)
            CheckLength(SheetMappers.SerializeMoatDetails(details), "details (hors reportMarkdown)", errors);

        if (errors.Count > 0)
            throw new StockEvaluationValidationException(errors);

        return new StockEvaluation(
            EvaluationId  : evaluationId,
            Isin          : isin,
            Ticker        : input.Ticker?.Trim() ?? "",
            Name          : name,
            Country       : input.Country?.Trim() ?? "",
            Sector        : input.Sector?.Trim() ?? "",
            CapSize       : capSize,
            Envelope      : envelope,
            Type          : type,
            EvaluationDate: date,
            Score         : score,
            ScoreMax      : scoreMax,
            Verdict       : verdict,
            EntryPrice    : input.EntryPrice,
            Currency      : string.IsNullOrWhiteSpace(input.Currency) ? null : input.Currency.Trim(),
            Summary       : summary,
            IsArchived    : false,
            Details       : details,
            ReportMarkdown: report);
    }

    private static MoatDetails? ValidateDetails(MoatDetailsInput? input, List<string> errors)
    {
        if (input?.Criteria is null)
        {
            errors.Add($"« details.criteria » est obligatoire, avec les {MoatCriteria.Keys.Count} critères : {string.Join(", ", MoatCriteria.Keys)}.");
            return null;
        }

        var missing = MoatCriteria.Keys.Where(k => !input.Criteria.ContainsKey(k)).ToList();
        if (missing.Count > 0)
            errors.Add($"Critères manquants : {string.Join(", ", missing)}.");

        var unknown = input.Criteria.Keys.Where(k => !MoatCriteria.Keys.Contains(k)).ToList();
        if (unknown.Count > 0)
            errors.Add($"Critères inconnus : {string.Join(", ", unknown)} (attendus : {string.Join(", ", MoatCriteria.Keys)}).");

        var criteria = new Dictionary<string, MoatCriterion>();
        foreach (var key in MoatCriteria.Keys.Where(input.Criteria.ContainsKey))
        {
            var criterion = input.Criteria[key];
            if (criterion?.Score is not { } value)
            {
                errors.Add($"Le critère « {key} » n'a pas de note.");
                continue;
            }
            if (value < 0 || value > MoatCriteria.CriterionMax)
                errors.Add($"Le critère « {key} » est noté {value} : attendu entre 0 et {MoatCriteria.CriterionMax}.");

            criteria[key] = new MoatCriterion(value, criterion.Comment?.Trim() ?? "", criterion.PartialData ?? false);
        }

        return new MoatDetails(
            Criteria     : criteria,
            Decorrelation: string.IsNullOrWhiteSpace(input.Decorrelation) ? null : input.Decorrelation.Trim(),
            Valuation    : input.Valuation,
            Catalysts    : input.Catalysts ?? [],
            CounterThesis: input.CounterThesis ?? []);
    }

    private static TEnum ParseEnum<TEnum>(string? value, string field, List<string> errors) where TEnum : struct, Enum
    {
        // Matched against the names only: Enum.TryParse would also accept "1" or "Go, NoGo".
        var name = Enum.GetNames<TEnum>().FirstOrDefault(n => string.Equals(n, value?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (name is not null)
            return Enum.Parse<TEnum>(name);

        errors.Add($"« {field} » vaut « {value} » : valeurs acceptées {string.Join(", ", Enum.GetNames<TEnum>())}.");
        return default;
    }

    private static void CheckLength(string? text, string field, List<string> errors)
    {
        if (text is not null && text.Length > MaxCellLength)
            errors.Add($"« {field} » fait {text.Length} caractères : une cellule Google Sheets en accepte au plus {MaxCellLength}.");
    }
}

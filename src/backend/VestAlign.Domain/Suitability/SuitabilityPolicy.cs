using VestAlign.Domain.Common;

namespace VestAlign.Domain.Suitability;

/// <summary>
/// One immutable, versioned questionnaire with its scoring table, level bands, capacity caps and profile parameters
/// (baseline 3.1, 3.2). A new version is a new object next to the old one, never an edit (VA-D-112).
/// </summary>
public sealed class SuitabilityPolicy
{
    public const int QuestionsPerAxis = 5;
    public const int MaxPoints = 4;
    public const int AxisMaximumPoints = QuestionsPerAxis * MaxPoints;

    /// <summary>The question whose option codes are the <see cref="HorizonBand"/> names.</summary>
    public static readonly QuestionCode HorizonQuestion = QuestionCode.Create("C1_HORIZON").Value;

    private readonly Dictionary<QuestionCode, QuestionDefinition> _questionsByCode;
    private readonly Dictionary<ProfileLevel, ProfileParameters> _parametersByLevel;

    private SuitabilityPolicy(
        int version,
        QuestionDefinition[] questions,
        LevelBand[] levelBands,
        CapDefinition[] caps,
        ProfileParameters[] parameters)
    {
        Version = version;
        Questions = questions.AsReadOnly();
        LevelBands = levelBands.AsReadOnly();
        Caps = caps.AsReadOnly();
        Parameters = parameters.AsReadOnly();
        _questionsByCode = questions.ToDictionary(q => q.Code);
        _parametersByLevel = parameters.ToDictionary(p => p.Level);
    }

    public int Version { get; }

    /// <summary>The questions in display order.</summary>
    public IReadOnlyList<QuestionDefinition> Questions { get; }

    /// <summary>The bands in ascending score order, covering 0 to 100.</summary>
    public IReadOnlyList<LevelBand> LevelBands { get; }

    /// <summary>The capacity caps in table order; applied caps are reported in this order.</summary>
    public IReadOnlyList<CapDefinition> Caps { get; }

    public IReadOnlyList<ProfileParameters> Parameters { get; }

    public static Result<SuitabilityPolicy> Create(
        int version,
        IEnumerable<QuestionDefinition> questions,
        IEnumerable<LevelBand> levelBands,
        IEnumerable<CapDefinition> caps,
        IEnumerable<ProfileParameters> parameters)
    {
        // Copies, so a caller keeping its lists cannot change a published policy.
        QuestionDefinition[] questionList = [.. questions.Select(q => q with { Options = q.Options.ToArray().AsReadOnly() })];
        LevelBand[] bandList = [.. levelBands.OrderBy(b => b.MinScore)];
        CapDefinition[] capList = [.. caps];
        ProfileParameters[] parameterList = [.. parameters];

        var errors = new List<FieldError>();
        if (version < 1)
        {
            errors.Add(new FieldError("version", "Policy.VersionInvalid", "The policy version must be 1 or higher."));
        }

        ValidateQuestions(questionList, errors);
        ValidateBands(bandList, errors);
        ValidateCaps(capList, questionList, errors);
        ValidateParameters(parameterList, errors);

        return errors.Count > 0
            ? new ValidationError(errors)
            : new SuitabilityPolicy(version, questionList, bandList, capList, parameterList);
    }

    public QuestionDefinition? FindQuestion(QuestionCode code) => _questionsByCode.GetValueOrDefault(code);

    /// <summary>The level of a score; the bands cover 0 to 100, so every valid score has one.</summary>
    public ProfileLevel LevelFor(RiskScore score) =>
        LevelBands.First(b => score.Value >= b.MinScore && score.Value <= b.MaxScore).Level;

    public ProfileParameters ParametersFor(ProfileLevel level) => _parametersByLevel[level];

    private static void ValidateQuestions(QuestionDefinition[] questions, List<FieldError> errors)
    {
        if (questions.Select(q => q.Code).Distinct().Count() != questions.Length)
        {
            errors.Add(new FieldError("questions", "Policy.DuplicateQuestion", "Question codes must be unique."));
        }

        foreach (var question in questions)
        {
            var field = $"questions.{question.Code}";
            if (question.Options.Count == 0)
            {
                errors.Add(new FieldError(field, "Policy.NoOptions", "Every question needs at least one option."));
                continue;
            }

            if (question.Options.Select(o => o.Code).Distinct().Count() != question.Options.Count)
            {
                errors.Add(new FieldError(field, "Policy.DuplicateOption", "Option codes must be unique within a question."));
            }

            if (question.Options.Any(o => o.Points is < 0 or > MaxPoints))
            {
                errors.Add(new FieldError(field, "Policy.PointsOutOfRange", "Option points must be between 0 and 4."));
            }
        }

        foreach (var axis in Enum.GetValues<Axis>())
        {
            var axisQuestions = questions.Where(q => q.Axis == axis && q.Options.Count > 0).ToArray();
            if (axisQuestions.Length != QuestionsPerAxis)
            {
                errors.Add(new FieldError($"questions.{axis}", "Policy.QuestionCount", "Each axis needs exactly five questions."));
            }
            else if (axisQuestions.Sum(q => q.Options.Max(o => o.Points)) != AxisMaximumPoints)
            {
                errors.Add(new FieldError($"questions.{axis}", "Policy.AxisMaximum", "The maximum points per axis must be 20."));
            }
        }

        var horizon = questions.FirstOrDefault(q => q.Code == HorizonQuestion);
        if (horizon is null
            || horizon.Axis != Axis.Capacity
            || horizon.Options.Any(o => !Enum.TryParse<HorizonBand>(o.Code.Value, ignoreCase: false, out _)))
        {
            errors.Add(new FieldError(
                "questions.C1_HORIZON",
                "Policy.HorizonQuestionInvalid",
                "The policy needs a capacity question C1_HORIZON whose options are horizon bands."));
        }
    }

    private static void ValidateBands(LevelBand[] bands, List<FieldError> errors)
    {
        var expectedMin = RiskScore.Min;
        var valid = bands.Length > 0;
        foreach (var band in bands)
        {
            valid &= band.MinScore == expectedMin && band.MaxScore >= band.MinScore;
            expectedMin = band.MaxScore + 1;
        }

        valid &= expectedMin == RiskScore.Max + 1
            && bands.Select(b => b.Level).Order().SequenceEqual(Enum.GetValues<ProfileLevel>())
            && bands.Select(b => b.Level).SequenceEqual(bands.Select(b => b.Level).Order());
        if (!valid)
        {
            errors.Add(new FieldError(
                "levelBands",
                "Policy.BandsInvalid",
                "Level bands must cover 0 to 100 without gaps or overlaps, one ascending band per level."));
        }
    }

    private static void ValidateCaps(CapDefinition[] caps, QuestionDefinition[] questions, List<FieldError> errors)
    {
        foreach (var cap in caps)
        {
            var question = questions.FirstOrDefault(q => q.Code == cap.Question);
            if (!cap.ReasonCode.StartsWith("Cap.", StringComparison.Ordinal)
                || question is not { Axis: Axis.Capacity }
                || question.Options.All(o => o.Code != cap.Option)
                || !Enum.IsDefined(cap.MaximumLevel))
            {
                errors.Add(new FieldError(
                    "caps",
                    "Policy.CapInvalid",
                    "A cap needs a Cap.* reason code, a capacity question and one of its options."));
            }
        }

        if (caps.Select(c => c.ReasonCode).Distinct().Count() != caps.Length)
        {
            errors.Add(new FieldError("caps", "Policy.DuplicateCap", "Cap reason codes must be unique."));
        }
    }

    private static void ValidateParameters(ProfileParameters[] parameters, List<FieldError> errors)
    {
        if (!parameters.Select(p => p.Level).Order().SequenceEqual(Enum.GetValues<ProfileLevel>()))
        {
            errors.Add(new FieldError("parameters", "Policy.ParametersInvalid", "Each profile level needs exactly one parameter set."));
        }
    }
}

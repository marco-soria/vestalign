using VestAlign.Domain.Common;
using VestAlign.Domain.Suitability;

namespace VestAlign.Domain.UnitTests.Suitability;

public sealed class SuitabilityPolicyTests
{
    private static readonly SuitabilityPolicy V1 = SuitabilityPolicies.V1;

    [Fact]
    public void Create_CopyOfV1_Succeeds()
    {
        Assert.True(Rebuild().IsSuccess);
    }

    [Fact]
    public void Create_VersionZero_FailsWithVersionInvalid()
    {
        AssertFailsWith(Rebuild(version: 0), "Policy.VersionInvalid");
    }

    [Fact]
    public void Create_DuplicateQuestionCode_FailsWithDuplicateQuestion()
    {
        var questions = V1.Questions.ToList();
        questions[1] = questions[1] with { Code = questions[0].Code };

        AssertFailsWith(Rebuild(questions: questions), "Policy.DuplicateQuestion");
    }

    [Fact]
    public void Create_DuplicateOptionCode_FailsWithDuplicateOption()
    {
        var questions = V1.Questions.ToList();
        var options = questions[1].Options.ToList();
        options[1] = options[1] with { Code = options[0].Code };
        questions[1] = questions[1] with { Options = options };

        AssertFailsWith(Rebuild(questions: questions), "Policy.DuplicateOption");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    public void Create_PointsOutOfRange_FailsWithPointsOutOfRange(int points)
    {
        var questions = V1.Questions.ToList();
        questions[1] = questions[1] with { Options = [.. questions[1].Options, Option("EXTRA", points)] };

        AssertFailsWith(Rebuild(questions: questions), "Policy.PointsOutOfRange");
    }

    [Fact]
    public void Create_QuestionWithoutOptions_FailsWithNoOptions()
    {
        var questions = V1.Questions.ToList();
        questions[1] = questions[1] with { Options = [] };

        AssertFailsWith(Rebuild(questions: questions), "Policy.NoOptions");
    }

    [Fact]
    public void Create_FourToleranceQuestions_FailsWithQuestionCount()
    {
        AssertFailsWith(Rebuild(questions: V1.Questions.Take(9)), "Policy.QuestionCount");
    }

    [Fact]
    public void Create_AxisMaximumBelow20_FailsWithAxisMaximum()
    {
        var questions = V1.Questions.ToList();
        questions[1] = questions[1] with { Options = [.. questions[1].Options.Where(o => o.Points < 4)] };

        AssertFailsWith(Rebuild(questions: questions), "Policy.AxisMaximum");
    }

    [Fact]
    public void Create_HorizonOptionNotABand_FailsWithHorizonQuestionInvalid()
    {
        var questions = V1.Questions.ToList();
        questions[0] = questions[0] with { Options = [.. questions[0].Options.SkipLast(1), Option("GT30", 4)] };

        AssertFailsWith(Rebuild(questions: questions), "Policy.HorizonQuestionInvalid");
    }

    public static TheoryData<int[]> InvalidBandStarts => new()
    {
        { [0, 25, 50] },      // a level has no band
        { [1, 25, 50, 75] },  // 0 not covered
    };

    [Theory]
    [MemberData(nameof(InvalidBandStarts))]
    public void Create_BandsMissingLevelOrZero_FailsWithBandsInvalid(int[] starts)
    {
        var bands = starts.Select((min, i) =>
            new LevelBand(min, i == starts.Length - 1 ? 100 : starts[i + 1] - 1, (ProfileLevel)(i + 1)));

        AssertFailsWith(Rebuild(bands: bands), "Policy.BandsInvalid");
    }

    [Fact]
    public void Create_GapBetweenBands_FailsWithBandsInvalid()
    {
        var bands = V1.LevelBands.ToList();
        bands[2] = bands[2] with { MaxScore = 73 };

        AssertFailsWith(Rebuild(bands: bands), "Policy.BandsInvalid");
    }

    [Fact]
    public void Create_OverlappingBands_FailsWithBandsInvalid()
    {
        var bands = V1.LevelBands.ToList();
        bands[1] = bands[1] with { MaxScore = 55 };

        AssertFailsWith(Rebuild(bands: bands), "Policy.BandsInvalid");
    }

    [Fact]
    public void Create_BandsNotEndingAt100_FailsWithBandsInvalid()
    {
        var bands = V1.LevelBands.ToList();
        bands[3] = bands[3] with { MaxScore = 99 };

        AssertFailsWith(Rebuild(bands: bands), "Policy.BandsInvalid");
    }

    [Fact]
    public void Create_CapOnUnknownOption_FailsWithCapInvalid()
    {
        var caps = V1.Caps.ToList();
        caps[0] = caps[0] with { Option = OptionCode.Create("UNKNOWN").Value };

        AssertFailsWith(Rebuild(caps: caps), "Policy.CapInvalid");
    }

    [Fact]
    public void Create_CapOnToleranceQuestion_FailsWithCapInvalid()
    {
        var tolerance = V1.Questions[5];
        var caps = V1.Caps.Append(new CapDefinition("Cap.Test", tolerance.Code, tolerance.Options[0].Code, ProfileLevel.Moderate));

        AssertFailsWith(Rebuild(caps: caps), "Policy.CapInvalid");
    }

    [Fact]
    public void Create_DuplicateCapReasonCode_FailsWithDuplicateCap()
    {
        AssertFailsWith(Rebuild(caps: V1.Caps.Append(V1.Caps[0])), "Policy.DuplicateCap");
    }

    [Fact]
    public void Create_MissingParameterSet_FailsWithParametersInvalid()
    {
        AssertFailsWith(Rebuild(parameters: V1.Parameters.Skip(1)), "Policy.ParametersInvalid");
    }

    [Fact]
    public void Create_CallerChangesItsOptionList_PolicyIsUnchanged()
    {
        var options = V1.Questions[1].Options.ToList();
        var questions = V1.Questions.ToList();
        questions[1] = questions[1] with { Options = options };
        var policy = Rebuild(questions: questions).Value;

        options.Clear();

        Assert.Equal(4, policy.Questions[1].Options.Count);
    }

    [Fact]
    public void Get_Version1_ReturnsV1AndCurrentIsV1()
    {
        Assert.Same(SuitabilityPolicies.V1, SuitabilityPolicies.Get(1).Value);
        Assert.Same(SuitabilityPolicies.V1, SuitabilityPolicies.Current);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void Get_UnknownVersion_FailsWithNotFound(int version)
    {
        Assert.Equal(SuitabilityPolicies.NotFound, SuitabilityPolicies.Get(version).Error);
    }

    private static Result<SuitabilityPolicy> Rebuild(
        int version = 1,
        IEnumerable<QuestionDefinition>? questions = null,
        IEnumerable<LevelBand>? bands = null,
        IEnumerable<CapDefinition>? caps = null,
        IEnumerable<ProfileParameters>? parameters = null) =>
        SuitabilityPolicy.Create(
            version,
            questions ?? V1.Questions,
            bands ?? V1.LevelBands,
            caps ?? V1.Caps,
            parameters ?? V1.Parameters);

    private static OptionDefinition Option(string code, int points) => new(OptionCode.Create(code).Value, points);

    private static void AssertFailsWith(Result<SuitabilityPolicy> result, string code)
    {
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Contains(error.Errors, e => e.Code == code);
    }
}

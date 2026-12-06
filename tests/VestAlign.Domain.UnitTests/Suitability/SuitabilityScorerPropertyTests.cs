using VestAlign.Domain.Suitability;

namespace VestAlign.Domain.UnitTests.Suitability;

/// <summary>Invariants of the scorer over a seeded random sample of policy v1 answer sets (Brief #8).</summary>
public sealed class SuitabilityScorerPropertyTests
{
    private const int Seed = 20261206;
    private const int SampleSize = 10_000;

    [Fact]
    public void Evaluate_RandomAnswerSets_HoldsInvariants()
    {
        var policy = SuitabilityPolicies.V1;
#pragma warning disable CA5394 // Not security: a seeded generator makes the sample reproducible.
        var random = new Random(Seed);
        for (var i = 0; i < SampleSize; i++)
        {
            var input = policy.Questions.ToDictionary(q => q.Code, q => q.Options[random.Next(q.Options.Count)].Code);
#pragma warning restore CA5394
            var answers = AnswerSet.Create(policy, input).Value;

            var result = SuitabilityScorer.Evaluate(policy, answers);

            Assert.True(result.Profile <= result.CappedCapacityLevel, Describe(i, "final <= capped capacity"));
            Assert.True(result.Profile <= result.ToleranceLevel, Describe(i, "final <= tolerance"));
            Assert.True(result.CappedCapacityLevel <= result.CapacityLevel, Describe(i, "capped <= capacity"));
            foreach (var score in (int[])[result.CapacityScore.Value, result.ToleranceScore.Value])
            {
                Assert.InRange(score, 0, 100);
                Assert.Equal(0, score % 5);
            }

            Assert.Equal(result.ToleranceLevel - result.CappedCapacityLevel >= 2, result.Notices.Count == 1);
            Assert.Equal(policy.ParametersFor(result.Profile), result.Parameters);
            Assert.Equal(result, SuitabilityScorer.Evaluate(policy, AnswerSet.Create(policy, input.Reverse().ToDictionary()).Value));
        }
    }

    [Fact]
    public void Result_SameValuesInNewLists_AreEqual()
    {
        const string Answers = "Y1_2 NONE LT25 VERY_STABLE NO / BUY_MORE LONG_TERM_GROWTH D YES_HELD ADVANCED";

        var first = TestAnswers.Evaluate(Answers);
        var second = TestAnswers.Evaluate(Answers);

        Assert.NotSame(first.AppliedCaps, second.AppliedCaps);
        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    private static string Describe(int sample, string invariant) => $"Sample {sample} (seed {Seed}) breaks {invariant}.";
}

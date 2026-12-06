using VestAlign.Domain.Common;
using VestAlign.Domain.Suitability;
using VestAlign.Domain.Users;

namespace VestAlign.Domain.Assessments;

/// <summary>
/// A completed questionnaire and the profile it scored, immutable once created (baseline 3.3). The latest one of an
/// owner is the current profile.
/// </summary>
public sealed class Assessment : AggregateRoot
{
    public static readonly Error NotFound = Error.NotFound("Assessment.NotFound", "The assessment does not exist.");

    public static readonly Error NoneCompleted =
        Error.NotFound("Assessment.NoneCompleted", "No assessment has been completed yet.");

    public static readonly Error PolicyOutdated = Error.Conflict(
        "Assessment.PolicyOutdated", "The questionnaire version is not the current one. Reload the questionnaire.");

    private Assessment(
        AssessmentId id, UserId ownerId, int policyVersion, IReadOnlyList<AnswerSnapshot> answers, ProfileSnapshot profile,
        DateTimeOffset completedAt)
    {
        Id = id;
        OwnerId = ownerId;
        PolicyVersion = policyVersion;
        Answers = answers;
        Profile = profile;
        CompletedAt = completedAt;
    }

#pragma warning disable CS8618 // EF Core materialises through this constructor and sets every property.
    private Assessment()
    {
    }
#pragma warning restore CS8618

    public AssessmentId Id { get; private set; }

    public UserId OwnerId { get; private set; }

    public int PolicyVersion { get; private set; }

    /// <summary>The answers in the policy's question order.</summary>
    public IReadOnlyList<AnswerSnapshot> Answers { get; private set; }

    public ProfileSnapshot Profile { get; private set; }

    public DateTimeOffset CompletedAt { get; private set; }

    /// <summary>Scores <paramref name="answers"/> with <paramref name="policy"/> and raises <see cref="AssessmentCompleted"/>.</summary>
    public static Assessment Complete(UserId ownerId, SuitabilityPolicy policy, AnswerSet answers, DateTimeOffset completedAt)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(answers);
        var result = SuitabilityScorer.Evaluate(policy, answers);
        var assessment = new Assessment(
            AssessmentId.New(),
            ownerId,
            policy.Version,
            [.. answers.Answers.Select(answer => new AnswerSnapshot(answer.Key.Value, answer.Value.Value))],
            ProfileSnapshot.From(result),
            completedAt);
        assessment.Raise(new AssessmentCompleted(assessment.Id, ownerId));
        return assessment;
    }
}

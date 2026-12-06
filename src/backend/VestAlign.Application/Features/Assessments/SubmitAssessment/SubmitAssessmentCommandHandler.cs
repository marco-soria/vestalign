using VestAlign.Application.Abstractions.Authentication;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Assessments;
using VestAlign.Domain.Common;
using VestAlign.Domain.Suitability;
using VestAlign.Domain.Users;

namespace VestAlign.Application.Features.Assessments.SubmitAssessment;

public sealed class SubmitAssessmentCommandHandler(
    ICurrentUser currentUser, IAssessmentRepository assessments, TimeProvider timeProvider)
    : ICommandHandler<SubmitAssessmentCommand, Result<AssessmentResponse>>
{
    /// <summary>Same code as <see cref="User.NotProvisioned"/>, but 403: a write needs a provisioned user (POST /me first).</summary>
    public static readonly Error NotProvisioned = Error.Forbidden(User.NotProvisioned.Code, User.NotProvisioned.Message);

    public async Task<Result<AssessmentResponse>> Handle(SubmitAssessmentCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var policy = SuitabilityPolicies.Current;
        if (command.PolicyVersion != policy.Version)
        {
            return Assessment.PolicyOutdated;
        }

        if (await currentUser.GetUserIdAsync(cancellationToken) is not { } ownerId)
        {
            return NotProvisioned;
        }

        // SubmitAssessmentCommandValidator has rejected malformed and duplicate codes before this runs.
        var parsed = (command.Answers ?? []).ToDictionary(
            answer => QuestionCode.Create(answer.QuestionCode).Value, answer => OptionCode.Create(answer.OptionCode).Value);
        var answerSet = AnswerSet.Create(policy, parsed);
        if (answerSet.IsFailure)
        {
            return answerSet.Error;
        }

        // PostgreSQL keeps microseconds: truncate, so this response and every later read show the same completedAt.
        var now = timeProvider.GetUtcNow();
        var completedAt = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
        var assessment = Assessment.Complete(ownerId, policy, answerSet.Value, completedAt);
        assessments.Add(assessment);
        return AssessmentResponse.From(assessment);
    }
}

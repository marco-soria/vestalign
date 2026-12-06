using VestAlign.Api.Http;
using VestAlign.Api.RequestProtection;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Common.Paging;
using VestAlign.Application.Features.Assessments;
using VestAlign.Application.Features.Assessments.GetAssessment;
using VestAlign.Application.Features.Assessments.GetCurrentAssessment;
using VestAlign.Application.Features.Assessments.ListAssessments;
using VestAlign.Application.Features.Assessments.SubmitAssessment;

namespace VestAlign.Api.Endpoints;

internal static class AssessmentEndpoints
{
    public const string Path = "/assessments";

    public static RouteGroupBuilder MapAssessmentEndpoints(this RouteGroupBuilder v1)
    {
        var assessments = v1.MapGroup(Path)
            .WithTags("Assessments")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        assessments.MapPost(string.Empty, async (SubmitAssessmentCommand command, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(command, cancellationToken)).ToHttpResult(assessment =>
                    TypedResults.Created($"{ApiRoutes.V1Prefix}{Path}/{assessment.Id}", assessment)))
            .WithName("SubmitAssessment")
            .WithSummary("Submits every answer of the current questionnaire at once and returns the immutable assessment (201 with Location). 403 User.NotProvisioned until POST /api/v1/me has run.")
            .Produces<AssessmentResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.Assessments);

        assessments.MapGet("/current", async (ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetCurrentAssessmentQuery(), cancellationToken)).ToHttpResult())
            .WithName("GetCurrentAssessment")
            .WithSummary("The latest completed assessment (the current profile); 404 Assessment.NoneCompleted when there is none.")
            .Produces<AssessmentResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.Reads);

        assessments.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetAssessmentQuery(id), cancellationToken)).ToHttpResult())
            .WithName("GetAssessment")
            .WithSummary("One of the caller's assessments; 404 Assessment.NotFound when it does not exist or belongs to someone else.")
            .Produces<AssessmentResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.Reads);

        assessments.MapGet(string.Empty, async (
                ISender sender,
                CancellationToken cancellationToken,
                int page = PagedRequest.DefaultPage,
                int pageSize = PagedRequest.DefaultPageSize,
                string? sort = null) =>
                (await sender.Send(new ListAssessmentsQuery(new PagedRequest(page, pageSize, sort)), cancellationToken)).ToHttpResult())
            .WithName("ListAssessments")
            .WithSummary("The caller's assessment history, newest first by default. sort: completedAt or -completedAt; ties ordered by id in the same direction.")
            .Produces<PagedResponse<AssessmentSummary>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.Reads);
        return v1;
    }
}

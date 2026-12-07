using VestAlign.Api.Http;
using VestAlign.Api.RequestProtection;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Features.Recommendations;
using VestAlign.Application.Features.Recommendations.CreateRecommendation;
using VestAlign.Application.Features.Recommendations.GetRecommendation;

namespace VestAlign.Api.Endpoints;

internal static class RecommendationEndpoints
{
    public const string Path = AssessmentEndpoints.Path + "/{id:guid}/recommendation";

    public static RouteGroupBuilder MapRecommendationEndpoints(this RouteGroupBuilder v1)
    {
        var recommendation = v1.MapGroup(Path)
            .WithTags("Recommendations")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        recommendation.MapPost(string.Empty, async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new CreateRecommendationCommand(id), cancellationToken)).ToHttpResult(response =>
                    response.Outcome == RecommendationOutcome.Created
                        ? TypedResults.Created($"{ApiRoutes.V1Prefix}{AssessmentEndpoints.Path}/{id}/recommendation", response.Recommendation)
                        : TypedResults.Ok(response.Recommendation)))
            .WithName("CreateRecommendation")
            .WithSummary("Evaluates and ranks the active catalog for one of the caller's assessments and stores the immutable snapshot, with Investment Objective and Principal Risks citations from the summary prospectus of each recommended instrument (201 with Location); 200 with the existing one afterwards. 404 Assessment.NotFound for a missing or foreign assessment; 409 Catalog.NotImported before the first catalog import.")
            .Produces<RecommendationResponse>(StatusCodes.Status201Created)
            .Produces<RecommendationResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.Assessments);

        recommendation.MapGet(string.Empty, async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetRecommendationQuery(id), cancellationToken)).ToHttpResult())
            .WithName("GetRecommendation")
            .WithSummary("The stored recommendation of one of the caller's assessments, citations included (citations null and Notice.CitationsUnavailable when it predates them); 404 Recommendation.NotFound when none was created or the assessment belongs to someone else.")
            .Produces<RecommendationResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.Reads);
        return v1;
    }
}

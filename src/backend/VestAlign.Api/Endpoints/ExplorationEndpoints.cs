using VestAlign.Api.Http;
using VestAlign.Api.RequestProtection;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Features.Exploration;
using VestAlign.Application.Features.Exploration.GetRiskTopicMatches;
using VestAlign.Application.Features.Exploration.GetRiskTopics;
using VestAlign.Application.Features.Exploration.GetSimilarInstruments;

namespace VestAlign.Api.Endpoints;

internal static class ExplorationEndpoints
{
    // Results are per user and computed live from the current documents (Brief #18).
    public const string CacheControl = "private, no-store";

    public static RouteGroupBuilder MapExplorationEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/risk-topics", async (ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetRiskTopicsQuery(), cancellationToken)).ToHttpResult())
            .WithTags("Exploration")
            .WithName("GetRiskTopics")
            .WithSummary("The risk topic codes of the current list, in order; the SPA owns the labels.")
            .Produces<RiskTopicsResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.Reads);

        var recommendation = v1.MapGroup(RecommendationEndpoints.Path)
            .WithTags("Exploration")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        recommendation.MapGet("/similar/{ticker}", async (Guid id, string ticker, ISender sender, HttpResponse response, CancellationToken cancellationToken) =>
                (await sender.Send(new GetSimilarInstrumentsQuery(id, ticker), cancellationToken)).ToHttpResult(result =>
                {
                    response.Headers.CacheControl = CacheControl;
                    return TypedResults.Ok(result);
                }))
            .WithName("GetSimilarInstruments")
            .WithSummary("Exploration only: up to 3 funds eligible in the recommendation and active now whose summary prospectus reads most like the given primary or shortlisted fund (centroid cosine distance of precomputed embeddings), by rank, each with its best-matching excerpt. Never changes the recommendation. 404 Recommendation.NotFound for a missing or foreign recommendation; 404 Exploration.InstrumentNotRecommended for another ticker.")
            .Produces<SimilarInstrumentsResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.Reads);

        recommendation.MapGet("/topics/{code}", async (Guid id, string code, ISender sender, HttpResponse response, CancellationToken cancellationToken) =>
                (await sender.Send(new GetRiskTopicMatchesQuery(id, code), cancellationToken)).ToHttpResult(result =>
                {
                    response.Headers.CacheControl = CacheControl;
                    return TypedResults.Ok(result);
                }))
            .WithName("GetRiskTopicMatches")
            .WithSummary("Exploration only: up to 5 funds eligible in the recommendation and active now whose summary prospectus discusses the risk topic most closely (cosine distance of precomputed embeddings), by rank, each with its best-matching excerpt. Never changes the recommendation. 404 Recommendation.NotFound for a missing or foreign recommendation; 404 RiskTopic.NotFound for an unknown code.")
            .Produces<RiskTopicMatchesResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.Reads);
        return v1;
    }
}

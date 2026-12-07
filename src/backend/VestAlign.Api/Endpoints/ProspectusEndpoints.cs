using VestAlign.Api.Authentication;
using VestAlign.Api.Http;
using VestAlign.Api.RequestProtection;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Features.Prospectuses;
using VestAlign.Application.Features.Prospectuses.GetProspectus;
using VestAlign.Application.Features.Prospectuses.GetProspectusSection;
using VestAlign.Application.Features.Prospectuses.IngestProspectus;

namespace VestAlign.Api.Endpoints;

/// <summary>
/// Prospectus ingestion (admin) and reads. The fetch takes no body: the URL always comes from the instrument (ADR-0007).
/// Section text is admin-only until citations (#15).
/// </summary>
internal static class ProspectusEndpoints
{
    public static RouteGroupBuilder MapProspectusEndpoints(this RouteGroupBuilder v1)
    {
        var admin = v1.MapGroup("/admin/instruments/{ticker}/prospectus")
            .WithTags("Prospectuses")
            .RequireAuthorization(AuthorizationPolicies.CatalogAdmin)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        admin.MapPost("/fetch", async (string ticker, ISender sender, CancellationToken cancellationToken) =>
                ToIngestionResult(await sender.Send(IngestProspectusCommand.FromSource(ticker), cancellationToken)))
            .WithName("FetchProspectus")
            .WithSummary("Fetches the instrument's summary prospectus from its manifest URL on personal1.vanguard.com, extracts and splits it. 201 Created, 200 Unchanged or Reinstated; 422 Prospectus.* for fetch and PDF errors.")
            .Produces<IngestionResponse>(StatusCodes.Status201Created)
            .Produces<IngestionResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.Uploads);

        admin.MapPost(string.Empty, async (string ticker, IFormFile? file, ISender sender, CancellationToken cancellationToken) =>
            {
                await using var stream = file?.OpenReadStream();
                return ToIngestionResult(await sender.Send(IngestProspectusCommand.FromUpload(ticker, stream), cancellationToken));
            })
            .WithName("UploadProspectus")
            .WithSummary("Ingests an uploaded summary prospectus PDF (multipart, field 'file', up to about 10 MB). Same results as the fetch; 413 over 10 MB.")
            .Accepts<IFormFile>("multipart/form-data")
            .Produces<IngestionResponse>(StatusCodes.Status201Created)
            .Produces<IngestionResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.Uploads)
            // Bearer tokens only, no cookies: no cross-site request can carry the credential.
            .DisableAntiforgery();

        admin.MapGet("/sections/{kind}", async (string ticker, string kind, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetProspectusSectionQuery(ticker, kind), cancellationToken)).ToHttpResult())
            .WithName("GetProspectusSection")
            .WithSummary("The text of one section of the current prospectus (kind: a SectionKind name, e.g. PrincipalRisks).")
            .Produces<ProspectusSectionResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.Reads);

        v1.MapGet($"{CatalogEndpoints.Path}/{{ticker}}/prospectus", async (string ticker, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetProspectusQuery(ticker), cancellationToken)).ToHttpResult())
            .WithTags("Prospectuses")
            .WithName("GetProspectus")
            .WithSummary("The current prospectus of an instrument: metadata, source URL, section kinds and lengths, attribution; no section text. 404 Prospectus.NotIngested.")
            .Produces<ProspectusResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.Reads);
        return v1;
    }

    private static IResult ToIngestionResult(Domain.Common.Result<IngestionResponse> result) =>
        result.ToHttpResult(r => r.Status == IngestionStatus.Created
            ? TypedResults.Created($"{ApiRoutes.V1Prefix}{CatalogEndpoints.Path}/{r.Ticker}/prospectus", r)
            : TypedResults.Ok(r));
}

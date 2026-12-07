using VestAlign.Api.Authentication;
using VestAlign.Api.Http;
using VestAlign.Api.RequestProtection;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Common.Paging;
using VestAlign.Application.Features.Catalog;
using VestAlign.Application.Features.Catalog.ActivateInstrument;
using VestAlign.Application.Features.Catalog.DeactivateInstrument;
using VestAlign.Application.Features.Catalog.GetInstrument;
using VestAlign.Application.Features.Catalog.ListInstruments;

namespace VestAlign.Api.Endpoints;

/// <summary>The instrument catalog: signed-in users only (fallback policy) until a public catalog page is chosen.</summary>
internal static class CatalogEndpoints
{
    public const string Path = "/instruments";

    public static RouteGroupBuilder MapCatalogEndpoints(this RouteGroupBuilder v1)
    {
        var instruments = v1.MapGroup(Path)
            .WithTags("Catalog")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        instruments.MapGet(string.Empty, async (
                ISender sender,
                CancellationToken cancellationToken,
                int page = PagedRequest.DefaultPage,
                int pageSize = PagedRequest.DefaultPageSize,
                string? sort = null,
                string? assetClass = null,
                int? maxRiskLevel = null,
                bool active = true) =>
                (await sender.Send(
                    new ListInstrumentsQuery(new PagedRequest(page, pageSize, sort), assetClass, maxRiskLevel, active),
                    cancellationToken)).ToHttpResult())
            .WithName("ListInstruments")
            .WithSummary("A page of the instrument catalog with its source line and disclaimer. Filters: assetClass, maxRiskLevel (1-5), active (default true). sort: ticker (default), expenseRatio or riskLevel, - for descending; ties ordered by ticker in the same direction.")
            .Produces<InstrumentPage>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.Reads);

        instruments.MapGet("/{ticker}", async (string ticker, ISender sender, HttpResponse response, CancellationToken cancellationToken) =>
                (await sender.Send(new GetInstrumentQuery(ticker), cancellationToken)).ToHttpResult(versioned =>
                {
                    response.Headers.ETag = EntityTags.Format(versioned.Version);
                    return TypedResults.Ok(versioned.Instrument);
                }))
            .WithName("GetInstrument")
            .WithSummary("One instrument, active or not, with its catalog-policy minimum horizon and its version as ETag (send it in If-Match to the admin actions); 404 Instrument.NotFound for an unknown ticker.")
            .Produces<InstrumentDetail>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.Reads);

        // State changes are explicit actions, not a generic PATCH (Brief #13); attributes come only from the manifest.
        var admin = v1.MapGroup("/admin" + Path + "/{ticker}")
            .WithTags("Catalog")
            .RequireAuthorization(AuthorizationPolicies.CatalogAdmin)
            .RequireRateLimiting(RateLimitPolicies.Reads)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed)
            .ProducesProblem(StatusCodes.Status428PreconditionRequired)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        admin.MapPost("/activate", async (string ticker, HttpRequest request, HttpResponse response, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new ActivateInstrumentCommand(ticker, EntityTags.ExpectedVersion(request.Headers.IfMatch)), cancellationToken))
                    .ToHttpResult(version => EntityTags.NoContentWith(response, version)))
            .WithName("ActivateInstrument")
            .WithSummary("Makes the instrument active. If-Match: the ETag of GET /instruments/{ticker}; 428 Instrument.VersionRequired when missing, 412 Instrument.VersionMismatch when stale. 204 with the new ETag; already active: 204 without a change.")
            .Produces(StatusCodes.Status204NoContent);

        admin.MapPost("/deactivate", async (string ticker, HttpRequest request, HttpResponse response, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new DeactivateInstrumentCommand(ticker, EntityTags.ExpectedVersion(request.Headers.IfMatch)), cancellationToken))
                    .ToHttpResult(version => EntityTags.NoContentWith(response, version)))
            .WithName("DeactivateInstrument")
            .WithSummary("Makes the instrument inactive: it leaves the default list and the active catalog. If-Match: the ETag of GET /instruments/{ticker}; 428 Instrument.VersionRequired when missing, 412 Instrument.VersionMismatch when stale. 204 with the new ETag; already inactive: 204 without a change.")
            .Produces(StatusCodes.Status204NoContent);
        return v1;
    }
}

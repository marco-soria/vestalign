using VestAlign.Api.Http;
using VestAlign.Api.RequestProtection;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Common.Paging;
using VestAlign.Application.Features.Catalog;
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

        instruments.MapGet("/{ticker}", async (string ticker, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetInstrumentQuery(ticker), cancellationToken)).ToHttpResult())
            .WithName("GetInstrument")
            .WithSummary("One instrument, active or not, with its catalog-policy minimum horizon; 404 Instrument.NotFound for an unknown ticker.")
            .Produces<InstrumentDetail>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.Reads);
        return v1;
    }
}

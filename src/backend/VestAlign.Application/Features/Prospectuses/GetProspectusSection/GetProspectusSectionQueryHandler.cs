using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Features.Catalog;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;
using VestAlign.Domain.Prospectuses;

namespace VestAlign.Application.Features.Prospectuses.GetProspectusSection;

/// <summary>An unknown kind name, or a kind the current document lacks, is 404 <c>Prospectus.SectionNotFound</c>.</summary>
public sealed class GetProspectusSectionQueryHandler(IProspectusReadService prospectuses, ICatalogReadService catalog)
    : IQueryHandler<GetProspectusSectionQuery, Result<ProspectusSectionResponse>>
{
    public async Task<Result<ProspectusSectionResponse>> Handle(GetProspectusSectionQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var ticker = Ticker.Create(query.Ticker);
        if (ticker.IsFailure)
        {
            return Instrument.NotFound;
        }

        // Names only: Enum.TryParse would also accept numbers such as "4".
        var kind = Enum.GetValues<SectionKind>()
            .Where(k => string.Equals(k.ToString(), query.Kind, StringComparison.OrdinalIgnoreCase))
            .Select(k => (SectionKind?)k)
            .FirstOrDefault();
        if (kind is { } sectionKind && await prospectuses.GetCurrentSectionAsync(ticker.Value, sectionKind, cancellationToken) is { } section)
        {
            return section;
        }

        return await prospectuses.GetCurrentAsync(ticker.Value, cancellationToken) is null
            ? await ProspectusLookup.NoDocumentErrorAsync(catalog, ticker.Value, cancellationToken)
            : ProspectusErrors.SectionNotFound;
    }
}

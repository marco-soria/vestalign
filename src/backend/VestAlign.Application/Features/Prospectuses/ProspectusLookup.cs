using VestAlign.Application.Features.Catalog;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;
using VestAlign.Domain.Prospectuses;

namespace VestAlign.Application.Features.Prospectuses;

internal static class ProspectusLookup
{
    /// <summary>Why a ticker has no current prospectus: the instrument does not exist, or nothing was ingested yet.</summary>
    public static async Task<Error> NoDocumentErrorAsync(ICatalogReadService catalog, Ticker ticker, CancellationToken cancellationToken) =>
        await catalog.GetAsync(ticker, cancellationToken) is null ? Instrument.NotFound : ProspectusErrors.NotIngested;
}

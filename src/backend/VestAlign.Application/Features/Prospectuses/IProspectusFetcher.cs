using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Prospectuses;

public interface IProspectusFetcher
{
    /// <summary>
    /// The PDF at the instrument's summary prospectus URL (never a URL from a request), or a <c>Prospectus.*</c> error:
    /// host not allowed, redirect, too large, not a PDF, source unavailable.
    /// </summary>
    Task<Result<byte[]>> FetchAsync(Instrument instrument, CancellationToken cancellationToken);
}

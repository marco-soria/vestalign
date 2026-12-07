using VestAlign.Application.Common.Paging;
using VestAlign.Domain.Catalog;

namespace VestAlign.Application.Features.Catalog;

/// <summary>The criteria of an instrument list; <see cref="Active"/> picks active or inactive instruments.</summary>
public sealed record InstrumentFilter(AssetClass? AssetClass, int? MaxRiskLevel, bool Active);

/// <summary>An instrument and its concurrency version (the Api's ETag without quotes).</summary>
public sealed record VersionedInstrument(InstrumentDetail Instrument, string Version);

/// <summary>Reads of the catalog. The catalog is not user-owned: every signed-in user reads the same rows.</summary>
public interface ICatalogReadService
{
    /// <summary>The date of the newest imported snapshot, or null before the first import.</summary>
    Task<DateOnly?> GetLatestSnapshotDateAsync(CancellationToken cancellationToken);

    /// <summary>A page of summaries, ordered by <paramref name="sort"/>, then by ticker in the same direction.</summary>
    Task<PagedResponse<InstrumentSummary>> ListAsync(
        InstrumentFilter filter, PagedRequest paging, SortOrder sort, CancellationToken cancellationToken);

    /// <summary>The instrument, active or not, or null when no instrument has this ticker.</summary>
    Task<InstrumentDetail?> GetAsync(Ticker ticker, CancellationToken cancellationToken);

    /// <summary>As <see cref="GetAsync"/>, with the concurrency version the admin actions expect in <c>If-Match</c>.</summary>
    Task<VersionedInstrument?> GetVersionedAsync(Ticker ticker, CancellationToken cancellationToken);

    /// <summary>Every active instrument, by ticker.</summary>
    Task<IReadOnlyList<InstrumentDetail>> ListActiveAsync(CancellationToken cancellationToken);

    /// <summary>How many instruments are inactive (not evaluated by a recommendation).</summary>
    Task<int> CountInactiveAsync(CancellationToken cancellationToken);
}

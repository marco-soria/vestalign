using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Prospectuses.IngestProspectus;

/// <summary>
/// Ingest the summary prospectus of <paramref name="Ticker"/>: fetched from the instrument's own URL
/// (<see cref="FromSource"/>), or the uploaded <paramref name="File"/> (<see cref="FromUpload"/>). A request never names
/// a URL.
/// </summary>
public sealed record IngestProspectusCommand(string Ticker, bool IsUpload, Stream? File) : ICommand<Result<IngestionResponse>>
{
    public static IngestProspectusCommand FromSource(string ticker) => new(ticker, false, null);

    public static IngestProspectusCommand FromUpload(string ticker, Stream? file) => new(ticker, true, file);
}

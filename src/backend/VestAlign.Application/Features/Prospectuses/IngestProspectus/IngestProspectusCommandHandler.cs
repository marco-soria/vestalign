using Microsoft.Extensions.Logging;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Abstractions.Persistence;
using VestAlign.Application.Features.Catalog;
using VestAlign.Application.Features.Exploration;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;
using VestAlign.Domain.Prospectuses;

namespace VestAlign.Application.Features.Prospectuses.IngestProspectus;

/// <summary>
/// Bytes, hash, then: same hash as the current document → <see cref="IngestionStatus.Unchanged"/>; hash of an older
/// document → <see cref="IngestionStatus.Reinstated"/>; otherwise extract, split and store a new current document →
/// <see cref="IngestionStatus.Created"/>. Missing sections are reported, never a failure. The PDF is not stored. A new
/// current document is saved here, then the usable-chunk cache is dropped, so exploration never keeps the old one.
/// </summary>
public sealed partial class IngestProspectusCommandHandler(
    IInstrumentRepository instruments,
    IProspectusRepository documents,
    IProspectusFetcher fetcher,
    IPdfTextExtractor extractor,
    IUnitOfWork unitOfWork,
    IUsableChunkCache usableChunks,
    TimeProvider timeProvider,
    ILogger<IngestProspectusCommandHandler> logger)
    : ICommandHandler<IngestProspectusCommand, Result<IngestionResponse>>
{
    public async Task<Result<IngestionResponse>> Handle(IngestProspectusCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var ticker = Ticker.Create(command.Ticker);
        if (ticker.IsFailure || await instruments.GetByTickerAsync(ticker.Value, cancellationToken) is not { } instrument)
        {
            return Instrument.NotFound;
        }

        var bytes = command.IsUpload ? await ReadUploadAsync(command.File, cancellationToken) : await fetcher.FetchAsync(instrument, cancellationToken);
        if (bytes.IsFailure)
        {
            LogRejected(logger, ticker.Value.Value, bytes.Error.Code);
            return bytes.Error;
        }

        var hash = DocumentHash.Of(bytes.Value);
        var current = await documents.GetCurrentAsync(instrument.Id, cancellationToken);
        if (current is not null && current.Hash == hash)
        {
            return Log(IngestionResponse.From(ticker.Value, current, IngestionStatus.Unchanged));
        }

        if (await documents.GetByHashAsync(instrument.Id, hash, cancellationToken) is { } older)
        {
            current?.MarkNotCurrent();
            older.MarkCurrent();
            await CommitAsync(cancellationToken);
            return Log(IngestionResponse.From(ticker.Value, older, IngestionStatus.Reinstated));
        }

        var pages = extractor.ExtractPages(bytes.Value);
        if (pages.IsFailure || pages.Value.All(string.IsNullOrWhiteSpace))
        {
            // No text at all: a scanned PDF (OCR is out of scope) or an empty one.
            LogRejected(logger, ticker.Value.Value, ProspectusErrors.Unreadable.Code);
            return ProspectusErrors.Unreadable;
        }

        var split = SectionSplitter.Split(pages.Value);
        var source = command.IsUpload ? ProspectusSource.Uploaded : ProspectusSource.Fetched(instrument.Attributes.SummaryProspectusUrl);
        var document = ProspectusDocument.Create(
            instrument.Id, hash, source, pages.Value.Count, Truncated(timeProvider.GetUtcNow()), split.Sections);
        current?.MarkNotCurrent();
        documents.Add(document);
        await CommitAsync(cancellationToken);
        return Log(IngestionResponse.From(ticker.Value, document, IngestionStatus.Created));
    }

    /// <summary>
    /// Saves before invalidating: the unit-of-work behavior would commit only after the handler, and a read between the
    /// invalidation and that commit would cache the old document's chunks again (the 15-minute expiry bounds the rest).
    /// </summary>
    private async Task CommitAsync(CancellationToken cancellationToken)
    {
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await usableChunks.InvalidateAsync(cancellationToken);
    }

    private static async Task<Result<byte[]>> ReadUploadAsync(Stream? file, CancellationToken cancellationToken)
    {
        if (file is null)
        {
            return ProspectusErrors.FileRequired;
        }

        var bytes = await PdfFile.ReadCappedAsync(file, ProspectusErrors.MaxFileBytes, cancellationToken);
        return bytes switch
        {
            null => ProspectusErrors.FileTooLarge,
            _ when !PdfFile.HasSignature(bytes) => ProspectusErrors.NotPdf,
            _ => bytes,
        };
    }

    // PostgreSQL keeps microseconds: truncate, so the response and every later read show the same time.
    private static DateTimeOffset Truncated(DateTimeOffset now) => now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));

    private IngestionResponse Log(IngestionResponse response)
    {
        LogIngested(logger, response.Ticker, response.Status, response.HashPrefix, response.PageCount, response.SectionsFound.Count,
            response.MissingKinds.Count, response.Warnings.Count);
        return response;
    }

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Prospectus {Ticker} {Status}: hash {HashPrefix}, {PageCount} pages, {SectionCount} sections, {MissingCount} missing, {WarningCount} warnings")]
    private static partial void LogIngested(
        ILogger logger, string ticker, IngestionStatus status, string hashPrefix, int pageCount, int sectionCount, int missingCount,
        int warningCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Prospectus {Ticker} rejected: {ErrorCode}")]
    private static partial void LogRejected(ILogger logger, string ticker, string errorCode);
}

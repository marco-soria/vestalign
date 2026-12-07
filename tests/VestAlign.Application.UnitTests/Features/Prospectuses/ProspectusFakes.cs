using VestAlign.Application.Features.Prospectuses;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Citations;
using VestAlign.Domain.Common;
using VestAlign.Domain.Prospectuses;

namespace VestAlign.Application.UnitTests.Features.Prospectuses;

internal sealed class FakeProspectusRepository : IProspectusRepository
{
    public List<ProspectusDocument> Stored { get; } = [];

    public Task<ProspectusDocument?> GetCurrentAsync(InstrumentId instrumentId, CancellationToken cancellationToken) =>
        Task.FromResult(Stored.SingleOrDefault(d => d.InstrumentId == instrumentId && d.IsCurrent));

    public Task<ProspectusDocument?> GetByHashAsync(InstrumentId instrumentId, DocumentHash hash, CancellationToken cancellationToken) =>
        Task.FromResult(Stored.SingleOrDefault(d => d.InstrumentId == instrumentId && d.Hash == hash));

    public void Add(ProspectusDocument document) => Stored.Add(document);
}

/// <summary>Builds responses from documents it is given, keyed by ticker.</summary>
internal sealed class FakeProspectusReadService : IProspectusReadService
{
    public Dictionary<string, ProspectusDocument> Current { get; } = [];

    public Task<ProspectusResponse?> GetCurrentAsync(Ticker ticker, CancellationToken cancellationToken) =>
        Task.FromResult(Current.TryGetValue(ticker.Value, out var d) ? ProspectusResponse.From(ticker, d) : null);

    public Task<IReadOnlyDictionary<string, Guid>> GetCurrentDocumentIdsAsync(IReadOnlyCollection<string> tickers, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<string, Guid>>(DocumentIds.Where(c => tickers.Contains(c.Key)).ToDictionary());

    /// <summary>The current document id per ticker that <see cref="GetCurrentDocumentIdsAsync"/> serves.</summary>
    public Dictionary<string, Guid> DocumentIds { get; } = [];

    /// <summary>The documents <see cref="GetSectionsAsync"/> serves, by id, with every section kind.</summary>
    public Dictionary<Guid, CitedDocument> Documents { get; } = [];

    /// <summary>The document ids of each <see cref="GetSectionsAsync"/> call.</summary>
    public List<IReadOnlyCollection<Guid>> SectionQueries { get; } = [];

    public Task<IReadOnlyDictionary<Guid, CitedDocument>> GetSectionsAsync(
        IReadOnlyCollection<Guid> documentIds, IReadOnlyCollection<SectionKind> kinds, CancellationToken cancellationToken)
    {
        SectionQueries.Add(documentIds);
        return Task.FromResult<IReadOnlyDictionary<Guid, CitedDocument>>(Documents
            .Where(d => documentIds.Contains(d.Key))
            .ToDictionary(d => d.Key, d => d.Value with { Sections = d.Value.Sections.Where(s => kinds.Contains(s.Key)).ToDictionary() }));
    }

    public Task<IReadOnlyList<CurrentDocumentSections>> GetCurrentSectionsAsync(
        IReadOnlyCollection<SectionKind> kinds, CancellationToken cancellationToken) =>
        throw new NotSupportedException("Only the embedding tool reads every current document.");

    public Task<ProspectusSectionResponse?> GetCurrentSectionAsync(Ticker ticker, SectionKind kind, CancellationToken cancellationToken) =>
        Task.FromResult(Current.TryGetValue(ticker.Value, out var d) && d.Sections.SingleOrDefault(s => s.Kind == kind) is { } s
            ? new ProspectusSectionResponse(ticker.Value, d.Id.Value, s.Kind, s.Ordinal, s.Text, s.IsTruncated, "attribution")
            : null);
}

/// <summary>Returns <see cref="Result"/> and records the instrument it was asked for.</summary>
internal sealed class FakeProspectusFetcher : IProspectusFetcher
{
    public Result<byte[]> Result { get; set; } = SyntheticPdf.Bytes("v1");

    public Instrument? Requested { get; private set; }

    public Task<Result<byte[]>> FetchAsync(Instrument instrument, CancellationToken cancellationToken)
    {
        Requested = instrument;
        return Task.FromResult(Result);
    }
}

/// <summary>Reads the fake "PDF" as UTF-8 text after the signature line, one page per form feed.</summary>
internal sealed class FakePdfTextExtractor : IPdfTextExtractor
{
    public Error? Failure { get; set; }

    public int Calls { get; private set; }

    public Result<IReadOnlyList<string>> ExtractPages(byte[] pdf)
    {
        Calls++;
        if (Failure is not null)
        {
            return Failure;
        }

        var text = System.Text.Encoding.UTF8.GetString(pdf);
        return text[(text.IndexOf('\n', StringComparison.Ordinal) + 1)..].Split('\f');
    }
}

/// <summary>Bytes that start with the PDF signature and carry plain text the fake extractor reads back.</summary>
internal static class SyntheticPdf
{
    public const string AllCitationSections = "Investment Objective\nGrowth.\nPrincipal Risks\nStock market risk.";

    public static byte[] Bytes(string version, string text = AllCitationSections) =>
        System.Text.Encoding.UTF8.GetBytes($"%PDF-1.7 {version}\n{text}");
}

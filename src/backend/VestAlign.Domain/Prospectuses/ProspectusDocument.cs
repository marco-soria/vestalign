using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;

namespace VestAlign.Domain.Prospectuses;

/// <summary>
/// One summary prospectus of an instrument, identified by its <see cref="Hash"/>. The PDF itself is not stored, only
/// its hash, page count, source and sections. One document per instrument is current; older ones are kept, because
/// recommendation snapshots may cite them.
/// </summary>
public sealed class ProspectusDocument : AggregateRoot
{
    private readonly List<ProspectusSection> _sections = [];

    private ProspectusDocument(
        ProspectusDocumentId id, InstrumentId instrumentId, DocumentHash hash, ProspectusSource source, int pageCount,
        DateTimeOffset ingestedAt)
    {
        Id = id;
        InstrumentId = instrumentId;
        Hash = hash;
        Source = source;
        PageCount = pageCount;
        IngestedAt = ingestedAt;
        IsCurrent = true;
    }

#pragma warning disable CS8618 // EF Core materialises through this constructor and sets every property.
    private ProspectusDocument()
    {
    }
#pragma warning restore CS8618

    public ProspectusDocumentId Id { get; private set; }

    public InstrumentId InstrumentId { get; private set; }

    public DocumentHash Hash { get; private set; }

    public ProspectusSource Source { get; private set; }

    public int PageCount { get; private set; }

    public DateTimeOffset IngestedAt { get; private set; }

    public bool IsCurrent { get; private set; }

    public IReadOnlyList<ProspectusSection> Sections => _sections;

    public IReadOnlyList<SectionKind> MissingKinds => ProspectusWarning.Missing(_sections);

    public IReadOnlyList<ProspectusWarning> Warnings => ProspectusWarning.For(_sections);

    /// <summary>A new document starts current; the caller marks the previous one with <see cref="MarkNotCurrent"/>.</summary>
    public static ProspectusDocument Create(
        InstrumentId instrumentId, DocumentHash hash, ProspectusSource source, int pageCount, DateTimeOffset ingestedAt,
        IReadOnlyList<ProspectusSection> sections)
    {
        ArgumentNullException.ThrowIfNull(hash);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(sections);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageCount);
        if (sections.DistinctBy(s => s.Kind).Count() != sections.Count)
        {
            throw new ArgumentException("A prospectus has at most one section per kind.", nameof(sections));
        }

        var document = new ProspectusDocument(ProspectusDocumentId.New(), instrumentId, hash, source, pageCount, ingestedAt);
        document._sections.AddRange(sections.OrderBy(s => s.Ordinal));
        return document;
    }

    public void MarkCurrent() => IsCurrent = true;

    public void MarkNotCurrent() => IsCurrent = false;
}

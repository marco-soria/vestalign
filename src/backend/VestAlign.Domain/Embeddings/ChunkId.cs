using System.Globalization;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;
using VestAlign.Domain.Prospectuses;

namespace VestAlign.Domain.Embeddings;

/// <summary>
/// A chunk's id, <c>&lt;ticker&gt;:&lt;document hash prefix&gt;:&lt;section&gt;:&lt;index&gt;</c> (ADR-0009), e.g.
/// <c>VTI:0a1b2c3d4e5f:PrincipalRisks:2</c>. The index counts from 0 within the section.
/// </summary>
public sealed record ChunkId
{
    public static readonly Error Invalid = new(
        "Embeddings.ChunkIdInvalid",
        "A chunk id is a ticker, a 12-character document hash prefix, a section name and an index, separated by colons.",
        ErrorType.Validation);

    private ChunkId(Ticker ticker, string hashPrefix, SectionKind section, int index)
    {
        Ticker = ticker;
        HashPrefix = hashPrefix;
        Section = section;
        Index = index;
    }

    public Ticker Ticker { get; }

    public string HashPrefix { get; }

    public SectionKind Section { get; }

    public int Index { get; }

    public static ChunkId For(Ticker ticker, DocumentHash hash, SectionKind section, int index)
    {
        ArgumentNullException.ThrowIfNull(ticker);
        ArgumentNullException.ThrowIfNull(hash);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        return Enum.IsDefined(section)
            ? new ChunkId(ticker, hash.Prefix, section, index)
            : throw new ArgumentOutOfRangeException(nameof(section));
    }

    /// <summary>Accepts only the canonical form that <see cref="ToString"/> writes.</summary>
    public static Result<ChunkId> Parse(string? value)
    {
        var parts = value?.Split(':');
        if (parts is not { Length: 4 }
            || Ticker.Create(parts[0]) is not { IsSuccess: true } ticker
            || parts[1] is not { Length: DocumentHash.PrefixLength } prefix
            || !prefix.All(char.IsAsciiHexDigitLower)
            || !parts[2].All(char.IsAsciiLetter)
            || !Enum.TryParse<SectionKind>(parts[2], ignoreCase: false, out var section)
            || !int.TryParse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture, out var index)
            || index.ToString(CultureInfo.InvariantCulture) != parts[3])
        {
            return Invalid;
        }

        return new ChunkId(ticker.Value, prefix, section, index);
    }

    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"{Ticker.Value}:{HashPrefix}:{Section}:{Index}");
}

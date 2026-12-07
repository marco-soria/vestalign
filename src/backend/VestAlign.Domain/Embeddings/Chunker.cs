using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Citations;
using VestAlign.Domain.Prospectuses;

namespace VestAlign.Domain.Embeddings;

/// <summary>One chunk of a prospectus section: its id and its text (never stored; recomputed from the section).</summary>
public sealed record Chunk(ChunkId Id, string Text)
{
    /// <summary>The fingerprint of <see cref="Text"/>, stored with the chunk's vector instead of the text.</summary>
    public string Fingerprint => ChunkFingerprint.Of(Text);
}

/// <summary>
/// Cuts prospectus sections into chunks, pure and deterministic (ADR-0009). Each paragraph (text between blank lines) is
/// normalized like a citation excerpt; paragraphs are packed into chunks of at most the policy's length, joined by a
/// blank line. A paragraph that is too long is cut at sentence ends (<c>.</c>, <c>?</c> or <c>!</c> before a space),
/// a sentence that is too long at spaces, and a single token that is too long every N characters (never inside a
/// surrogate pair). The pieces of a cut paragraph form their own chunks: they are not joined with other paragraphs.
/// </summary>
public static partial class Chunker
{
    /// <summary>
    /// The chunks of the policy's sections, in policy order; sections absent from <paramref name="sections"/> or blank
    /// give none.
    /// </summary>
    public static IReadOnlyList<Chunk> Chunk(
        ChunkingPolicy policy, Ticker ticker, DocumentHash hash, IReadOnlyDictionary<SectionKind, string> sections)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(sections);
        ArgumentOutOfRangeException.ThrowIfLessThan(policy.MaxChunkLength, 2);

        var chunks = new List<Chunk>();
        foreach (var section in policy.Sections)
        {
            if (!sections.TryGetValue(section, out var text))
            {
                continue;
            }

            var index = 0;
            foreach (var piece in Pack(Paragraphs(text), Level.Paragraph, policy.MaxChunkLength))
            {
                chunks.Add(new Chunk(ChunkId.For(ticker, hash, section, index++), piece));
            }
        }

        return chunks;
    }

    private enum Level
    {
        Paragraph,
        Sentence,
        Word,
    }

    private static IEnumerable<string> Paragraphs(string text) =>
        BlankLine().Split(text.Replace("\r\n", "\n", StringComparison.Ordinal))
            .Select(ExcerptBuilder.Normalize)
            .Where(paragraph => paragraph.Length > 0);

    /// <summary>Greedily joins the pieces (cut further when one is too long) into chunks of at most <paramref name="max"/>.</summary>
    private static List<string> Pack(IEnumerable<string> pieces, Level level, int max)
    {
        var separator = level == Level.Paragraph ? "\n\n" : " ";
        var chunks = new List<string>();
        var current = new StringBuilder();
        foreach (var piece in pieces)
        {
            if (current.Length > 0 && current.Length + separator.Length + piece.Length <= max)
            {
                current.Append(separator).Append(piece);
                continue;
            }

            Flush(chunks, current);
            if (piece.Length <= max)
            {
                current.Append(piece);
            }
            else
            {
                chunks.AddRange(Cut(piece, level, max));
            }
        }

        Flush(chunks, current);
        return chunks;
    }

    private static void Flush(List<string> chunks, StringBuilder current)
    {
        if (current.Length > 0)
        {
            chunks.Add(current.ToString());
            current.Clear();
        }
    }

    private static List<string> Cut(string piece, Level level, int max) => level switch
    {
        Level.Paragraph => Pack(SentenceEnd().Split(piece), Level.Sentence, max),
        Level.Sentence => Pack(piece.Split(' '), Level.Word, max),
        _ => HardCut(piece, max),
    };

    private static List<string> HardCut(string token, int max)
    {
        var parts = new List<string>();
        for (var start = 0; start < token.Length;)
        {
            var length = Math.Min(max, token.Length - start);
            if (start + length < token.Length && char.IsHighSurrogate(token[start + length - 1]))
            {
                length--;
            }

            parts.Add(token.Substring(start, length));
            start += length;
        }

        return parts;
    }

    [GeneratedRegex(@"\n[ \t]*\n\s*")]
    private static partial Regex BlankLine();

    /// <summary>The space after a sentence end; the split keeps the punctuation with its sentence.</summary>
    [GeneratedRegex(@"(?<=[.?!]) ")]
    private static partial Regex SentenceEnd();
}

/// <summary>
/// The first 16 hex characters of the SHA-256 of a chunk's text (UTF-8, as the chunker normalized it). A seed vector
/// counts only while its fingerprint matches the chunk rebuilt now: a change of the normalization or the cut rules moves
/// chunk boundaries without changing the document hash, and must not attach a vector to other text.
/// </summary>
public static class ChunkFingerprint
{
    public const int Length = 16;

    public static string Of(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..Length];
    }

    public static bool IsValid(string? value) => value is { Length: Length } && value.All(char.IsAsciiHexDigitLower);
}

/// <summary>A stored chunk vector's identity: its chunk id and its text fingerprint.</summary>
public sealed record StoredChunk(string Id, string Fingerprint);

/// <summary>The query-time rule for stored chunk vectors (ADR-0009, Brief #17).</summary>
public static class UsableChunks
{
    /// <summary>
    /// The ids of the stored chunks that match a chunk rebuilt now from the current documents with the current policy:
    /// same id (so the same ticker, current document hash prefix, section and index) and same text fingerprint.
    /// </summary>
    public static IReadOnlySet<string> Ids(IEnumerable<Chunk> rebuilt, IEnumerable<StoredChunk> stored)
    {
        ArgumentNullException.ThrowIfNull(rebuilt);
        ArgumentNullException.ThrowIfNull(stored);
        var current = rebuilt.ToDictionary(c => c.Id.ToString(), c => c.Fingerprint, StringComparer.Ordinal);
        return stored
            .Where(s => current.TryGetValue(s.Id, out var fingerprint) && fingerprint == s.Fingerprint)
            .Select(s => s.Id)
            .ToHashSet(StringComparer.Ordinal);
    }
}

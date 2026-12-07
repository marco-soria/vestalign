using System.Text.RegularExpressions;

namespace VestAlign.Domain.Citations;

/// <summary>An excerpt of a section, and whether it was cut (then it ends with <see cref="ExcerptBuilder.Ellipsis"/>).</summary>
public readonly record struct Excerpt(string Text, bool Truncated);

/// <summary>
/// The excerpt rule of baseline 5 item 5, pure and deterministic: normalize whitespace, keep the text whole when it fits,
/// else cut at the last sentence end at or before the limit (when that keeps enough), else at the last space, and append
/// an ellipsis. Only a single token longer than the limit is cut inside a word, never inside a surrogate pair.
/// </summary>
public static partial class ExcerptBuilder
{
    public const string Ellipsis = "…";

    public static Excerpt Build(string text, int limit, int minimumSentenceKeep)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);

        var normalized = Normalize(text);
        if (normalized.Length <= limit)
        {
            return new Excerpt(normalized, false);
        }

        var sentenceEnd = LastSentenceEnd(normalized, limit);
        var cut = sentenceEnd >= minimumSentenceKeep ? sentenceEnd : normalized.LastIndexOf(' ', limit);
        if (cut <= 0)
        {
            cut = char.IsHighSurrogate(normalized[limit - 1]) ? limit - 1 : limit;
        }

        return new Excerpt(normalized[..cut] + Ellipsis, true);
    }

    /// <summary>Joins words split by a line-end hyphen, collapses every whitespace run to one space and trims.</summary>
    public static string Normalize(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Whitespace().Replace(LineEndHyphen().Replace(text, "$1$2"), " ").Trim();
    }

    /// <summary>The length up to and including the last <c>.</c>, <c>?</c> or <c>!</c> followed by a space, at or before the limit; -1 when none.</summary>
    private static int LastSentenceEnd(string text, int limit)
    {
        for (var space = limit; space > 0; space--)
        {
            if (text[space] == ' ' && text[space - 1] is '.' or '?' or '!')
            {
                return space;
            }
        }

        return -1;
    }

    /// <summary>A hyphen that ends a line between two letters: the word was split by the PDF layout.</summary>
    [GeneratedRegex(@"(\p{L})-[ \t]*\r?\n\s*(\p{L})")]
    private static partial Regex LineEndHyphen();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}

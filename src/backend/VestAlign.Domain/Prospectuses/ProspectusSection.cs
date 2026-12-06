namespace VestAlign.Domain.Prospectuses;

/// <summary>The text of one N-1A section; <see cref="IsTruncated"/> when the extracted text was cut at the limit.</summary>
public sealed record ProspectusSection
{
    /// <summary>Sections are short in a summary prospectus; longer text is cut and flagged by the splitter.</summary>
    public const int MaxTextLength = 20_000;

    public ProspectusSection(SectionKind kind, int ordinal, string text, bool isTruncated)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(text.Length, MaxTextLength, nameof(text));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ordinal);
        Kind = kind;
        Ordinal = ordinal;
        Text = text;
        IsTruncated = isTruncated;
    }

    public SectionKind Kind { get; private init; }

    /// <summary>1-based position in the document.</summary>
    public int Ordinal { get; private init; }

    public string Text { get; private init; }

    public bool IsTruncated { get; private init; }
}

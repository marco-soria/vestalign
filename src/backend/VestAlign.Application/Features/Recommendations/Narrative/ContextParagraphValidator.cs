using System.Text.RegularExpressions;

namespace VestAlign.Application.Features.Recommendations.Narrative;

/// <summary>
/// The output rules of a context paragraph (ADR-0010), used by the offline tool on every attempt and by the loader on
/// every entry. <see cref="Validate"/> returns the codes of the broken rules, never the text; empty means valid. Fund
/// names are forbidden as full names (case-insensitive), so ordinary words such as "total" or "index" pass; tickers are
/// forbidden as whole words, case-sensitive, as they are written. Profile words match by stem; advice and audience
/// words ("investor") as whole words; all case-insensitive.
/// </summary>
public sealed partial class ContextParagraphValidator
{
    public const int MinLength = 200;
    public const int MaxLength = 700;
    public const int MinSentences = 2;
    public const int MaxSentences = 4;

    private static readonly string[] MarkupTokens = ["<", ">", "*", "#", "`", "[", "]"];
    private static readonly Regex Brand = WholeWords(["Vanguard"]);
    private static readonly Regex AdviceWords = WholeWords(
        ["should", "recommend", "buy", "sell", "guarantee", "guaranteed", "suitable", "suitability", "appropriate", "ideal", "aligns",
            "attractive", "prefer", "prefers", "preferred"]);
    private static readonly Regex AudienceWords = WholeWords(["investor", "investors"]);

    private readonly string[] _fundNames;
    private readonly Regex? _tickers;

    public ContextParagraphValidator(IEnumerable<string> fundNames, IEnumerable<string> tickers)
    {
        ArgumentNullException.ThrowIfNull(fundNames);
        ArgumentNullException.ThrowIfNull(tickers);
        _fundNames = [.. fundNames.Where(n => !string.IsNullOrWhiteSpace(n)).Distinct(StringComparer.OrdinalIgnoreCase)];
        string[] tickerList = [.. tickers.Where(t => !string.IsNullOrWhiteSpace(t)).Distinct(StringComparer.Ordinal)];
        _tickers = tickerList.Length == 0
            ? null
            : new Regex($@"\b(?:{string.Join('|', tickerList.Select(Regex.Escape))})\b", RegexOptions.CultureInvariant);
    }

    public IReadOnlyList<string> Validate(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [ContextRules.Empty];
        }

        List<string> broken = [];
        Check(broken, text.Contains('\n', StringComparison.Ordinal) || text.Contains('\r', StringComparison.Ordinal), ContextRules.LineBreak);
        var sentences = SentenceEnd().Count(text.TrimEnd());
        Check(broken, sentences is < MinSentences or > MaxSentences, ContextRules.SentenceCount);
        Check(broken, text.Length is < MinLength or > MaxLength, ContextRules.Length);
        Check(broken, text.Any(char.IsDigit) || text.Contains('%', StringComparison.Ordinal), ContextRules.Digit);
        Check(broken, _tickers?.IsMatch(text) == true, ContextRules.Ticker);
        Check(broken, _fundNames.Any(n => text.Contains(n, StringComparison.OrdinalIgnoreCase)), ContextRules.FundName);
        Check(broken, Brand.IsMatch(text), ContextRules.Brand);
        Check(broken, ProfileWords().IsMatch(text), ContextRules.ProfileWord);
        Check(broken,
            MarkupTokens.Any(t => text.Contains(t, StringComparison.Ordinal)) || text.Contains("http", StringComparison.OrdinalIgnoreCase),
            ContextRules.Markup);
        Check(broken, AdviceWords.IsMatch(text), ContextRules.AdviceWord);
        Check(broken, AudienceWords.IsMatch(text), ContextRules.AudienceWord);
        return broken;
    }

    private static void Check(List<string> broken, bool failed, string rule)
    {
        if (failed)
        {
            broken.Add(rule);
        }
    }

    private static Regex WholeWords(string[] words) =>
        new($@"\b(?:{string.Join('|', words.Select(Regex.Escape))})\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    // Stems catch every form ("moderately", "aggressively"); "balanced" stays a whole word, so "balance" passes.
    [GeneratedRegex(@"\b(?:conservativ|moderat|aggressiv)\w*|\b(?:balanced|risk level)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ProfileWords();

    // A sentence ends at '.', '!' or '?' followed by whitespace or the end of the text.
    [GeneratedRegex(@"[.!?](?=\s|$)", RegexOptions.CultureInvariant)]
    private static partial Regex SentenceEnd();
}

/// <summary>The stable codes of <see cref="ContextParagraphValidator"/>'s rules, reported by the tool and the loader.</summary>
public static class ContextRules
{
    public const string Empty = "Context.Empty";
    public const string LineBreak = "Context.LineBreak";
    public const string SentenceCount = "Context.SentenceCount";
    public const string Length = "Context.Length";
    public const string Digit = "Context.Digit";
    public const string Ticker = "Context.Ticker";
    public const string FundName = "Context.FundName";
    public const string Brand = "Context.Brand";
    public const string ProfileWord = "Context.ProfileWord";
    public const string Markup = "Context.Markup";
    public const string AdviceWord = "Context.AdviceWord";
    public const string AudienceWord = "Context.AudienceWord";
}

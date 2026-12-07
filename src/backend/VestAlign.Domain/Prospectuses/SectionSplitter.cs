using System.Text;

namespace VestAlign.Domain.Prospectuses;

/// <summary>The sections found in a summary prospectus, the kinds not found and the warnings.</summary>
public sealed record SplitResult(
    IReadOnlyList<ProspectusSection> Sections, IReadOnlyList<SectionKind> Missing, IReadOnlyList<ProspectusWarning> Warnings);

/// <summary>
/// Splits the page texts of a summary prospectus into its N-1A sections. A heading is a whole line equal to one of the
/// variants in <see cref="Headings"/> (case-insensitive, surrounding blanks and a trailing colon or period ignored).
/// Blank lines and text before the first heading are ignored. A heading of a kind already found is ordinary text (e.g. "Annual Total
/// Returns" inside "Performance"). A heading with no text under it does not count as found.
/// </summary>
public static class SectionSplitter
{
    /// <summary>The one heading table (VA-R-003). Add a variant here when a real layout needs it, with a synthetic test.</summary>
    public static readonly IReadOnlyList<(SectionKind Kind, string[] Variants)> Headings =
    [
        (SectionKind.InvestmentObjective, ["Investment Objective", "Investment Objectives"]),
        (SectionKind.FeesAndExpenses, ["Fees and Expenses", "Fees and Expenses of the Fund"]),
        (SectionKind.PortfolioTurnover, ["Portfolio Turnover"]),
        (SectionKind.PrincipalInvestmentStrategies, ["Principal Investment Strategies", "Principal Investment Strategy", "Primary Investment Strategies"]),
        (SectionKind.PrincipalRisks, ["Principal Risks", "Principal Risks of Investing in the Fund"]),
        (SectionKind.Performance, ["Performance", "Annual Total Returns"]),
        (SectionKind.InvestmentAdvisor, ["Investment Advisor", "Investment Adviser", "Investment Advisors", "Investment Advisers"]),
        (SectionKind.PortfolioManagers, ["Portfolio Managers", "Portfolio Manager"]),
        (SectionKind.PurchaseAndSale, ["Purchase and Sale of Fund Shares", "Purchase and Sale of Shares"]),
        (SectionKind.TaxInformation, ["Tax Information"]),
        (SectionKind.FinancialIntermediaries, ["Payments to Financial Intermediaries", "Payments to Broker-Dealers and Other Financial Intermediaries"]),
    ];

    private static readonly Dictionary<string, SectionKind> ByHeading = Headings
        .SelectMany(h => h.Variants.Select(v => (Variant: v, h.Kind)))
        .ToDictionary(x => x.Variant, x => x.Kind, StringComparer.OrdinalIgnoreCase);

    public static SplitResult Split(IEnumerable<string> pageTexts)
    {
        ArgumentNullException.ThrowIfNull(pageTexts);
        var bodies = new List<(SectionKind Kind, StringBuilder Text)>();
        StringBuilder? current = null;
        foreach (var line in pageTexts.SelectMany(page => (page ?? "").Split('\n')))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            if (HeadingKind(line) is { } kind && bodies.TrueForAll(b => b.Kind != kind))
            {
                current = new StringBuilder();
                bodies.Add((kind, current));
            }
            else
            {
                current?.AppendLine(line.TrimEnd());
            }
        }

        var sections = new List<ProspectusSection>();
        foreach (var (kind, body) in bodies)
        {
            var text = body.ToString().Trim();
            if (text.Length == 0)
            {
                continue;
            }

            var truncated = text.Length > ProspectusSection.MaxTextLength;
            sections.Add(new ProspectusSection(
                kind, sections.Count + 1, truncated ? text[..ProspectusSection.MaxTextLength] : text, truncated));
        }

        return new SplitResult(sections, ProspectusWarning.Missing(sections), ProspectusWarning.For(sections));
    }

    private static SectionKind? HeadingKind(string line)
    {
        var candidate = string.Join(' ', line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).TrimEnd(':', '.');
        return ByHeading.TryGetValue(candidate, out var kind) ? kind : null;
    }
}

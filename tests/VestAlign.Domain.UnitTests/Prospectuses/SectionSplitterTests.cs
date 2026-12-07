using VestAlign.Domain.Prospectuses;

namespace VestAlign.Domain.UnitTests.Prospectuses;

// Synthetic text only: no Vanguard prospectus text in the repo (ADR-0007).
public sealed class SectionSplitterTests
{
    private static readonly string[] AllHeadings =
    [
        "Investment Objective", "Fees and Expenses", "Portfolio Turnover", "Principal Investment Strategies",
        "Principal Risks", "Performance", "Investment Advisor", "Portfolio Managers", "Purchase and Sale of Fund Shares",
        "Tax Information", "Payments to Financial Intermediaries",
    ];

    [Fact]
    public void Split_EveryStandardHeading_FindsElevenSectionsInOrder()
    {
        var page = string.Join('\n', AllHeadings.Select(h => $"{h}\nBody of {h}."));

        var result = SectionSplitter.Split([page]);

        Assert.Equal(Enum.GetValues<SectionKind>(), result.Sections.Select(s => s.Kind));
        Assert.Equal(Enumerable.Range(1, 11), result.Sections.Select(s => s.Ordinal));
        Assert.Equal("Body of Principal Risks.", result.Sections.Single(s => s.Kind == SectionKind.PrincipalRisks).Text);
        Assert.Empty(result.Missing);
        Assert.Empty(result.Warnings);
    }

    [Theory]
    [InlineData("Portfolio Manager", SectionKind.PortfolioManagers)]
    [InlineData("PORTFOLIO MANAGERS", SectionKind.PortfolioManagers)]
    [InlineData("Annual Total Returns", SectionKind.Performance)]
    [InlineData("  Purchase   and Sale of Fund Shares: ", SectionKind.PurchaseAndSale)]
    [InlineData("Payments to Financial Intermediaries", SectionKind.FinancialIntermediaries)]
    [InlineData("Investment Adviser", SectionKind.InvestmentAdvisor)]
    [InlineData("Investment Objective.", SectionKind.InvestmentObjective)]
    public void Split_HeadingVariant_MapsToKind(string heading, SectionKind expected)
    {
        var result = SectionSplitter.Split([$"{heading}\nSome text."]);

        Assert.Equal(expected, Assert.Single(result.Sections).Kind);
    }

    [Fact]
    public void Split_HeadingWordsInsideASentence_AreBodyText()
    {
        var result = SectionSplitter.Split(["Principal Risks\nPerformance of the Fund may vary.\nTax Information is below."]);

        var section = Assert.Single(result.Sections);
        Assert.Equal("Performance of the Fund may vary.\nTax Information is below.", section.Text.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void Split_TextBeforeFirstHeading_IsIgnored()
    {
        var result = SectionSplitter.Split(["Fund Name Summary Prospectus\nCover text\nInvestment Objective\nGrowth."]);

        Assert.Equal("Growth.", Assert.Single(result.Sections).Text);
    }

    [Fact]
    public void Split_SecondHeadingOfAKindFound_IsBodyText()
    {
        var result = SectionSplitter.Split(["Performance\nBar chart.\nAnnual Total Returns\nTable."]);

        var section = Assert.Single(result.Sections);
        Assert.Equal(SectionKind.Performance, section.Kind);
        Assert.Contains("Annual Total Returns", section.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Split_SectionAcrossPagesAndEmptyPages_JoinsText()
    {
        var result = SectionSplitter.Split(["Principal Risks\nFirst page.", "", "   ", "Second page.\nTax Information\nTaxed."]);

        Assert.Equal("First page.\nSecond page.",
            result.Sections.Single(s => s.Kind == SectionKind.PrincipalRisks).Text.ReplaceLineEndings("\n"));
        Assert.Equal(2, result.Sections.Count);
    }

    [Fact]
    public void Split_MissingCitationSections_ReportsMissingKindsAndWarnings()
    {
        var result = SectionSplitter.Split(["Fees and Expenses\nLow.\nTax Information\nTaxed."]);

        Assert.Equal(9, result.Missing.Count);
        Assert.Contains(SectionKind.PrincipalRisks, result.Missing);
        Assert.Equal(
            [new ProspectusWarning(ProspectusErrors.CitationSectionMissing, SectionKind.InvestmentObjective),
             new ProspectusWarning(ProspectusErrors.CitationSectionMissing, SectionKind.PrincipalRisks)],
            result.Warnings);
    }

    [Fact]
    public void Split_HeadingWithoutText_CountsAsMissing()
    {
        var result = SectionSplitter.Split(["Investment Objective\n\nPrincipal Risks\nRisky."]);

        Assert.Equal(SectionKind.PrincipalRisks, Assert.Single(result.Sections).Kind);
        Assert.Contains(SectionKind.InvestmentObjective, result.Missing);
        Assert.Equal(1, result.Sections[0].Ordinal);
    }

    [Fact]
    public void Split_SectionOverLimit_TruncatesAndWarns()
    {
        var result = SectionSplitter.Split([$"Investment Objective\nGrowth.\nPrincipal Risks\n{new string('x', ProspectusSection.MaxTextLength + 5)}"]);

        var risks = result.Sections.Single(s => s.Kind == SectionKind.PrincipalRisks);
        Assert.True(risks.IsTruncated);
        Assert.Equal(ProspectusSection.MaxTextLength, risks.Text.Length);
        Assert.Equal([new ProspectusWarning(ProspectusErrors.SectionTruncated, SectionKind.PrincipalRisks)], result.Warnings);
    }

    [Fact]
    public void Split_NoPages_FindsNothing()
    {
        var result = SectionSplitter.Split([]);

        Assert.Empty(result.Sections);
        Assert.Equal(11, result.Missing.Count);
    }

    [Fact]
    public void Headings_EveryKind_HasOneEntryAndNoVariantRepeats()
    {
        Assert.Equal(Enum.GetValues<SectionKind>(), SectionSplitter.Headings.Select(h => h.Kind));
        var variants = SectionSplitter.Headings.SelectMany(h => h.Variants).ToList();
        Assert.Equal(variants.Count, variants.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }
}

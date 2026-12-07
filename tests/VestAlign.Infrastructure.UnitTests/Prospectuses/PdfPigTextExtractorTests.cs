using VestAlign.Domain.Prospectuses;
using VestAlign.Infrastructure.Prospectuses;
using VestAlign.Tests.Shared;

namespace VestAlign.Infrastructure.UnitTests.Prospectuses;

// Real PDFs built with PdfPig's document builder from invented text, extracted and split (VA-R-003: two layouts).
public sealed class PdfPigTextExtractorTests
{
    private readonly PdfPigTextExtractor _extractor = new();

    [Fact]
    public void Extract_EtfLayout_SplitsIntoEveryKind()
    {
        var pages = _extractor.ExtractPages(SyntheticProspectusPdf.Build(SyntheticProspectusPdf.EtfLines)).Value;

        var split = SectionSplitter.Split(pages);

        Assert.Equal(3, pages.Count);
        Assert.Equal(Enum.GetValues<SectionKind>(), split.Sections.Select(s => s.Kind));
        Assert.Equal("An investment in the Fund could lose money.\nStock market risk is the main risk.",
            split.Sections.Single(s => s.Kind == SectionKind.PrincipalRisks).Text.ReplaceLineEndings("\n"));
        Assert.Empty(split.Warnings);
    }

    [Fact]
    public void Extract_MutualFundLayout_SplitsIntoEveryKindAndKeepsSubheadingInPerformance()
    {
        var pages = _extractor.ExtractPages(SyntheticProspectusPdf.Build(SyntheticProspectusPdf.MutualFundLines, linesPerPage: 7)).Value;

        var split = SectionSplitter.Split(pages);

        Assert.Equal(Enum.GetValues<SectionKind>(), split.Sections.Select(s => s.Kind));
        Assert.Contains("Annual Total Returns", split.Sections.Single(s => s.Kind == SectionKind.Performance).Text, StringComparison.Ordinal);
        Assert.Empty(split.Missing);
    }

    [Fact]
    public void Extract_WithoutPrincipalRisks_ReportsCitationWarning()
    {
        var pages = _extractor.ExtractPages(
            SyntheticProspectusPdf.Build(SyntheticProspectusPdf.WithoutPrincipalRisks(SyntheticProspectusPdf.EtfLines))).Value;

        var split = SectionSplitter.Split(pages);

        Assert.Equal([SectionKind.PrincipalRisks], split.Missing);
        Assert.Equal([new ProspectusWarning(ProspectusErrors.CitationSectionMissing, SectionKind.PrincipalRisks)], split.Warnings);
    }

    [Theory]
    [InlineData("%PDF-1.7 truncated garbage")]
    [InlineData("not a pdf at all")]
    public void Extract_Malformed_ReturnsUnreadable(string content)
    {
        var result = _extractor.ExtractPages(System.Text.Encoding.ASCII.GetBytes(content));

        Assert.Equal(ProspectusErrors.Unreadable, result.Error);
    }
}

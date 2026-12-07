using VestAlign.Domain.Citations;
using VestAlign.Domain.Prospectuses;

namespace VestAlign.Domain.UnitTests.Citations;

public sealed class CitationTests
{
    private const string Url = "https://example.test/summary.pdf";
    private static readonly CitationDocument Document = new(Guid.CreateVersion7(), "0123456789ab", DateTimeOffset.UnixEpoch, 4, "Uploaded");

    [Fact]
    public void V1_SectionsLimitsAndVersion_MatchBaseline()
    {
        Assert.Equal((1, 500, 200), (CitationPolicies.V1.Version, CitationPolicies.V1.ExcerptLimit, CitationPolicies.V1.MinimumSentenceKeep));
        Assert.Equal([SectionKind.InvestmentObjective, SectionKind.PrincipalRisks], CitationPolicies.V1.Sections);
        Assert.Same(CitationPolicies.V1, CitationPolicies.Current);
    }

    [Fact]
    public void For_NoDocument_ProspectusNotIngestedWithLinkOnly()
    {
        var citations = Citation.For(CitationPolicies.V1, Url, null);

        Assert.Equal(
            [
                new Citation(SectionKind.InvestmentObjective, Citation.ProspectusNotIngested, null, false, null, Url),
                new Citation(SectionKind.PrincipalRisks, Citation.ProspectusNotIngested, null, false, null, Url),
            ],
            citations);
    }

    [Fact]
    public void For_BothSections_IncludedInPolicyOrder()
    {
        var document = new CitedDocument(Document, new Dictionary<SectionKind, string>
        {
            [SectionKind.PrincipalRisks] = "Stock  market\nrisk.",
            [SectionKind.InvestmentObjective] = "Growth.",
        });

        var citations = Citation.For(CitationPolicies.V1, Url, document);

        Assert.Equal(
            [
                new Citation(SectionKind.InvestmentObjective, Citation.Included, "Growth.", false, Document, Url),
                new Citation(SectionKind.PrincipalRisks, Citation.Included, "Stock market risk.", false, Document, Url),
            ],
            citations);
    }

    [Fact]
    public void For_SectionMissing_SectionMissingForThatSectionOnly()
    {
        var document = new CitedDocument(Document, new Dictionary<SectionKind, string> { [SectionKind.InvestmentObjective] = "Growth." });

        var citations = Citation.For(CitationPolicies.V1, Url, document);

        Assert.Equal(Citation.Included, citations[0].Status);
        Assert.Equal(new Citation(SectionKind.PrincipalRisks, Citation.SectionMissing, null, false, Document, Url), citations[1]);
    }

    [Fact]
    public void For_LongSection_TruncatedExcerptOfLimitPlusEllipsis()
    {
        var document = new CitedDocument(Document, new Dictionary<SectionKind, string>
        {
            [SectionKind.InvestmentObjective] = new string('x', 900),
            [SectionKind.PrincipalRisks] = "Risk.",
        });

        var citation = Citation.For(CitationPolicies.V1, Url, document)[0];

        Assert.True(citation.Truncated);
        Assert.Equal(501, citation.Excerpt!.Length);
    }

    [Theory]
    [InlineData(true, "https://example.test/a.pdf")]
    [InlineData(false, "Uploaded")]
    public void SourceOf_FetchedOrUploaded_UrlOrUploaded(bool fetched, string expected)
    {
        var source = fetched ? ProspectusSource.Fetched("https://example.test/a.pdf") : ProspectusSource.Uploaded;

        Assert.Equal(expected, CitationDocument.SourceOf(source));
    }
}

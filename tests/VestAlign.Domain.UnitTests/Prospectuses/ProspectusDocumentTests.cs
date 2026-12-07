using VestAlign.Domain.Catalog;
using VestAlign.Domain.Prospectuses;

namespace VestAlign.Domain.UnitTests.Prospectuses;

public sealed class ProspectusDocumentTests
{
    private static readonly DocumentHash Hash = DocumentHash.Of("%PDF-1.7 synthetic"u8);
    private static readonly DateTimeOffset At = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_ValidSections_IsCurrentWithMissingKindsAndWarnings()
    {
        var document = ProspectusDocument.Create(
            InstrumentId.New(), Hash, ProspectusSource.Fetched("https://personal1.vanguard.com/pub/Pdf/sp970.pdf"), 4, At,
            [new ProspectusSection(SectionKind.InvestmentObjective, 1, "Growth.", false)]);

        Assert.True(document.IsCurrent);
        Assert.Equal(10, document.MissingKinds.Count);
        Assert.Equal([new ProspectusWarning(ProspectusErrors.CitationSectionMissing, SectionKind.PrincipalRisks)], document.Warnings);
        Assert.Equal(ProspectusSourceKind.Fetched, document.Source.Kind);
    }

    [Fact]
    public void Create_TwoSectionsOfOneKind_Throws()
    {
        ProspectusSection[] sections =
        [
            new(SectionKind.PrincipalRisks, 1, "A.", false),
            new(SectionKind.PrincipalRisks, 2, "B.", false),
        ];

        Assert.Throws<ArgumentException>(() =>
            ProspectusDocument.Create(InstrumentId.New(), Hash, ProspectusSource.Uploaded, 1, At, sections));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Section_EmptyText_Throws(string text) =>
        Assert.ThrowsAny<ArgumentException>(() => new ProspectusSection(SectionKind.TaxInformation, 1, text, false));

    [Fact]
    public void Section_TextOverLimit_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ProspectusSection(SectionKind.TaxInformation, 1, new string('x', ProspectusSection.MaxTextLength + 1), false));

    [Fact]
    public void MarkNotCurrent_ThenMarkCurrent_SwitchesFlag()
    {
        var document = ProspectusDocument.Create(InstrumentId.New(), Hash, ProspectusSource.Uploaded, 1, At, []);

        document.MarkNotCurrent();
        var afterNotCurrent = document.IsCurrent;
        document.MarkCurrent();

        Assert.Equal((false, true), (afterNotCurrent, document.IsCurrent));
    }

    [Fact]
    public void DocumentHash_Of_IsLowerHexSha256WithPrefix()
    {
        var hash = DocumentHash.Of("abc"u8);

        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", hash.Value);
        Assert.Equal("ba7816bf8f01", hash.Prefix);
        Assert.Equal(hash, DocumentHash.FromStored(hash.Value));
    }

    [Theory]
    [InlineData("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD")]
    [InlineData("ba78")]
    public void DocumentHash_FromStoredMalformed_Throws(string value) =>
        Assert.Throws<ArgumentException>(() => DocumentHash.FromStored(value));
}

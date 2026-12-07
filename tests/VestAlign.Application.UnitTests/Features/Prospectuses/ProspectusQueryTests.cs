using VestAlign.Application.Features.Prospectuses.GetProspectus;
using VestAlign.Application.Features.Prospectuses.GetProspectusSection;
using VestAlign.Application.UnitTests.Features.Catalog;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;
using VestAlign.Domain.Prospectuses;

namespace VestAlign.Application.UnitTests.Features.Prospectuses;

// FakeCatalogReadService knows VBIAX only.
public sealed class ProspectusQueryTests
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private readonly FakeProspectusReadService _read = new();
    private readonly FakeCatalogReadService _catalog = new(Manifests.First);

    [Theory]
    [InlineData("VTI", "Instrument.NotFound")]
    [InlineData("bad!", "Instrument.NotFound")]
    [InlineData("VBIAX", "Prospectus.NotIngested")]
    public async Task GetProspectus_NoCurrentDocument_ReturnsNotFoundCode(string ticker, string code)
    {
        var result = await new GetProspectusQueryHandler(_read, _catalog).Handle(new GetProspectusQuery(ticker), _ct);

        Assert.Equal((code, ErrorType.NotFound), (result.Error!.Code, result.Error.Type));
    }

    [Fact]
    public async Task GetProspectus_Ingested_ReturnsMetadataWithLengths()
    {
        _read.Current["VBIAX"] = Document();

        var result = await new GetProspectusQueryHandler(_read, _catalog).Handle(new GetProspectusQuery("VBIAX"), _ct);

        Assert.Equal([(SectionKind.PrincipalRisks, 6)], result.Value.Sections.Select(s => (s.Kind, s.Length)));
    }

    [Theory]
    [InlineData("principalrisks", null)]
    [InlineData("TaxInformation", "Prospectus.SectionNotFound")]
    [InlineData("4", "Prospectus.SectionNotFound")]
    [InlineData("Nope", "Prospectus.SectionNotFound")]
    public async Task GetSection_Kind_ReturnsTextOrSectionNotFound(string kind, string? code)
    {
        _read.Current["VBIAX"] = Document();

        var result = await new GetProspectusSectionQueryHandler(_read, _catalog).Handle(new GetProspectusSectionQuery("VBIAX", kind), _ct);

        Assert.Equal(code, result.Error?.Code);
        if (code is null)
        {
            Assert.Equal("Risky.", result.Value.Text);
        }
    }

    [Fact]
    public async Task GetSection_NotIngested_ReturnsNotIngested()
    {
        var result = await new GetProspectusSectionQueryHandler(_read, _catalog)
            .Handle(new GetProspectusSectionQuery("VBIAX", "PrincipalRisks"), _ct);

        Assert.Equal(ProspectusErrors.NotIngested, result.Error);
    }

    private static ProspectusDocument Document() => ProspectusDocument.Create(
        InstrumentId.New(), DocumentHash.Of("x"u8), ProspectusSource.Uploaded, 1, DateTimeOffset.UnixEpoch,
        [new ProspectusSection(SectionKind.PrincipalRisks, 1, "Risky.", false)]);
}

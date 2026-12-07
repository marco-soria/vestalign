using VestAlign.Application.Common.Paging;
using VestAlign.Application.Features.Catalog;
using VestAlign.Application.Features.Catalog.GetInstrument;
using VestAlign.Application.Features.Catalog.ListInstruments;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;

namespace VestAlign.Application.UnitTests.Features.Catalog;

public sealed class InstrumentQueryTests
{
    private static readonly ListInstrumentsQueryValidator Validator = new();
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public void Validate_Defaults_ReturnsNoErrors()
    {
        Assert.Empty(Validator.Validate(new ListInstrumentsQuery(new PagedRequest())));
    }

    [Theory]
    [InlineData("ticker")]
    [InlineData("-expenseRatio")]
    [InlineData("riskLevel")]
    public void Validate_WhitelistedSort_ReturnsNoErrors(string sort)
    {
        Assert.Empty(Validator.Validate(new ListInstrumentsQuery(new PagedRequest(Sort: sort), "Equity", 5)));
    }

    [Theory]
    [InlineData("assetClass", "Catalog.AssetClassInvalid")]
    [InlineData("maxRiskLevel", "Suitability.RiskLevelOutOfRange")]
    [InlineData("sort", PagedRequest.SortInvalidCode)]
    public void Validate_InvalidCriterion_ReturnsThatField(string field, string code)
    {
        var query = field switch
        {
            "assetClass" => new ListInstrumentsQuery(new PagedRequest(), AssetClass: "1"),
            "maxRiskLevel" => new ListInstrumentsQuery(new PagedRequest(), MaxRiskLevel: 6),
            _ => new ListInstrumentsQuery(new PagedRequest(Sort: "name")),
        };

        var error = Assert.Single(Validator.Validate(query));

        Assert.Equal((field, code), (error.Field, error.Code));
    }

    [Fact]
    public async Task List_NoSort_SortsByTickerAndCarriesAttributionAndDisclaimer()
    {
        var catalog = new FakeCatalogReadService(Manifests.First);

        var page = (await new ListInstrumentsQueryHandler(catalog).Handle(
            new ListInstrumentsQuery(new PagedRequest(), "Equity", 4, Active: false), _ct)).Value;

        Assert.Equal(new SortOrder("ticker", false), catalog.LastList!.Value.Sort);
        Assert.Equal(new InstrumentFilter(AssetClass.Equity, 4, false), catalog.LastList!.Value.Filter);
        Assert.Equal((Manifests.First, CatalogAttribution.For(Manifests.First), Disclaimer.Text), (page.SnapshotDate, page.Attribution, page.Disclaimer));
    }

    [Fact]
    public async Task Get_KnownTicker_ReturnsDetailWithPolicyHorizonAndVersion()
    {
        var versioned = (await new GetInstrumentQueryHandler(new FakeCatalogReadService(Manifests.First))
            .Handle(new GetInstrumentQuery("VBIAX"), _ct)).Value;

        Assert.Equal((5, Disclaimer.Text, "7"), (versioned.Instrument.MinimumHorizonYears, versioned.Instrument.Disclaimer, versioned.Version));
    }

    [Theory]
    [InlineData("VTI")]
    [InlineData("not-a-ticker")]
    public async Task Get_UnknownOrMalformedTicker_FailsWithNotFound(string ticker)
    {
        var result = await new GetInstrumentQueryHandler(new FakeCatalogReadService(Manifests.First))
            .Handle(new GetInstrumentQuery(ticker), _ct);

        Assert.Equal(Instrument.NotFound, result.Error);
    }
}

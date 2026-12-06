using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;

namespace VestAlign.Domain.UnitTests.Catalog;

public sealed class InstrumentTests
{
    private static readonly Ticker Vbiax = Ticker.Create("VBIAX").Value;
    private static readonly DateOnly First = new(2026, 12, 5);
    private static readonly DateOnly Next = new(2027, 3, 1);

    [Fact]
    public void AttributesCreate_ManifestValues_Succeeds()
    {
        var attributes = TestInstruments.Vbiax().Value;

        Assert.Equal((0.07m, 3, 60m), (attributes.ExpenseRatioPercent, attributes.RiskLevel, attributes.EquitySharePercent));
    }

    [Theory]
    [InlineData("vanguardFundId", "Catalog.FundIdInvalid")]
    [InlineData("name", InstrumentAttributes.RequiredCode)]
    [InlineData("expenseRatioPercent", "Catalog.ExpenseRatioOutOfRange")]
    [InlineData("vanguardRiskLevel", "Suitability.RiskLevelOutOfRange")]
    [InlineData("minimumInitialInvestmentUsd", InstrumentAttributes.NegativeMinimumCode)]
    [InlineData("equitySharePercent", "Suitability.EquityShareOutOfRange")]
    [InlineData("profileUrl", "Catalog.UrlInvalid")]
    [InlineData("literatureUrl", InstrumentAttributes.UrlHostNotAllowedCode)]
    [InlineData("summaryProspectusUrl", InstrumentAttributes.UrlHostNotAllowedCode)]
    public void AttributesCreate_OneFieldInvalid_FailsWithThatFieldAndCode(string field, string code)
    {
        var result = field switch
        {
            "vanguardFundId" => TestInstruments.Vbiax(fundId: "2"),
            "name" => TestInstruments.Vbiax(name: " "),
            "expenseRatioPercent" => TestInstruments.Vbiax(expenseRatio: 2m),
            "vanguardRiskLevel" => TestInstruments.Vbiax(riskLevel: 6),
            "minimumInitialInvestmentUsd" => TestInstruments.Vbiax(minimum: -1),
            "equitySharePercent" => TestInstruments.Vbiax(equityShare: 101m),
            "profileUrl" => TestInstruments.Vbiax(profileUrl: "http://investor.vanguard.com/x"),
            "literatureUrl" => TestInstruments.Vbiax(literatureUrl: "https://example.com/x"),
            // A page host is not enough: prospectuses come from personal1.vanguard.com only.
            _ => TestInstruments.Vbiax(prospectusUrl: "https://investor.vanguard.com/sp2.pdf"),
        };

        var error = Assert.Single(Assert.IsType<ValidationError>(result.Error).Errors);
        Assert.Equal((field, code), (error.Field, error.Code));
    }

    [Fact]
    public void AttributesCreate_EquityShareOutsideAllocationClass_FailsWithNotAllowed()
    {
        var result = TestInstruments.Vbiax(horizonClass: HorizonClass.BroadEquity, equityShare: 100m);

        Assert.Equal(InstrumentAttributes.EquityShareNotAllowedCode, Assert.Single(Assert.IsType<ValidationError>(result.Error).Errors).Code);
    }

    [Fact]
    public void AttributesCreate_AllocationWithoutEquityShare_Succeeds()
    {
        Assert.True(TestInstruments.Vbiax(equityShare: null).IsSuccess);
    }

    [Fact]
    public void AttributesCreate_TargetDateWithoutYear_FailsWithRequired()
    {
        var result = TestInstruments.Vbiax(horizonClass: HorizonClass.TargetDate, equityShare: null);

        Assert.Equal(InstrumentAttributes.TargetYearRequiredCode, Assert.Single(Assert.IsType<ValidationError>(result.Error).Errors).Code);
    }

    [Fact]
    public void AttributesCreate_YearOutsideTargetDate_FailsWithNotAllowed()
    {
        var result = TestInstruments.Vbiax(targetYear: 2030);

        Assert.Equal(InstrumentAttributes.TargetYearNotAllowedCode, Assert.Single(Assert.IsType<ValidationError>(result.Error).Errors).Code);
    }

    [Fact]
    public void AttributesCreate_SeveralFieldsInvalid_ReturnsEveryError()
    {
        var result = TestInstruments.Vbiax(fundId: "x", riskLevel: 0, minimum: -5);

        Assert.Equal(3, Assert.IsType<ValidationError>(result.Error).Errors.Count);
    }

    [Fact]
    public void Create_New_IsActiveWithSnapshotDate()
    {
        var instrument = Instrument.Create(Vbiax, TestInstruments.Vbiax().Value, First);

        Assert.True(instrument.IsActive);
        Assert.Equal(First, instrument.LastSnapshotDate);
    }

    [Fact]
    public void ApplySnapshot_ChangedExpenseRatio_UpdatesAndReportsChange()
    {
        var instrument = Instrument.Create(Vbiax, TestInstruments.Vbiax().Value, First);

        var changed = instrument.ApplySnapshot(TestInstruments.Vbiax(expenseRatio: 0.05m).Value, Next);

        Assert.True(changed);
        Assert.Equal((0.05m, Next), (instrument.Attributes.ExpenseRatioPercent, instrument.LastSnapshotDate));
    }

    [Fact]
    public void ApplySnapshot_SameAttributes_ReportsNoChangeButMovesSnapshotDate()
    {
        var instrument = Instrument.Create(Vbiax, TestInstruments.Vbiax().Value, First);

        var changed = instrument.ApplySnapshot(TestInstruments.Vbiax().Value, Next);

        Assert.False(changed);
        Assert.Equal(Next, instrument.LastSnapshotDate);
    }

    [Fact]
    public void ApplySnapshot_Deactivated_StaysInactive()
    {
        var instrument = Instrument.Create(Vbiax, TestInstruments.Vbiax().Value, First);
        instrument.Deactivate();

        instrument.ApplySnapshot(TestInstruments.Vbiax(expenseRatio: 0.05m).Value, Next);

        Assert.False(instrument.IsActive);
    }

    [Fact]
    public void Activate_Deactivated_IsActive()
    {
        var instrument = Instrument.Create(Vbiax, TestInstruments.Vbiax().Value, First);
        instrument.Deactivate();

        instrument.Activate();

        Assert.True(instrument.IsActive);
    }

    [Fact]
    public void CatalogAttribution_For_NamesDateAndNonAffiliation()
    {
        Assert.Equal(
            "Fund data: public Vanguard information as of 2026-12-05. VestAlign is not affiliated with or endorsed by The Vanguard Group.",
            CatalogAttribution.For(First));
    }
}

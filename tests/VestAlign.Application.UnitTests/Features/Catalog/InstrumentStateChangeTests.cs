using Microsoft.Extensions.Logging.Abstractions;
using VestAlign.Application.Abstractions.Persistence;
using VestAlign.Application.Features.Catalog;
using VestAlign.Application.Features.Catalog.ActivateInstrument;
using VestAlign.Application.Features.Catalog.DeactivateInstrument;
using VestAlign.Domain.Catalog;

namespace VestAlign.Application.UnitTests.Features.Catalog;

public sealed class InstrumentStateChangeTests
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private readonly FakeInstrumentRepository _instruments = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeCatalogCache _cache = new();
    private readonly InstrumentStateChange _stateChange;

    public InstrumentStateChangeTests()
    {
        _instruments.Add(Instrument.Create(Ticker.Create("VBIAX").Value, Manifests.Attributes(Manifests.Entry("VBIAX")), Manifests.First));
        _unitOfWork.OnSave = () => _instruments.Version++;
        _stateChange = new InstrumentStateChange(_instruments, _unitOfWork, _cache, NullLogger<InstrumentStateChange>.Instance);
    }

    private Task<Domain.Common.Result<string>> Deactivate(string ticker, string? version) =>
        new DeactivateInstrumentCommandHandler(_stateChange).Handle(new DeactivateInstrumentCommand(ticker, version), _ct);

    [Fact]
    public async Task Deactivate_CurrentVersion_SavesInvalidatesAndReturnsNewVersion()
    {
        var result = await Deactivate("VBIAX", "1");

        Assert.Equal("2", result.Value);
        Assert.False(_instruments.Get("VBIAX").IsActive);
        Assert.Equal((1, 1), (_unitOfWork.Saves, _cache.Invalidations));
    }

    [Fact]
    public async Task Activate_Inactive_MakesItActive()
    {
        _instruments.Get("VBIAX").Deactivate();

        var result = await new ActivateInstrumentCommandHandler(_stateChange).Handle(new ActivateInstrumentCommand("VBIAX", "1"), _ct);

        Assert.True(result.IsSuccess);
        Assert.True(_instruments.Get("VBIAX").IsActive);
    }

    [Fact]
    public async Task Activate_AlreadyActive_ReturnsSameVersionWithoutWrite()
    {
        var result = await new ActivateInstrumentCommandHandler(_stateChange).Handle(new ActivateInstrumentCommand("VBIAX", "1"), _ct);

        Assert.Equal("1", result.Value);
        Assert.Equal((0, 0), (_unitOfWork.Saves, _cache.Invalidations));
    }

    [Fact]
    public async Task Deactivate_StaleVersion_ReturnsVersionMismatchWithoutWrite()
    {
        var result = await Deactivate("VBIAX", "0");

        Assert.Equal(Instrument.VersionMismatch, result.Error);
        Assert.True(_instruments.Get("VBIAX").IsActive);
        Assert.Equal(0, _unitOfWork.Saves);
    }

    [Fact]
    public async Task Deactivate_StaleVersionAndAlreadyInactive_ReturnsVersionMismatch()
    {
        _instruments.Get("VBIAX").Deactivate();

        var result = await Deactivate("VBIAX", "0");

        Assert.Equal(Instrument.VersionMismatch, result.Error);
    }

    [Fact]
    public async Task Deactivate_MissingVersion_ReturnsVersionRequired()
    {
        var result = await Deactivate("VBIAX", null);

        Assert.Equal(Instrument.VersionRequired, result.Error);
    }

    [Fact]
    public async Task Deactivate_LostRaceOnSave_ReturnsVersionMismatchWithoutInvalidation()
    {
        _unitOfWork.OnSave = () => throw new ConcurrencyConflictException(new InvalidOperationException());

        var result = await Deactivate("VBIAX", "1");

        Assert.Equal(Instrument.VersionMismatch, result.Error);
        Assert.Equal(0, _cache.Invalidations);
    }

    [Theory]
    [InlineData("VTSAX")]
    [InlineData("not a ticker")]
    public async Task Deactivate_UnknownTicker_ReturnsNotFound(string ticker)
    {
        var result = await Deactivate(ticker, "1");

        Assert.Equal(Instrument.NotFound, result.Error);
    }
}

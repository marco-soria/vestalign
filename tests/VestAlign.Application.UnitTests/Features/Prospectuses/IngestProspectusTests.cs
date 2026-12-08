using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using VestAlign.Application.Features.Prospectuses;
using VestAlign.Application.Features.Prospectuses.IngestProspectus;
using VestAlign.Application.UnitTests.Features.Catalog;
using VestAlign.Application.UnitTests.Features.Exploration;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Prospectuses;

namespace VestAlign.Application.UnitTests.Features.Prospectuses;

public sealed class IngestProspectusTests
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private readonly FakeInstrumentRepository _instruments = new();
    private readonly FakeProspectusRepository _documents = new();
    private readonly FakeProspectusFetcher _fetcher = new();
    private readonly FakePdfTextExtractor _extractor = new();
    private readonly List<string> _journal = [];
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeUsableChunkCache _usableChunks;
    private readonly IngestProspectusCommandHandler _handler;

    public IngestProspectusTests()
    {
        _instruments.Add(Instrument.Create(Ticker.Create("VBIAX").Value, Manifests.Attributes(Manifests.Entry("VBIAX")), Manifests.First));
        _unitOfWork.OnSave = () => _journal.Add("save");
        _usableChunks = new FakeUsableChunkCache(_journal);
        _handler = new IngestProspectusCommandHandler(
            _instruments, _documents, _fetcher, _extractor, _unitOfWork, _usableChunks, new FakeTimeProvider(new DateTimeOffset(2026, 12, 6, 9, 0, 0, TimeSpan.Zero)),
            NullLogger<IngestProspectusCommandHandler>.Instance);
    }

    [Fact]
    public async Task Handle_FirstFetch_CreatesCurrentDocumentFromInstrumentUrl()
    {
        var result = await _handler.Handle(IngestProspectusCommand.FromSource("VBIAX"), _ct);

        var document = Assert.Single(_documents.Stored);
        Assert.Equal(IngestionStatus.Created, result.Value.Status);
        Assert.Equal([SectionKind.InvestmentObjective, SectionKind.PrincipalRisks], result.Value.SectionsFound);
        Assert.Empty(result.Value.Warnings);
        Assert.Equal((true, ProspectusSourceKind.Fetched, "https://personal1.vanguard.com/pub/Pdf/sp2.pdf"),
            (document.IsCurrent, document.Source.Kind, document.Source.Url));
        Assert.Equal("VBIAX", _fetcher.Requested!.Ticker.Value);
        Assert.Equal(document.Hash.Prefix, result.Value.HashPrefix);
    }

    [Fact]
    public async Task Handle_NewCurrentDocument_SavesThenInvalidatesUsableChunks()
    {
        await _handler.Handle(IngestProspectusCommand.FromSource("VBIAX"), _ct);

        Assert.Equal(["save", "invalidate"], _journal);
    }

    [Fact]
    public async Task Handle_UnchangedThenReinstated_InvalidatesOnlyForTheReinstatement()
    {
        await _handler.Handle(IngestProspectusCommand.FromSource("VBIAX"), _ct);
        _fetcher.Result = SyntheticPdf.Bytes("v2");
        await _handler.Handle(IngestProspectusCommand.FromSource("VBIAX"), _ct);
        _journal.Clear();

        await _handler.Handle(IngestProspectusCommand.FromSource("VBIAX"), _ct); // unchanged
        var unchanged = _usableChunks.Invalidations;
        _fetcher.Result = SyntheticPdf.Bytes("v1");
        var reinstated = await _handler.Handle(IngestProspectusCommand.FromSource("VBIAX"), _ct);

        Assert.Equal(IngestionStatus.Reinstated, reinstated.Value.Status);
        Assert.Equal(2, unchanged);
        Assert.Equal(["save", "invalidate"], _journal);
    }

    [Fact]
    public async Task Handle_SameFileTwice_SecondIsUnchangedWithoutNewDocumentOrExtraction()
    {
        await _handler.Handle(IngestProspectusCommand.FromSource("VBIAX"), _ct);

        var second = await _handler.Handle(IngestProspectusCommand.FromSource("VBIAX"), _ct);

        Assert.Equal(IngestionStatus.Unchanged, second.Value.Status);
        Assert.Single(_documents.Stored);
        Assert.Equal(1, _extractor.Calls);
    }

    [Fact]
    public async Task Handle_ChangedFile_NewCurrentAndOldKept()
    {
        await _handler.Handle(IngestProspectusCommand.FromSource("VBIAX"), _ct);
        _fetcher.Result = SyntheticPdf.Bytes("v2");

        var second = await _handler.Handle(IngestProspectusCommand.FromSource("VBIAX"), _ct);

        Assert.Equal(IngestionStatus.Created, second.Value.Status);
        Assert.Equal([false, true], _documents.Stored.Select(d => d.IsCurrent));
    }

    [Fact]
    public async Task Handle_OlderFileAgain_ReinstatesItWithoutNewDocument()
    {
        await _handler.Handle(IngestProspectusCommand.FromSource("VBIAX"), _ct);
        _fetcher.Result = SyntheticPdf.Bytes("v2");
        await _handler.Handle(IngestProspectusCommand.FromSource("VBIAX"), _ct);
        _fetcher.Result = SyntheticPdf.Bytes("v1");

        var third = await _handler.Handle(IngestProspectusCommand.FromSource("VBIAX"), _ct);

        Assert.Equal(IngestionStatus.Reinstated, third.Value.Status);
        Assert.Equal([true, false], _documents.Stored.Select(d => d.IsCurrent));
    }

    [Fact]
    public async Task Handle_UploadWithoutPrincipalRisks_CreatesUploadedDocumentWithWarning()
    {
        using var file = new MemoryStream(SyntheticPdf.Bytes("v1", "Investment Objective\nGrowth.\nTax Information\nTaxed."));

        var result = await _handler.Handle(IngestProspectusCommand.FromUpload("VBIAX", file), _ct);

        Assert.Equal(IngestionStatus.Created, result.Value.Status);
        Assert.Equal([new ProspectusWarning(ProspectusErrors.CitationSectionMissing, SectionKind.PrincipalRisks)], result.Value.Warnings);
        Assert.Equal((ProspectusSourceKind.Uploaded, (string?)null), (_documents.Stored[0].Source.Kind, _documents.Stored[0].Source.Url));
        Assert.Null(_fetcher.Requested);
    }

    [Theory]
    [InlineData("VTI")]
    [InlineData("not-a-ticker")]
    public async Task Handle_UnknownTicker_ReturnsInstrumentNotFound(string ticker)
    {
        var result = await _handler.Handle(IngestProspectusCommand.FromSource(ticker), _ct);

        Assert.Equal(Instrument.NotFound, result.Error);
        Assert.Null(_fetcher.Requested);
    }

    [Fact]
    public async Task Handle_FetchError_PassesItThroughAndStoresNothing()
    {
        _fetcher.Result = ProspectusErrors.RedirectRejected;

        var result = await _handler.Handle(IngestProspectusCommand.FromSource("VBIAX"), _ct);

        Assert.Equal(ProspectusErrors.RedirectRejected, result.Error);
        Assert.Empty(_documents.Stored);
    }

    [Fact]
    public async Task Handle_ExtractorFailure_ReturnsUnreadable()
    {
        _extractor.Failure = ProspectusErrors.Unreadable;

        var result = await _handler.Handle(IngestProspectusCommand.FromSource("VBIAX"), _ct);

        Assert.Equal(ProspectusErrors.Unreadable, result.Error);
        Assert.Empty(_documents.Stored);
    }

    [Fact]
    public async Task Handle_PdfWithoutText_ReturnsUnreadable()
    {
        _fetcher.Result = SyntheticPdf.Bytes("scan", "  \f ");

        var result = await _handler.Handle(IngestProspectusCommand.FromSource("VBIAX"), _ct);

        Assert.Equal(ProspectusErrors.Unreadable, result.Error);
    }

    [Fact]
    public async Task Handle_UploadNotPdf_ReturnsNotPdf()
    {
        using var file = new MemoryStream("<html>"u8.ToArray());

        var result = await _handler.Handle(IngestProspectusCommand.FromUpload("VBIAX", file), _ct);

        Assert.Equal(ProspectusErrors.NotPdf, result.Error);
    }

    [Fact]
    public async Task Handle_UploadOver10Mb_ReturnsFileTooLarge()
    {
        using var file = new MemoryStream(new byte[ProspectusErrors.MaxFileBytes + 1]);

        var result = await _handler.Handle(IngestProspectusCommand.FromUpload("VBIAX", file), _ct);

        Assert.Equal(ProspectusErrors.FileTooLarge, result.Error);
    }

    [Fact]
    public async Task Handle_UploadWithoutFile_ReturnsFileRequired()
    {
        var result = await _handler.Handle(IngestProspectusCommand.FromUpload("VBIAX", null), _ct);

        Assert.Equal(ProspectusErrors.FileRequired, result.Error);
    }
}

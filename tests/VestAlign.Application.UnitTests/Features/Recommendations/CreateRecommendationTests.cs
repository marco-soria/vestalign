using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using VestAlign.Application.Common.Paging;
using VestAlign.Application.Features.Assessments;
using VestAlign.Application.Features.Catalog;
using VestAlign.Application.Features.Recommendations;
using VestAlign.Application.Features.Recommendations.CreateRecommendation;
using VestAlign.Application.Features.Recommendations.GetRecommendation;
using VestAlign.Application.Features.Recommendations.Narrative;
using VestAlign.Application.UnitTests.Features.Catalog;
using VestAlign.Application.UnitTests.Features.Prospectuses;
using VestAlign.Application.UnitTests.Features.Users;
using VestAlign.Domain.Assessments;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Citations;
using VestAlign.Domain.Prospectuses;
using VestAlign.Domain.Recommendations;
using VestAlign.Domain.Suitability;
using VestAlign.Domain.Users;

namespace VestAlign.Application.UnitTests.Features.Recommendations;

public sealed class CreateRecommendationTests
{
    private static readonly UserId Owner = new(Guid.CreateVersion7());
    private static readonly ExternalIdentity Identity = ExternalIdentity.Create("https://issuer/v2.0", "subject-1").Value;
    private static readonly AssessmentId AssessmentId = new(Guid.CreateVersion7());

    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private readonly FakeOwnedAssessments _assessments = new();
    private readonly FakeRecommendations _recommendations = new();
    private readonly FakeCatalogReadService _catalog = new(new DateOnly(2026, 12, 5));
    private readonly FakeCatalogCache _cache = new();
    private readonly FakeProspectusReadService _prospectuses = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero));

    public CreateRecommendationTests()
    {
        _assessments.Owned = Balanced(AssessmentId);
        _cache.Active.Add(Detail("VBIAX"));
        _catalog.Inactive = 2;
    }

    [Fact]
    public async Task Handle_FirstRequest_CreatesAndStoresTheRecommendation()
    {
        var result = await Handler().Handle(new CreateRecommendationCommand(AssessmentId.Value), _ct);

        Assert.True(result.IsSuccess);
        var response = result.Value;
        Assert.Equal(RecommendationOutcome.Created, response.Outcome);
        var stored = Assert.Single(_recommendations.Rows);
        Assert.Equal((Owner, AssessmentId), (stored.OwnerId, stored.AssessmentId));
        Assert.Equal("VBIAX", response.Recommendation.Primary!.Instrument.Ticker);
        Assert.Equal(new RecommendationCounts(1, 1, 2), response.Recommendation.Counts);
        Assert.Equal((2026, 1, 1), (response.Recommendation.EvaluationYear, response.Recommendation.PolicyVersions.Suitability, response.Recommendation.PolicyVersions.Catalog));
        Assert.Equal(new DateOnly(2026, 12, 5), response.Recommendation.CatalogSnapshotDate);
        Assert.Equal(new RecommendationProfile(ProfileLevel.Balanced, HorizonBand.Y6_10, 4, 60m), response.Recommendation.Profile);
        Assert.Equal(NarrativeTemplates.Current.Version, stored.NarrativeTemplateVersion);
    }

    [Fact]
    public async Task Handle_CreateThenGet_RenderTheSameNarrative()
    {
        var created = await Handler().Handle(new CreateRecommendationCommand(AssessmentId.Value), _ct);

        var read = await new GetRecommendationQueryHandler(_recommendations).Handle(new GetRecommendationQuery(AssessmentId.Value), _ct);

        Assert.Equal(created.Value.Recommendation.Narrative.Paragraphs, read.Value.Narrative.Paragraphs);
        Assert.StartsWith("Your risk profile is Balanced for a horizon of 6 to 10 years.", read.Value.Narrative.Paragraphs[0], StringComparison.Ordinal);
        Assert.Equal(1, read.Value.Narrative.TemplateVersion);
        Assert.Equal(created.Value.Recommendation.Narrative.Context, read.Value.Narrative.Context);
        Assert.NotNull(read.Value.Narrative.Context);
    }

    [Fact]
    public async Task Handle_RecommendationExists_ReturnsItWithoutStoring()
    {
        await Handler().Handle(new CreateRecommendationCommand(AssessmentId.Value), _ct);

        var result = await Handler().Handle(new CreateRecommendationCommand(AssessmentId.Value), _ct);

        Assert.Equal(RecommendationOutcome.Existing, result.Value.Outcome);
        Assert.Equal(_recommendations.Rows.Single().Id.Value, result.Value.Recommendation.Id);
        Assert.Single(_recommendations.Rows);
    }

    [Fact]
    public async Task Handle_ConcurrentRequestWon_ReturnsTheWinner()
    {
        _recommendations.RaceWinner = CreateFor(AssessmentId);

        var result = await Handler().Handle(new CreateRecommendationCommand(AssessmentId.Value), _ct);

        Assert.Equal(RecommendationOutcome.Existing, result.Value.Outcome);
        Assert.Equal(_recommendations.RaceWinner.Id.Value, result.Value.Recommendation.Id);
    }

    [Fact]
    public async Task Handle_ForeignOrMissingAssessment_ReturnsAssessmentNotFound()
    {
        var result = await Handler().Handle(new CreateRecommendationCommand(Guid.CreateVersion7()), _ct);

        Assert.Equal(Assessment.NotFound, result.Error);
        Assert.Empty(_recommendations.Rows);
    }

    [Fact]
    public async Task Handle_NoCatalogImported_ReturnsCatalogNotImported()
    {
        var handler = Handler(new FakeCatalogReadService(snapshotDate: null));

        var result = await handler.Handle(new CreateRecommendationCommand(AssessmentId.Value), _ct);

        Assert.Equal(CatalogSnapshot.NotImported, result.Error);
        Assert.Empty(_recommendations.Rows);
    }

    [Fact]
    public async Task Handle_NoActiveInstrument_StoresEmptyRecommendationWithNotice()
    {
        _cache.Active.Clear();

        var result = await Handler().Handle(new CreateRecommendationCommand(AssessmentId.Value), _ct);

        var recommendation = result.Value.Recommendation;
        Assert.Equal(RecommendationOutcome.Created, result.Value.Outcome);
        Assert.Null(recommendation.Primary);
        Assert.Empty(recommendation.Shortlist);
        Assert.Empty(recommendation.Outcomes);
        Assert.Equal([RecommendationReasonCodes.NoPrimaryPick], recommendation.Notices);
        Assert.Equal(new RecommendationCounts(0, 0, 2), recommendation.Counts);
    }

    [Fact]
    public async Task Handle_CurrentProspectus_CopiesItsDocumentIdAndLeavesOthersNull()
    {
        var documentId = Guid.CreateVersion7();
        _prospectuses.DocumentIds["VBIAX"] = documentId;
        _prospectuses.Documents[documentId] = Document(documentId);
        _cache.Active.Add(Detail("VSMGX"));

        var recommendation = (await Handler().Handle(new CreateRecommendationCommand(AssessmentId.Value), _ct)).Value.Recommendation;

        Assert.Equal(documentId, recommendation.Primary!.Instrument.ProspectusDocumentId);
        Assert.Null(Assert.Single(recommendation.Shortlist).Instrument.ProspectusDocumentId);
    }

    [Fact]
    public async Task Handle_DocumentsForRecommendedAndOtherInstruments_OneSectionsQueryForRecommendedOnly()
    {
        // All three share one category: VBIAX is the primary pick, VSMGX the shortlist, VTTTX is not listed.
        _cache.Active.Add(Detail("VSMGX"));
        _cache.Active.Add(Detail("VTTTX"));
        var ids = new Dictionary<string, Guid>();
        foreach (var ticker in new[] { "VBIAX", "VSMGX", "VTTTX" })
        {
            ids[ticker] = _prospectuses.DocumentIds[ticker] = Guid.CreateVersion7();
            _prospectuses.Documents[ids[ticker]] = Document(ids[ticker], Enum.GetValues<SectionKind>());
        }

        var recommendation = (await Handler().Handle(new CreateRecommendationCommand(AssessmentId.Value), _ct)).Value.Recommendation;

        var query = Assert.Single(_prospectuses.SectionQueries);
        Assert.Equal(new HashSet<Guid> { ids["VBIAX"], ids["VSMGX"] }, query.ToHashSet());
        Assert.Equal(1, recommendation.CitationPolicyVersion);
        Assert.All([recommendation.Primary!, .. recommendation.Shortlist], r =>
            Assert.Equal([Citation.Included, Citation.Included], r.Citations!.Select(c => c.Status)));
        Assert.Equal([SectionKind.InvestmentObjective, SectionKind.PrincipalRisks], recommendation.Primary!.Citations!.Select(c => c.Section));
    }

    [Fact]
    public async Task Handle_NoDocumentCaptured_ProspectusNotIngestedWithSummaryLink()
    {
        var recommendation = (await Handler().Handle(new CreateRecommendationCommand(AssessmentId.Value), _ct)).Value.Recommendation;

        var citations = recommendation.Primary!.Citations!;
        Assert.Equal([Citation.ProspectusNotIngested, Citation.ProspectusNotIngested], citations.Select(c => c.Status));
        Assert.All(citations, c => Assert.Equal(("https://personal1.vanguard.com/pub/Pdf/sp2.pdf", null, null), (c.SummaryProspectusUrl, c.Excerpt, c.Document)));
    }

    [Fact]
    public async Task Handle_DocumentWithoutPrincipalRisks_SectionMissingForThatSectionOnly()
    {
        var id = _prospectuses.DocumentIds["VBIAX"] = Guid.CreateVersion7();
        _prospectuses.Documents[id] = Document(id, SectionKind.InvestmentObjective, SectionKind.FeesAndExpenses);

        var recommendation = (await Handler().Handle(new CreateRecommendationCommand(AssessmentId.Value), _ct)).Value.Recommendation;

        Assert.Equal([Citation.Included, Citation.SectionMissing], recommendation.Primary!.Citations!.Select(c => c.Status));
        Assert.Equal(id, recommendation.Primary.Citations![1].Document!.Id);
    }

    [Fact]
    public async Task Handle_Created_AttributionNamesTheCitationSource()
    {
        var recommendation = (await Handler().Handle(new CreateRecommendationCommand(AssessmentId.Value), _ct)).Value.Recommendation;

        Assert.EndsWith(Citation.Attribution, recommendation.Attribution, StringComparison.Ordinal);
        Assert.DoesNotContain(RecommendationReasonCodes.CitationsUnavailable, recommendation.Notices);
    }

    [Fact]
    public async Task GetRecommendation_SnapshotFromBeforeCitations_NullCitationsAndNotice()
    {
        var old = CreateFor(AssessmentId);
        // A row written before Brief #15 reads back with no citation policy version and no citations.
        typeof(Recommendation).GetProperty(nameof(Recommendation.CitationPolicyVersion))!.SetValue(old, null);
        typeof(Recommendation).GetProperty(nameof(Recommendation.Details))!.SetValue(
            old, old.Details with { Primary = new RankedInstrument(TestInstrument(), []) });
        _recommendations.Rows.Add(old);

        var response = (await new GetRecommendationQueryHandler(_recommendations).Handle(new GetRecommendationQuery(AssessmentId.Value), _ct)).Value;

        Assert.Null(response.CitationPolicyVersion);
        Assert.Null(response.Primary!.Citations);
        Assert.Contains(RecommendationReasonCodes.CitationsUnavailable, response.Notices);
    }

    [Fact]
    public async Task GetRecommendation_NoneCreated_ReturnsRecommendationNotFound()
    {
        var result = await new GetRecommendationQueryHandler(_recommendations).Handle(new GetRecommendationQuery(AssessmentId.Value), _ct);

        Assert.Equal(Recommendation.NotFound, result.Error);
    }

    private CreateRecommendationCommandHandler Handler(ICatalogReadService? catalog = null) => new(
        new FakeCurrentUser(Identity, userId: Owner), _assessments, _recommendations, _recommendations, catalog ?? _catalog, _cache,
        _prospectuses, _time, NullLogger<CreateRecommendationCommandHandler>.Instance);

    private static InstrumentDetail Detail(string ticker) =>
        InstrumentDetail.From(Instrument.Create(Ticker.Create(ticker).Value, Manifests.Attributes(Manifests.Entry(ticker)), Manifests.First));

    private static Recommendation CreateFor(AssessmentId assessmentId) => Recommendation.Evaluate(
            Owner, assessmentId, 1, new RecommendationProfile(ProfileLevel.Balanced, HorizonBand.Y6_10, 4, 60m), CatalogPolicies.V1,
            new DateOnly(2026, 12, 5), 2026, [], 0, DateTimeOffset.UnixEpoch, 1)
        .Cite(CitationPolicies.V1, new Dictionary<Guid, CitedDocument>(), new Dictionary<string, string>());

    private static CitedDocument Document(Guid id, params SectionKind[] kinds) => new(
        new CitationDocument(id, "0123456789ab", DateTimeOffset.UnixEpoch, 2, "Uploaded"),
        kinds.ToDictionary(k => k, k => $"Synthetic {k} text."));

    private static InstrumentSnapshot TestInstrument() => new(
        "VBIAX", "Fund", Vehicle.MutualFund, AssetClass.MultiAsset, "Moderate Allocation", 3, 0.07m, new DateOnly(2025, 4, 29),
        HorizonClass.ModerateAllocation, 5, 60m, null, null);

    private static AssessmentResponse Balanced(AssessmentId id) => new(
        id.Value, DateTimeOffset.UnixEpoch, 1, ProfileLevel.Balanced, new AxisResult(70, ProfileLevel.Balanced),
        new AxisResult(50, ProfileLevel.Balanced), ProfileLevel.Balanced, [], BindingAxis.Both, [], HorizonBand.Y6_10,
        new ProfileParametersResponse(4, 60m), [], "disclaimer");

    /// <summary>The caller owns <see cref="Owned"/> only.</summary>
    private sealed class FakeOwnedAssessments : IAssessmentReadService
    {
        public AssessmentResponse? Owned { get; set; }

        public Task<AssessmentResponse?> GetAsync(AssessmentId id, CancellationToken cancellationToken) =>
            Task.FromResult(Owned?.Id == id.Value ? Owned : null);

        public Task<AssessmentResponse?> GetCurrentAsync(CancellationToken cancellationToken) => Task.FromResult(Owned);

        public Task<PagedResponse<AssessmentSummary>> ListAsync(PagedRequest paging, SortOrder sort, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}

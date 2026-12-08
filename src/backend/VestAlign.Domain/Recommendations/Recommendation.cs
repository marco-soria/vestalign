using VestAlign.Domain.Assessments;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Citations;
using VestAlign.Domain.Common;
using VestAlign.Domain.Suitability;
using VestAlign.Domain.Users;

namespace VestAlign.Domain.Recommendations;

public readonly record struct RecommendationId(Guid Value)
{
    public static RecommendationId New() => new(Guid.CreateVersion7());
}

/// <summary>The profile a recommendation was computed for, copied from the assessment.</summary>
public sealed record RecommendationProfile(ProfileLevel Level, HorizonBand HorizonBand, int MaxInstrumentRisk, decimal TargetEquityShare);

public sealed record RecommendationCounts(int Evaluated, int Eligible, int InactiveSkipped);

/// <summary>
/// The ranked result: primary pick (null when none), shortlist in order, the outcome of every evaluated instrument by
/// ticker (eligibility reasons, plus why an eligible instrument was not listed), counts and notice codes.
/// </summary>
public sealed record RecommendationDetails(
    RankedInstrument? Primary,
    IReadOnlyList<RankedInstrument> Shortlist,
    IReadOnlyList<InstrumentOutcome> Outcomes,
    RecommendationCounts Counts,
    IReadOnlyList<string> Notices);

/// <summary>
/// The immutable recommendation snapshot of one assessment (baseline 5): instrument attributes, policy versions,
/// catalog snapshot date and evaluation year are copied, so it reads the same after the catalog changes. No mutators;
/// a new recommendation needs a new assessment.
/// </summary>
public sealed class Recommendation : AggregateRoot
{
    public static readonly Error NotFound = Error.NotFound("Recommendation.NotFound", "The recommendation does not exist.");

    private Recommendation(
        RecommendationId id, UserId ownerId, AssessmentId assessmentId, DateTimeOffset createdAt, int evaluationYear,
        int suitabilityPolicyVersion, int catalogPolicyVersion, DateOnly catalogSnapshotDate, RecommendationProfile profile,
        RecommendationDetails details, int? citationPolicyVersion, int narrativeTemplateVersion)
    {
        Id = id;
        OwnerId = ownerId;
        AssessmentId = assessmentId;
        CreatedAt = createdAt;
        EvaluationYear = evaluationYear;
        SuitabilityPolicyVersion = suitabilityPolicyVersion;
        CatalogPolicyVersion = catalogPolicyVersion;
        CatalogSnapshotDate = catalogSnapshotDate;
        Profile = profile;
        Details = details;
        CitationPolicyVersion = citationPolicyVersion;
        NarrativeTemplateVersion = narrativeTemplateVersion;
        PrimaryTicker = details.Primary?.Instrument.Ticker;
    }

#pragma warning disable CS8618 // EF Core materialises through this constructor and sets every property.
    private Recommendation()
    {
    }
#pragma warning restore CS8618

    public RecommendationId Id { get; private set; }

    public UserId OwnerId { get; private set; }

    public AssessmentId AssessmentId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public int EvaluationYear { get; private set; }

    public int SuitabilityPolicyVersion { get; private set; }

    public int CatalogPolicyVersion { get; private set; }

    public DateOnly CatalogSnapshotDate { get; private set; }

    public RecommendationProfile Profile { get; private set; }

    public string? PrimaryTicker { get; private set; }

    public RecommendationDetails Details { get; private set; }

    /// <summary>Null only for recommendations created before citations (Brief #15): they have no stored citations.</summary>
    public int? CitationPolicyVersion { get; private set; }

    /// <summary>
    /// The version of the narrative templates the summary is rendered with on every read; the templates live outside the
    /// domain. Recommendations created before the narrative (Brief #19) read with version 1.
    /// </summary>
    public int NarrativeTemplateVersion { get; private set; }

    /// <summary>
    /// Evaluates <paramref name="activeInstruments"/> against <paramref name="profile"/> and ranks the eligible ones. The
    /// draft names the recommended instruments, whose prospectus sections the caller reads before it freezes the result
    /// with <see cref="RecommendationDraft.Cite"/>.
    /// </summary>
    public static RecommendationDraft Evaluate(
        UserId ownerId,
        AssessmentId assessmentId,
        int suitabilityPolicyVersion,
        RecommendationProfile profile,
        CatalogPolicy catalogPolicy,
        DateOnly catalogSnapshotDate,
        int evaluationYear,
        IReadOnlyCollection<InstrumentSnapshot> activeInstruments,
        int inactiveSkipped,
        DateTimeOffset createdAt,
        int narrativeTemplateVersion)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(catalogPolicy);
        ArgumentNullException.ThrowIfNull(activeInstruments);

        var outcomes = EligibilityEvaluator.Evaluate(
            profile.MaxInstrumentRisk, profile.HorizonBand, catalogPolicy, evaluationYear, activeInstruments);
        var eligibleTickers = outcomes.Where(o => o.Eligible).Select(o => o.Ticker).ToHashSet(StringComparer.Ordinal);
        var ranking = Ranker.Rank(
            activeInstruments.Where(i => eligibleTickers.Contains(i.Ticker)), profile.MaxInstrumentRisk, profile.TargetEquityShare);

        var details = new RecommendationDetails(
            ranking.Primary,
            ranking.Shortlist,
            [.. outcomes.Select(o => ranking.NotListed.TryGetValue(o.Ticker, out var reason) ? o with { Reasons = [.. o.Reasons, reason] } : o)],
            new RecommendationCounts(outcomes.Count, eligibleTickers.Count, inactiveSkipped),
            ranking.Primary is null ? [RecommendationReasonCodes.NoPrimaryPick] : []);

        return new RecommendationDraft(new Recommendation(
            RecommendationId.New(), ownerId, assessmentId, createdAt, evaluationYear, suitabilityPolicyVersion,
            catalogPolicy.Version, catalogSnapshotDate, profile, details, null, narrativeTemplateVersion));
    }

    internal Recommendation WithCitations(CitationPolicy policy, Func<InstrumentSnapshot, IReadOnlyList<Citation>> cite)
    {
        RankedInstrument Cited(RankedInstrument ranked) => ranked with { Citations = cite(ranked.Instrument) };
        var details = Details with { Primary = Details.Primary is { } primary ? Cited(primary) : null, Shortlist = [.. Details.Shortlist.Select(Cited)] };
        return new Recommendation(
            Id, OwnerId, AssessmentId, CreatedAt, EvaluationYear, SuitabilityPolicyVersion, CatalogPolicyVersion,
            CatalogSnapshotDate, Profile, details, policy.Version, NarrativeTemplateVersion);
    }
}

/// <summary>A ranked recommendation that still needs its citations; only <see cref="Cite"/> makes the aggregate.</summary>
public sealed class RecommendationDraft
{
    private readonly Recommendation _uncited;

    internal RecommendationDraft(Recommendation uncited) => _uncited = uncited;

    /// <summary>The primary pick, then the shortlist in order: the instruments that get citations.</summary>
    public IReadOnlyList<InstrumentSnapshot> Recommended =>
        [.. (_uncited.Details.Primary is { } primary ? [primary] : Array.Empty<RankedInstrument>()).Concat(_uncited.Details.Shortlist).Select(r => r.Instrument)];

    /// <summary>
    /// Builds the citations of every recommended instrument from the document captured in its snapshot. Every captured
    /// document must be in <paramref name="documents"/> and every recommended ticker in
    /// <paramref name="summaryProspectusUrls"/>; a gap is a programming fault.
    /// </summary>
    public Recommendation Cite(
        CitationPolicy policy, IReadOnlyDictionary<Guid, CitedDocument> documents, IReadOnlyDictionary<string, string> summaryProspectusUrls)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(documents);
        ArgumentNullException.ThrowIfNull(summaryProspectusUrls);
        return _uncited.WithCitations(policy, instrument => Citation.For(
            policy,
            summaryProspectusUrls[instrument.Ticker],
            instrument.ProspectusDocumentId is { } id
                ? documents.TryGetValue(id, out var document)
                    ? document
                    : throw new InvalidOperationException("A captured prospectus document was not read.")
                : null));
    }
}

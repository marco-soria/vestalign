using Microsoft.Extensions.Logging;
using VestAlign.Application.Abstractions.Authentication;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Features.Assessments;
using VestAlign.Application.Features.Catalog;
using VestAlign.Application.Features.Prospectuses;
using VestAlign.Application.Features.Recommendations.Narrative;
using VestAlign.Domain.Assessments;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Citations;
using VestAlign.Domain.Common;
using VestAlign.Domain.Recommendations;

namespace VestAlign.Application.Features.Recommendations.CreateRecommendation;

/// <summary>
/// One recommendation per assessment, created on request and never recomputed (Brief #14). A foreign or missing
/// assessment is <see cref="Assessment.NotFound"/>; no imported catalog is <see cref="CatalogSnapshot.NotImported"/>.
/// The row is written at once and race-safe, so two concurrent first requests store one recommendation. Citations are
/// built after ranking from the documents captured in the snapshot, with one sections query for the recommended
/// instruments only, and stored with it (Brief #15). The response is read back through
/// <see cref="IRecommendationReadService"/>, which renders the narrative (Brief #19).
/// </summary>
public sealed partial class CreateRecommendationCommandHandler(
    ICurrentUser currentUser,
    IAssessmentReadService assessments,
    IRecommendationReadService recommendationReads,
    IRecommendationRepository recommendations,
    ICatalogReadService catalog,
    ICatalogCache catalogCache,
    IProspectusReadService prospectuses,
    TimeProvider timeProvider,
    ILogger<CreateRecommendationCommandHandler> logger)
    : ICommandHandler<CreateRecommendationCommand, Result<CreateRecommendationResponse>>
{
    public async Task<Result<CreateRecommendationResponse>> Handle(CreateRecommendationCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var assessmentId = new AssessmentId(command.AssessmentId);
        if (await assessments.GetAsync(assessmentId, cancellationToken) is not { } assessment
            || await currentUser.GetUserIdAsync(cancellationToken) is not { } ownerId)
        {
            return Assessment.NotFound;
        }

        if (await recommendationReads.GetAsync(assessmentId, cancellationToken) is { } existing)
        {
            return new CreateRecommendationResponse(RecommendationOutcome.Existing, existing);
        }

        if (await catalog.GetLatestSnapshotDateAsync(cancellationToken) is not { } snapshotDate)
        {
            return CatalogSnapshot.NotImported;
        }

        var policy = CatalogPolicies.Current;
        var active = await catalogCache.GetActiveAsync(cancellationToken);
        var inactive = await catalog.CountInactiveAsync(cancellationToken);
        var documents = await prospectuses.GetCurrentDocumentIdsAsync([.. active.Select(i => i.Ticker)], cancellationToken);
        InstrumentSnapshot[] snapshots = [.. active.Select(i => new InstrumentSnapshot(
            i.Ticker, i.Name, i.Vehicle, i.AssetClass, i.VanguardCategory, i.RiskLevel, i.ExpenseRatioPercent, i.ExpenseRatioAsOf,
            i.HorizonClass, policy.MinimumHorizonYears(i.HorizonClass), i.EquitySharePercent, i.TargetYear,
            documents.TryGetValue(i.Ticker, out var documentId) ? documentId : null))];

        // PostgreSQL keeps microseconds: truncate, so this response and every later read show the same createdAt.
        var now = timeProvider.GetUtcNow();
        var createdAt = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
        var parameters = assessment.Parameters;
        var draft = Recommendation.Evaluate(
            ownerId,
            assessmentId,
            assessment.PolicyVersion,
            new RecommendationProfile(assessment.Profile, assessment.HorizonBand, parameters.MaxInstrumentRisk, parameters.TargetEquityShare),
            policy,
            snapshotDate,
            now.Year,
            snapshots,
            inactive,
            createdAt,
            NarrativeTemplates.Current.Version);

        var citationPolicy = CitationPolicies.Current;
        var documentIds = draft.Recommended.Select(i => i.ProspectusDocumentId).OfType<Guid>().ToHashSet();
        var cited = await prospectuses.GetSectionsAsync(documentIds, [.. citationPolicy.Sections], cancellationToken);
        var recommendation = draft.Cite(
            citationPolicy, cited, active.ToDictionary(i => i.Ticker, i => i.SummaryProspectusUrl, StringComparer.Ordinal));

        // False: a concurrent first request inserted the row between the lookup and the insert.
        var created = await recommendations.AddIfAbsentAsync(recommendation, cancellationToken);

        // Read back through the read service, so create and get render the same response and narrative.
        var stored = await recommendationReads.GetAsync(assessmentId, cancellationToken)
            ?? throw new InvalidOperationException("The recommendation row vanished after it was written.");
        if (!created)
        {
            return new CreateRecommendationResponse(RecommendationOutcome.Existing, stored);
        }

        var counts = recommendation.Details.Counts;
        LogCreated(logger, recommendation.Id.Value, assessmentId.Value, counts.Evaluated, counts.Eligible, counts.InactiveSkipped, recommendation.PrimaryTicker);
        return new CreateRecommendationResponse(RecommendationOutcome.Created, stored);
    }

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Recommendation {RecommendationId} created for assessment {AssessmentId}: {Evaluated} evaluated, {Eligible} eligible, {InactiveSkipped} inactive skipped, primary {PrimaryTicker}")]
    private static partial void LogCreated(
        ILogger logger, Guid recommendationId, Guid assessmentId, int evaluated, int eligible, int inactiveSkipped, string? primaryTicker);
}

using VestAlign.Domain.Catalog;
using VestAlign.Domain.Prospectuses;
using VestAlign.Domain.Suitability;

namespace VestAlign.Application.Features.Methodology.GetMethodology;

/// <summary>
/// The current suitability policy as published rules: wording with points, level bands, caps and profile parameters,
/// plus the matching rules (catalog policy, ranking order, citation policy, recommendation reason codes).
/// The SPA renders it as-is and never duplicates a rule (ADR-0002).
/// </summary>
public sealed record MethodologyResponse(
    int PolicyVersion,
    MethodologyScoring Scoring,
    IReadOnlyList<MethodologySection> Sections,
    IReadOnlyList<MethodologyLevelBand> LevelBands,
    IReadOnlyList<MethodologyCap> Caps,
    IReadOnlyList<MethodologyParameters> Parameters,
    MethodologyMatching Matching,
    string Disclaimer);

/// <summary>Axis score = sum of the axis points × <paramref name="ScoreMultiplier"/>, from 0 to <paramref name="ScoreMaximum"/>.</summary>
/// <param name="NoticeLevelGap">A tolerance this many levels above the capped capacity raises a notice.</param>
public sealed record MethodologyScoring(int AxisMaximumPoints, int ScoreMultiplier, int ScoreMaximum, int NoticeLevelGap);

public sealed record MethodologySection(Axis Axis, string Title, IReadOnlyList<MethodologyQuestion> Questions);

public sealed record MethodologyQuestion(string Code, string Text, IReadOnlyList<MethodologyOption> Options);

public sealed record MethodologyOption(string Code, string Label, int Points);

public sealed record MethodologyLevelBand(int MinScore, int MaxScore, ProfileLevel Level);

public sealed record MethodologyCap(string ReasonCode, string QuestionCode, string OptionCode, ProfileLevel MaximumLevel);

public sealed record MethodologyParameters(ProfileLevel Level, int MaxInstrumentRisk, decimal TargetEquityShare);

/// <summary>How instruments are matched to a profile (baseline section 5): codes and numbers, never sentences.</summary>
public sealed record MethodologyMatching(
    int CatalogPolicyVersion,
    IReadOnlyList<MethodologyHorizonClass> HorizonClasses,
    MethodologyTargetDateRule TargetDate,
    MethodologyRankingOrder RankingOrder,
    MethodologyCitationPolicy CitationPolicy,
    IReadOnlyList<MethodologyReasonCode> ReasonCodes);

/// <summary>A null minimum means the class follows <see cref="MethodologyTargetDateRule"/>.</summary>
public sealed record MethodologyHorizonClass(HorizonClass HorizonClass, int? MinimumYears);

/// <param name="WindowRule"><c>yearsToTargetWithinBand</c>: the years to the target year lie inside the horizon band.</param>
public sealed record MethodologyTargetDateRule(string WindowRule);

/// <summary>Ordered criterion codes; the shortlist keeps one instrument per category, up to <paramref name="ShortlistSize"/>.</summary>
public sealed record MethodologyRankingOrder(IReadOnlyList<string> Primary, IReadOnlyList<string> Shortlist, int ShortlistSize);

public sealed record MethodologyCitationPolicy(int Version, IReadOnlyList<SectionKind> Sections, int ExcerptLimit, IReadOnlyList<string> Statuses);

public sealed record MethodologyReasonCode(string Code, IReadOnlyList<string> Parameters);

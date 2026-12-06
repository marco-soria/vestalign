using VestAlign.Domain.Suitability;

namespace VestAlign.Application.Features.Methodology.GetMethodology;

/// <summary>
/// The current suitability policy as published rules: wording with points, level bands, caps and profile parameters.
/// The SPA renders it as-is and never duplicates a rule (ADR-0002).
/// </summary>
public sealed record MethodologyResponse(
    int PolicyVersion,
    MethodologyScoring Scoring,
    IReadOnlyList<MethodologySection> Sections,
    IReadOnlyList<MethodologyLevelBand> LevelBands,
    IReadOnlyList<MethodologyCap> Caps,
    IReadOnlyList<MethodologyParameters> Parameters,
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

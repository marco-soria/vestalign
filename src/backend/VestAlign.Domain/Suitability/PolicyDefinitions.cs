namespace VestAlign.Domain.Suitability;

/// <summary>One single-choice question of a policy. Wording is UI copy and lives outside the domain.</summary>
public sealed record QuestionDefinition(QuestionCode Code, Axis Axis, IReadOnlyList<OptionDefinition> Options);

/// <summary>One option of a question and the points it scores (0 to 4).</summary>
public sealed record OptionDefinition(OptionCode Code, int Points);

/// <summary>A score range, both ends inclusive, that maps to one profile level.</summary>
public sealed record LevelBand(int MinScore, int MaxScore, ProfileLevel Level);

/// <summary>Choosing <paramref name="Option"/> for <paramref name="Question"/> caps capacity at <paramref name="MaximumLevel"/>.</summary>
public sealed record CapDefinition(string ReasonCode, QuestionCode Question, OptionCode Option, ProfileLevel MaximumLevel);

/// <summary>What a profile allows: the riskiest instrument and the target share of equities.</summary>
public sealed record ProfileParameters(ProfileLevel Level, RiskLevel MaxInstrumentRisk, EquityShare TargetEquityShare);

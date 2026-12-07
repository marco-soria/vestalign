using System.Globalization;

namespace VestAlign.Domain.Recommendations;

/// <summary>
/// A reason code with named parameters (baseline 5.4). Values are invariant-culture strings so a snapshot reads back
/// exactly as it was written; the UI and the template render the wording.
/// </summary>
public sealed record Reason(string Code, IReadOnlyDictionary<string, string> Parameters)
{
    /// <summary>In ordinal key order, so a snapshot reads back the same after jsonb, which reorders object keys.</summary>
    public IReadOnlyDictionary<string, string> Parameters { get; } =
        new SortedDictionary<string, string>(Parameters.ToDictionary(StringComparer.Ordinal), StringComparer.Ordinal);

    public static Reason Of(string code, params ReadOnlySpan<(string Name, IFormattable Value)> parameters)
    {
        var values = new Dictionary<string, string>(parameters.Length, StringComparer.Ordinal);
        foreach (var (name, value) in parameters)
        {
            values.Add(name, value.ToString(null, CultureInfo.InvariantCulture));
        }

        return new Reason(code, values);
    }

    public bool Equals(Reason? other) =>
        other is not null
        && string.Equals(Code, other.Code, StringComparison.Ordinal)
        && Parameters.Count == other.Parameters.Count
        && Parameters.All(p => other.Parameters.TryGetValue(p.Key, out var value) && string.Equals(value, p.Value, StringComparison.Ordinal));

    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Code);

    public override string ToString() =>
        Parameters.Count == 0 ? Code : $"{Code}({string.Join(", ", Parameters.Select(p => $"{p.Key}={p.Value}"))})";
}

/// <summary>Every code a recommendation can carry: codes, never sentences (suitability-domain rules).</summary>
public static class RecommendationReasonCodes
{
    public const string RiskWithinProfile = "Eligible.RiskWithinProfile";
    public const string RiskAboveProfile = "Ineligible.RiskAboveProfile";
    public const string HorizonCovered = "Eligible.HorizonCovered";
    public const string HorizonTooShort = "Ineligible.HorizonTooShort";
    public const string TargetDateInWindow = "Eligible.TargetDateInWindow";
    public const string TargetDateOutsideWindow = "Ineligible.TargetDateOutsideWindow";

    public const string EquityShareMatch = "Ranked.EquityShareMatch";
    public const string LowCost = "Ranked.LowCost";
    public const string Diversified = "Ranked.Diversified";
    public const string Concentrated = "Ranked.Concentrated";
    public const string RiskDistance = "Ranked.RiskDistance";
    public const string CategoryAlreadyRepresented = "Ranked.CategoryAlreadyRepresented";
    public const string ShortlistFull = "Ranked.ShortlistFull";

    public const string NoPrimaryPick = "Notice.NoPrimaryPick";

    /// <summary>Added on read to a recommendation created before citations (Brief #15); never stored.</summary>
    public const string CitationsUnavailable = "Notice.CitationsUnavailable";

    /// <summary>
    /// Every code with the parameter names it carries, in declaration order; published by the methodology endpoint so the
    /// UI can check its texts. A domain test checks the names against the reasons the evaluator and the ranker emit.
    /// </summary>
    public static IReadOnlyList<ReasonCodeDefinition> All { get; } =
    [
        new(RiskWithinProfile, ["risk", "max"]),
        new(RiskAboveProfile, ["risk", "max"]),
        new(HorizonCovered, ["minYears", "bandLowerBound"]),
        new(HorizonTooShort, ["minYears", "bandLowerBound"]),
        new(TargetDateInWindow, ["yearsToTarget", "band"]),
        new(TargetDateOutsideWindow, ["yearsToTarget", "band"]),
        new(EquityShareMatch, ["share", "target"]),
        new(LowCost, ["expenseRatio"]),
        new(Diversified, []),
        new(Concentrated, []),
        new(RiskDistance, ["distance"]),
        new(CategoryAlreadyRepresented, []),
        new(ShortlistFull, []),
        new(NoPrimaryPick, []),
        new(CitationsUnavailable, []),
    ];
}

/// <summary>A reason code and the names of its parameters.</summary>
public sealed record ReasonCodeDefinition(string Code, IReadOnlyList<string> Parameters);

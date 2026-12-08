using VestAlign.Domain.Recommendations;
using VestAlign.Domain.Suitability;

namespace VestAlign.Application.Features.Recommendations.Narrative;

/// <summary>
/// The wording of one narrative version: labels and composite format strings filled with invariant-culture values. A
/// shipped version is never edited, so an old recommendation reads the same forever; a wording change adds a version.
/// </summary>
public sealed record NarrativeTemplate(
    int Version,
    IReadOnlyDictionary<ProfileLevel, string> ProfileNames,
    IReadOnlyDictionary<HorizonBand, string> HorizonBandLabels,
    string ProfileSentence,
    IReadOnlyDictionary<BindingAxis, string> BindingSentences,
    string CapsSentence,
    IReadOnlyDictionary<string, string> CapPhrases,
    IReadOnlyDictionary<string, string> ProfileNoticeSentences,
    string EligibleSentence,
    string PrimarySentence,
    IReadOnlyDictionary<string, string> MatchNoticeSentences,
    string ShortlistAddsOne,
    string ShortlistAddsMany,
    string ShortlistHasOne,
    string ShortlistHasMany,
    string NoneEligibleSentence);

/// <summary>Every narrative version, like the policies: <see cref="Current"/> is stored on new recommendations.</summary>
public static class NarrativeTemplates
{
    /// <summary>Brief #19. Profile names and horizon labels are the SPA's labels, unchanged.</summary>
    public static NarrativeTemplate V1 { get; } = new(
        1,
        new Dictionary<ProfileLevel, string>
        {
            [ProfileLevel.Conservative] = "Conservative",
            [ProfileLevel.Moderate] = "Moderate",
            [ProfileLevel.Balanced] = "Balanced",
            [ProfileLevel.AggressiveGrowth] = "Aggressive growth",
        },
        new Dictionary<HorizonBand, string>
        {
            [HorizonBand.LT1] = "Less than 1 year",
            [HorizonBand.Y1_2] = "1 to 2 years",
            [HorizonBand.Y3_5] = "3 to 5 years",
            [HorizonBand.Y6_10] = "6 to 10 years",
            [HorizonBand.Y11_20] = "11 to 20 years",
            [HorizonBand.GT20] = "More than 20 years",
        },
        "Your risk profile is {0} for a horizon of {1}.",
        new Dictionary<BindingAxis, string>
        {
            [BindingAxis.Capacity] =
                "It follows your capacity to take risk ({0}), which is lower than your tolerance for risk ({1}).",
            [BindingAxis.Tolerance] =
                "It follows your tolerance for risk ({1}), which is lower than your capacity to take risk ({0}).",
            [BindingAxis.Both] = "Your capacity to take risk and your tolerance for risk point to the same level.",
        },
        "Your capacity was limited to {0} because {1}.",
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [CapReasonCodes.HorizonUnderOneYear] = "your horizon is under one year",
            [CapReasonCodes.HorizonUnderThreeYears] = "your horizon is under three years",
            [CapReasonCodes.HorizonUnderSixYears] = "your horizon is under six years",
            [CapReasonCodes.NoEmergencyFund] = "you do not have an emergency fund",
            [CapReasonCodes.HighLiquidityNeed] = "you may need a large part of this money soon",
        },
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [NoticeCodes.ToleranceExceedsCapacity] =
                "Your tolerance for risk is well above your capacity, so the profile follows the lower of the two.",
        },
        "{0} of {1} funds in the catalog snapshot of {2} are eligible for this profile.",
        "The primary pick is {0} ({1}): among the eligible funds, its stock share of {2}% is the closest to your target of {3}%.",
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [RecommendationReasonCodes.NoPrimaryPick] =
                "None of the eligible funds states a stock share to compare with your target, so there is no primary pick.",
        },
        "The shortlist adds {0} more fund to compare; each one shows why it was listed.",
        "The shortlist adds {0} more funds to compare; each one shows why it was listed.",
        "The shortlist has {0} fund to compare; each one shows why it was listed.",
        "The shortlist has {0} funds to compare; each one shows why it was listed.",
        "No fund in the catalog snapshot is eligible for this profile and horizon.");

    public static NarrativeTemplate Current => V1;

    public static IReadOnlyList<NarrativeTemplate> All { get; } = [V1];

    /// <summary>The template a stored recommendation names; an unknown version is a programming fault.</summary>
    public static NarrativeTemplate For(int version) =>
        All.SingleOrDefault(t => t.Version == version)
        ?? throw new InvalidOperationException($"No narrative template has version {version}.");
}

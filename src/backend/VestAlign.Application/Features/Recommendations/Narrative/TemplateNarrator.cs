using System.Globalization;
using VestAlign.Domain.Assessments;
using VestAlign.Domain.Recommendations;

namespace VestAlign.Application.Features.Recommendations.Narrative;

/// <summary>
/// Writes the narrative of a recommendation from its assessment's profile and the stored snapshot (ADR-0002): pure, no
/// I/O, no clock, invariant culture. A code without a phrase in the template throws; the exhaustiveness tests guard it.
/// The context paragraph comes from the loaded <paramref name="contextCatalog"/> by <see cref="ContextKeys.For"/>; it is
/// read on every call, not stored with the recommendation (ADR-0010).
/// </summary>
public static class TemplateNarrator
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public static NarrativeResponse Narrate(ProfileSnapshot assessment, Recommendation recommendation, ContextCatalog contextCatalog)
    {
        ArgumentNullException.ThrowIfNull(assessment);
        ArgumentNullException.ThrowIfNull(recommendation);
        ArgumentNullException.ThrowIfNull(contextCatalog);
        var template = NarrativeTemplates.For(recommendation.NarrativeTemplateVersion);
        return new NarrativeResponse(
            template.Version, [ProfileParagraph(template, assessment), MatchParagraph(template, recommendation)],
            contextCatalog.For(ContextKeys.For(recommendation)));
    }

    private static string ProfileParagraph(NarrativeTemplate t, ProfileSnapshot assessment)
    {
        var details = assessment.Details;
        var capped = Lookup(t.ProfileNames, details.CappedCapacityLevel);
        var horizon = Lookup(t.HorizonBandLabels, assessment.HorizonBand);
        List<string> sentences =
        [
            Format(t.ProfileSentence, Lookup(t.ProfileNames, assessment.Profile), char.ToLowerInvariant(horizon[0]) + horizon[1..]),
            Format(Lookup(t.BindingSentences, assessment.BindingAxis), capped, Lookup(t.ProfileNames, details.ToleranceLevel)),
        ];
        if (details.AppliedCaps.Count > 0)
        {
            sentences.Add(Format(t.CapsSentence, capped, JoinPhrases([.. details.AppliedCaps.Select(c => Lookup(t.CapPhrases, c))])));
        }

        sentences.AddRange(details.Notices.Select(n => Lookup(t.ProfileNoticeSentences, n)));
        return string.Join(' ', sentences);
    }

    private static string MatchParagraph(NarrativeTemplate t, Recommendation recommendation)
    {
        var details = recommendation.Details;
        List<string> sentences =
        [
            Format(t.EligibleSentence, details.Counts.Eligible, details.Counts.Evaluated,
                recommendation.CatalogSnapshotDate.ToString("yyyy-MM-dd", Invariant)),
        ];
        if (details.Counts.Eligible == 0)
        {
            sentences.Add(t.NoneEligibleSentence);
            return string.Join(' ', sentences);
        }

        if (details.Primary is { Instrument: var primary })
        {
            sentences.Add(Format(t.PrimarySentence, primary.Name, primary.Ticker,
                Percent(primary.EquitySharePercent ?? throw new InvalidOperationException("A primary pick has an equity share.")),
                Percent(recommendation.Profile.TargetEquityShare)));
        }

        sentences.AddRange(details.Notices.Select(n => Lookup(t.MatchNoticeSentences, n)));
        var count = details.Shortlist.Count;
        if (count > 0)
        {
            var sentence = details.Primary is null
                ? count == 1 ? t.ShortlistHasOne : t.ShortlistHasMany
                : count == 1 ? t.ShortlistAddsOne : t.ShortlistAddsMany;
            sentences.Add(Format(sentence, count));
        }

        return string.Join(' ', sentences);
    }

    // Shares are stored in percent (0 to 100), not as fractions: 60 reads "60", 62.5 reads "62.5".
    private static string Percent(decimal percent) => percent.ToString("0.##", Invariant);

    private static string JoinPhrases(IReadOnlyList<string> phrases) =>
        phrases.Count == 1 ? phrases[0] : $"{string.Join(", ", phrases.Take(phrases.Count - 1))} and {phrases[^1]}";

    private static string Format(string format, params object[] values) => string.Format(Invariant, format, values);

    private static string Lookup<TKey>(IReadOnlyDictionary<TKey, string> phrases, TKey key)
        where TKey : notnull =>
        phrases.TryGetValue(key, out var phrase)
            ? phrase
            : throw new InvalidOperationException($"The narrative template has no phrase for '{key}'.");
}

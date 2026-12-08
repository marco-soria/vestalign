using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using VestAlign.Application.Features.Recommendations.Narrative;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Recommendations;
using VestAlign.Domain.Suitability;
using VestAlign.Domain.UnitTests.Recommendations;

namespace VestAlign.Application.UnitTests.Features.Recommendations;

/// <summary>
/// Golden narratives (Brief #19): exact text of template v1 for the five golden ranking cases of baseline section 5 and
/// the profile and match variants. A wording change is a new template version, never an edit of these strings.
/// </summary>
public sealed partial class TemplateNarratorTests
{
    private const string ConservativeShortHorizon = "Y1_2 GT6 LT25 VERY_STABLE NO / SELL_ALL PRESERVE A NEVER_INVESTED BASIC";
    private const string BigLiquidityNeed = "Y6_10 GT6 LT25 STABLE MORE_THAN_HALF / HOLD GROWTH_AND_INCOME C YES_HELD GOOD";
    private const string ModerateThreeToFive = "Y3_5 M3_6 P25_50 STABLE NO / SELL_SOME GROWTH_AND_INCOME B NO_SUCH_FALL BASIC";
    private const string BalancedSixToTen = "Y6_10 M3_6 P25_50 VARIABLE NO / HOLD GROWTH_AND_INCOME C NO_SUCH_FALL NONE";
    private const string AllMaximum = "GT20 GT6 LT25 VERY_STABLE NO / BUY_MORE LONG_TERM_GROWTH D YES_HELD ADVANCED";
    private const string TwoCaps = "Y1_2 NONE LT25 VERY_STABLE NO / BUY_MORE LONG_TERM_GROWTH D YES_HELD ADVANCED";
    private const string CautiousStrongCapacity = "GT20 GT6 LT25 VERY_STABLE NO / SELL_ALL PRESERVE A NEVER_INVESTED BASIC";
    private const string EqualAxes = "Y6_10 LT3 GT75 NONE_OR_UNCERTAIN NO / SELL_SOME INCOME B NO_SUCH_FALL BASIC";
    private const string NoEmergencyFund = "GT20 NONE LT25 VERY_STABLE NO / BUY_MORE LONG_TERM_GROWTH D YES_HELD ADVANCED";
    private const string UnderOneYear = "LT1 LT3 P50_75 VARIABLE NO / BUY_MORE LONG_TERM_GROWTH D NEVER_INVESTED BASIC";

    private const string ShortlistHasThree = "The shortlist has 3 funds to compare; each one shows why it was listed.";
    private const string ShortlistAddsFive = "The shortlist adds 5 more funds to compare; each one shows why it was listed.";
    private const string NoPrimary =
        "None of the eligible funds states a stock share to compare with your target, so there is no primary pick.";
    private const string ToleranceNotice =
        "Your tolerance for risk is well above your capacity, so the profile follows the lower of the two.";
    private const string SameLevel = "Your capacity to take risk and your tolerance for risk point to the same level.";

    public static TheoryData<string, string, string> GoldenCases => new()
    {
        // Baseline 5: Conservative, 1-2 years, no primary pick.
        {
            ConservativeShortHorizon,
            "Your risk profile is Conservative for a horizon of 1 to 2 years. It follows your tolerance for risk (Conservative), which is lower than your capacity to take risk (Moderate). Your capacity was limited to Moderate because your horizon is under three years.",
            $"5 of 37 funds in the catalog snapshot of 2026-12-05 are eligible for this profile. {NoPrimary} {ShortlistHasThree}"
        },

        // Baseline 5: Conservative, 6-10 years.
        {
            BigLiquidityNeed,
            $"Your risk profile is Conservative for a horizon of 6 to 10 years. It follows your capacity to take risk (Conservative), which is lower than your tolerance for risk (Aggressive growth). Your capacity was limited to Conservative because you may need a large part of this money soon. {ToleranceNotice}",
            $"11 of 37 funds in the catalog snapshot of 2026-12-05 are eligible for this profile. The primary pick is Vanguard LifeStrategy 20/80 Fund (VASIX): among the eligible funds, its stock share of 20% is the closest to your target of 20%. {ShortlistAddsFive}"
        },

        // Baseline 5: Moderate, 3-5 years.
        {
            ModerateThreeToFive,
            "Your risk profile is Moderate for a horizon of 3 to 5 years. It follows your tolerance for risk (Moderate), which is lower than your capacity to take risk (Balanced). Your capacity was limited to Balanced because your horizon is under six years.",
            $"14 of 37 funds in the catalog snapshot of 2026-12-05 are eligible for this profile. The primary pick is Vanguard LifeStrategy 40/60 Fund (VSCGX): among the eligible funds, its stock share of 40% is the closest to your target of 40%. {ShortlistAddsFive}"
        },

        // Baseline 5: Balanced, 6-10 years; shares are stored in percent, so 60 reads "60%".
        {
            BalancedSixToTen,
            $"Your risk profile is Balanced for a horizon of 6 to 10 years. {SameLevel}",
            $"26 of 37 funds in the catalog snapshot of 2026-12-05 are eligible for this profile. The primary pick is Vanguard Balanced Index Fund Admiral Shares (VBIAX): among the eligible funds, its stock share of 60% is the closest to your target of 60%. {ShortlistAddsFive}"
        },

        // Baseline 5: Aggressive growth, more than 20 years.
        {
            AllMaximum,
            $"Your risk profile is Aggressive growth for a horizon of more than 20 years. {SameLevel}",
            $"35 of 37 funds in the catalog snapshot of 2026-12-05 are eligible for this profile. The primary pick is Vanguard LifeStrategy 80/20 Fund (VASGX): among the eligible funds, its stock share of 80% is the closest to your target of 80%. {ShortlistAddsFive}"
        },

        // Capacity binds, two caps in policy order.
        {
            TwoCaps,
            $"Your risk profile is Moderate for a horizon of 1 to 2 years. It follows your capacity to take risk (Moderate), which is lower than your tolerance for risk (Aggressive growth). Your capacity was limited to Moderate because your horizon is under three years and you do not have an emergency fund. {ToleranceNotice}",
            $"5 of 37 funds in the catalog snapshot of 2026-12-05 are eligible for this profile. {NoPrimary} {ShortlistHasThree}"
        },

        // Tolerance binds, no cap.
        {
            CautiousStrongCapacity,
            "Your risk profile is Conservative for a horizon of more than 20 years. It follows your tolerance for risk (Conservative), which is lower than your capacity to take risk (Aggressive growth).",
            $"11 of 37 funds in the catalog snapshot of 2026-12-05 are eligible for this profile. The primary pick is Vanguard LifeStrategy 20/80 Fund (VASIX): among the eligible funds, its stock share of 20% is the closest to your target of 20%. {ShortlistAddsFive}"
        },

        // Equal axes.
        {
            EqualAxes,
            $"Your risk profile is Moderate for a horizon of 6 to 10 years. {SameLevel}",
            $"17 of 37 funds in the catalog snapshot of 2026-12-05 are eligible for this profile. The primary pick is Vanguard LifeStrategy 40/60 Fund (VSCGX): among the eligible funds, its stock share of 40% is the closest to your target of 40%. {ShortlistAddsFive}"
        },

        // ToleranceExceedsCapacity with one cap.
        {
            NoEmergencyFund,
            $"Your risk profile is Moderate for a horizon of more than 20 years. It follows your capacity to take risk (Moderate), which is lower than your tolerance for risk (Aggressive growth). Your capacity was limited to Moderate because you do not have an emergency fund. {ToleranceNotice}",
            $"17 of 37 funds in the catalog snapshot of 2026-12-05 are eligible for this profile. The primary pick is Vanguard LifeStrategy 40/60 Fund (VSCGX): among the eligible funds, its stock share of 40% is the closest to your target of 40%. {ShortlistAddsFive}"
        },

        // No primary pick and a shortlist of one; the lower-cased "Less than 1 year" label.
        {
            UnderOneYear,
            $"Your risk profile is Conservative for a horizon of less than 1 year. It follows your capacity to take risk (Conservative), which is lower than your tolerance for risk (Balanced). Your capacity was limited to Conservative because your horizon is under one year. {ToleranceNotice}",
            $"2 of 37 funds in the catalog snapshot of 2026-12-05 are eligible for this profile. {NoPrimary} The shortlist has 1 fund to compare; it shows why it was listed."
        },
    };

    [Theory]
    [MemberData(nameof(GoldenCases))]
    public void Narrate_GoldenCase_MatchesExactText(string answers, string profileParagraph, string matchParagraph)
    {
        var (assessment, recommendation) = NarrativeCases.Create(answers);
        var narrative = TemplateNarrator.Narrate(assessment, recommendation, TestContextCatalog.Instance);

        Assert.Equal([profileParagraph, matchParagraph], narrative.Paragraphs);
        Assert.Equal(1, narrative.TemplateVersion);
        Assert.Equal(TestContextCatalog.Expected(ContextKeys.For(recommendation)), narrative.Context);
    }

    [Theory]
    [InlineData(BalancedSixToTen, ProfileLevel.Balanced, AssetClass.MultiAsset)]
    [InlineData(CautiousStrongCapacity, ProfileLevel.Conservative, AssetClass.MultiAsset)]
    [InlineData(TwoCaps, ProfileLevel.Moderate, null)]
    [InlineData(UnderOneYear, ProfileLevel.Conservative, null)]
    public void Narrate_Context_IsTheEntryOfTheProfileAndThePrimaryAssetClass(string answers, ProfileLevel profile, AssetClass? assetClass)
    {
        var narrative = NarrativeCases.Narrate(answers);

        Assert.Equal(TestContextCatalog.Expected(new ContextKey(profile, assetClass)), narrative.Context);
    }

    [Fact]
    public void Narrate_KeyMissingFromTheCatalog_HasNoContext()
    {
        var catalog = TestContextCatalog.Read(ContextKeys.All
            .Where(k => k != new ContextKey(ProfileLevel.Balanced, AssetClass.MultiAsset))
            .Select(k => TestContextCatalog.Entry(k, TestContextCatalog.Text(k))));

        var narrative = NarrativeCases.Narrate(BalancedSixToTen, catalog: catalog);

        Assert.Null(narrative.Context);
        Assert.Equal(2, narrative.Paragraphs.Count);
    }

    [Fact]
    public void Narrate_EmptyCatalog_HasNoContext() =>
        Assert.Null(NarrativeCases.Narrate(BalancedSixToTen, catalog: ContextCatalog.Empty).Context);

    [Fact]
    public void Narrate_NoEligibleFund_ReplacesThePickSentences()
    {
        var narrative = NarrativeCases.Narrate(UnderOneYear, [TestSnapshots.Create("RISKY", risk: 5, equityShare: 100m)]);

        Assert.Equal(
            "0 of 1 funds in the catalog snapshot of 2026-12-05 are eligible for this profile. No fund in the catalog snapshot is eligible for this profile and horizon.",
            narrative.Paragraphs[1]);
    }

    [Fact]
    public void Narrate_PrimaryAndOneShortlisted_MatchesExactSingularText()
    {
        var narrative = NarrativeCases.Narrate(BalancedSixToTen, [
            TestSnapshots.Create("AAAA", HorizonClass.ModerateAllocation, risk: 3, equityShare: 60m),
            TestSnapshots.Create("BBBB", HorizonClass.ModerateAllocation, risk: 3, equityShare: 40m),
        ]);

        Assert.Equal(
            "2 of 2 funds in the catalog snapshot of 2026-12-05 are eligible for this profile. The primary pick is AAAA Fund (AAAA): among the eligible funds, its stock share of 60% is the closest to your target of 60%. The shortlist adds 1 more fund to compare; it shows why it was listed.",
            narrative.Paragraphs[1]);
    }

    [Theory]
    [InlineData("es-PE")]
    [InlineData("en-US")]
    [InlineData("de-DE")]
    public void Narrate_AnyCurrentCulture_FormatsInvariantly(string culture)
    {
        var (current, currentUi) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);

            var narrative = NarrativeCases.Narrate(BalancedSixToTen, [
                TestSnapshots.Create("AAAA", HorizonClass.ModerateAllocation, risk: 3, equityShare: 62.5m)]);

            Assert.Equal(
                "1 of 1 funds in the catalog snapshot of 2026-12-05 are eligible for this profile. The primary pick is AAAA Fund (AAAA): among the eligible funds, its stock share of 62.5% is the closest to your target of 60%.",
                narrative.Paragraphs[1]);
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (current, currentUi);
        }
    }

    [Fact]
    public void Narrate_StoredTemplateVersion_SelectsThatTemplate()
    {
        var (assessment, recommendation) = NarrativeCases.Create(BalancedSixToTen);

        Assert.Equal(1, TemplateNarrator.Narrate(assessment, recommendation, TestContextCatalog.Instance).TemplateVersion);
        Assert.Equal(1, NarrativeTemplates.Current.Version);
    }

    [Fact]
    public void Narrate_UnknownTemplateVersion_Throws()
    {
        var (assessment, recommendation) = NarrativeCases.Create(BalancedSixToTen, templateVersion: 99);

        Assert.Throws<InvalidOperationException>(() => TemplateNarrator.Narrate(assessment, recommendation, TestContextCatalog.Instance));
    }

    public static TheoryData<int> Versions => [.. NarrativeTemplates.All.Select(t => t.Version)];

    [Theory]
    [MemberData(nameof(Versions))]
    public void Template_EveryLevelBandAndAxis_HasAPhrase(int version)
    {
        var template = NarrativeTemplates.For(version);

        Assert.Equal(Enum.GetValues<ProfileLevel>(), template.ProfileNames.Keys.Order());
        Assert.Equal(Enum.GetValues<HorizonBand>(), template.HorizonBandLabels.Keys.Order());
        Assert.Equal(Enum.GetValues<BindingAxis>(), template.BindingSentences.Keys.Order());
    }

    [Theory]
    [MemberData(nameof(Versions))]
    public void Template_EveryCapAndNoticeCode_HasAPhrase(int version)
    {
        var template = NarrativeTemplates.For(version);

        Assert.All(Constants(typeof(CapReasonCodes)).Concat(SuitabilityPolicies.Current.Caps.Select(c => c.ReasonCode)),
            code => Assert.True(template.CapPhrases.ContainsKey(code), code));
        Assert.All(Constants(typeof(NoticeCodes)), code => Assert.True(template.ProfileNoticeSentences.ContainsKey(code), code));

        // CitationsUnavailable is added to the response on read, never stored, so the narrator never sees it.
        var storedNotices = RecommendationReasonCodes.All.Select(d => d.Code)
            .Where(c => c.StartsWith("Notice.", StringComparison.Ordinal) && c != RecommendationReasonCodes.CitationsUnavailable);
        Assert.All(storedNotices, code => Assert.True(template.MatchNoticeSentences.ContainsKey(code), code));
    }

    [Fact]
    public void TemplateV1_ProfileNamesAndHorizonLabels_AreTheSpaLabels()
    {
        var source = File.ReadAllText(Path.Combine(
            RepositoryRoot(), "src", "frontend", "vestalign-web", "src", "app", "core", "suitability", "reason-text.ts"));
        var recommendations = File.ReadAllText(Path.Combine(
            RepositoryRoot(), "src", "frontend", "vestalign-web", "src", "app", "core", "recommendations", "reason-text.ts"));

        Assert.Equal(
            TsTable(source, "LEVEL_NAME"),
            NarrativeTemplates.V1.ProfileNames.ToDictionary(p => p.Key.ToString(), p => p.Value, StringComparer.Ordinal));
        Assert.Equal(
            TsTable(recommendations, "HORIZON_BAND_LABEL"),
            NarrativeTemplates.V1.HorizonBandLabels.ToDictionary(p => p.Key.ToString(), p => p.Value, StringComparer.Ordinal));
    }

    private static IEnumerable<string> Constants(Type type) =>
        type.GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()!);

    /// <summary>The entries of <c>const NAME: Readonly&lt;Record&lt;string, string&gt;&gt; = { KEY: 'value', ... };</c>.</summary>
    internal static Dictionary<string, string> TsTable(string source, string name)
    {
        var start = source.IndexOf($"const {name}", StringComparison.Ordinal);
        Assert.True(start >= 0, name);
        var body = source[start..source.IndexOf("};", start, StringComparison.Ordinal)];
        return TsEntry().Matches(body).ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value, StringComparer.Ordinal);
    }

    [GeneratedRegex(@"^\s*(\w+): '([^']*)',", RegexOptions.Multiline)]
    private static partial Regex TsEntry();

    internal static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "VestAlign.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("VestAlign.slnx not found above the test output.");
    }
}

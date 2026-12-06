using VestAlign.Domain.Suitability;

namespace VestAlign.Application.Features.Questionnaire;

/// <summary>English wording of a questionnaire, keyed by the policy's codes (VA-D-113). The domain holds codes only.</summary>
public sealed record QuestionnaireWording(
    int PolicyVersion,
    IReadOnlyDictionary<Axis, string> SectionTitles,
    IReadOnlyDictionary<string, QuestionWording> Questions);

public sealed record QuestionWording(string Text, IReadOnlyDictionary<string, string> Options);

/// <summary>Wording per policy version. A new policy version adds its own catalog; old ones stay.</summary>
public static class QuestionnaireText
{
    public static QuestionnaireWording V1 { get; } = new(
        1,
        new Dictionary<Axis, string>
        {
            [Axis.Capacity] = "Your financial situation",
            [Axis.Tolerance] = "Your attitude to risk",
        },
        new Dictionary<string, QuestionWording>
        {
            ["C1_HORIZON"] = Question(
                "When do you expect to withdraw most of this money?",
                ("LT1", "In less than 1 year"),
                ("Y1_2", "In 1 to 2 years"),
                ("Y3_5", "In 3 to 5 years"),
                ("Y6_10", "In 6 to 10 years"),
                ("Y11_20", "In 11 to 20 years"),
                ("GT20", "In more than 20 years")),
            ["C2_EMERGENCY_FUND"] = Question(
                "How many months of essential expenses do your cash savings cover, outside this investment?",
                ("NONE", "None"),
                ("LT3", "Less than 3 months"),
                ("M3_6", "3 to 6 months"),
                ("GT6", "More than 6 months")),
            ["C3_SHARE_OF_ASSETS"] = Question(
                "What share of your investable assets, excluding your home, is this investment?",
                ("GT75", "More than 75%"),
                ("P50_75", "50% to 75%"),
                ("P25_50", "25% to 50%"),
                ("LT25", "Less than 25%")),
            ["C4_INCOME_STABILITY"] = Question(
                "How stable do you expect your income to be over the next few years?",
                ("NONE_OR_UNCERTAIN", "I have no regular income or it is uncertain"),
                ("VARIABLE", "It varies a lot"),
                ("STABLE", "It is stable"),
                ("VERY_STABLE", "It is very stable or guaranteed")),
            ["C5_LIQUIDITY_NEED"] = Question(
                "Will you need part of this money for a known expense before your horizon?",
                ("MORE_THAN_HALF", "Yes, more than half of it"),
                ("LESS_THAN_HALF", "Yes, less than half of it"),
                ("NO", "No")),
            ["T1_DRAWDOWN_REACTION"] = Question(
                "If this investment lost 20% of its value in one year, what would you most likely do?",
                ("SELL_ALL", "Sell everything"),
                ("SELL_SOME", "Sell some of it"),
                ("HOLD", "Keep it and wait"),
                ("BUY_MORE", "Invest more")),
            ["T2_PRIMARY_GOAL"] = Question(
                "What is your main goal for this money?",
                ("PRESERVE", "Keep its value safe"),
                ("INCOME", "Earn regular income"),
                ("GROWTH_AND_INCOME", "A mix of growth and income"),
                ("LONG_TERM_GROWTH", "Long-term growth")),
            ["T3_RANGE_CHOICE"] = Question(
                "Which one-year range of results would you accept? These ranges are hypothetical illustrations, not forecasts.",
                ("A", "Best +6%, worst −2%"),
                ("B", "Best +12%, worst −8%"),
                ("C", "Best +20%, worst −16%"),
                ("D", "Best +30%, worst −28%")),
            ["T4_LOSS_EXPERIENCE"] = Question(
                "Have you ever held investments through a fall of 15% or more?",
                ("NEVER_INVESTED", "I have never invested"),
                ("NO_SUCH_FALL", "I have invested, but never through such a fall"),
                ("YES_SOLD", "Yes, and I sold"),
                ("YES_HELD", "Yes, and I kept them")),
            ["T5_KNOWLEDGE"] = Question(
                "Which statement best describes your investing knowledge?",
                ("NONE", "I have no investing knowledge"),
                ("BASIC", "I know the difference between stocks and bonds"),
                ("GOOD", "I understand diversification and fees"),
                ("ADVANCED", "I am an experienced investor")),
        });

    private static QuestionWording Question(string text, params (string Code, string Label)[] options) =>
        new(text, options.ToDictionary(o => o.Code, o => o.Label));
}

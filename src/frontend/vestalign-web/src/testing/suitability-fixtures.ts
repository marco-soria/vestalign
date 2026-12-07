import { Assessment } from '../app/core/api/assessments-api';
import { Methodology } from '../app/core/api/methodology-api';
import { Questionnaire } from '../app/core/api/questionnaire-api';

/**
 * Test data in the shape of the Api's v1 responses (policy v1, `QuestionnaireText.V1`). Used by specs only; the Api's
 * integration tests prove the real responses equal the policy, and `methodology.e2e.ts` checks every live code.
 */
type Option = readonly [code: string, label: string, points: number];
const q = (code: string, text: string, ...options: Option[]) => ({ code, text, options });

const capacity = [
  q(
    'C1_HORIZON',
    'When do you expect to withdraw most of this money?',
    ['LT1', 'In less than 1 year', 0],
    ['Y1_2', 'In 1 to 2 years', 1],
    ['Y3_5', 'In 3 to 5 years', 2],
    ['Y6_10', 'In 6 to 10 years', 3],
    ['Y11_20', 'In 11 to 20 years', 4],
    ['GT20', 'In more than 20 years', 4],
  ),
  q(
    'C2_EMERGENCY_FUND',
    'How many months of essential expenses do your cash savings cover, outside this investment?',
    ['NONE', 'None', 0],
    ['LT3', 'Less than 3 months', 1],
    ['M3_6', '3 to 6 months', 3],
    ['GT6', 'More than 6 months', 4],
  ),
  q(
    'C3_SHARE_OF_ASSETS',
    'What share of your investable assets, excluding your home, is this investment?',
    ['GT75', 'More than 75%', 0],
    ['P50_75', '50% to 75%', 1],
    ['P25_50', '25% to 50%', 3],
    ['LT25', 'Less than 25%', 4],
  ),
  q(
    'C4_INCOME_STABILITY',
    'How stable do you expect your income to be over the next few years?',
    ['NONE_OR_UNCERTAIN', 'I have no regular income or it is uncertain', 0],
    ['VARIABLE', 'It varies a lot', 1],
    ['STABLE', 'It is stable', 3],
    ['VERY_STABLE', 'It is very stable or guaranteed', 4],
  ),
  q(
    'C5_LIQUIDITY_NEED',
    'Will you need part of this money for a known expense before your horizon?',
    ['MORE_THAN_HALF', 'Yes, more than half of it', 0],
    ['LESS_THAN_HALF', 'Yes, less than half of it', 2],
    ['NO', 'No', 4],
  ),
];
const tolerance = [
  q(
    'T1_DRAWDOWN_REACTION',
    'If this investment lost 20% of its value in one year, what would you most likely do?',
    ['SELL_ALL', 'Sell everything', 0],
    ['SELL_SOME', 'Sell some of it', 1],
    ['HOLD', 'Keep it and wait', 3],
    ['BUY_MORE', 'Invest more', 4],
  ),
  q(
    'T2_PRIMARY_GOAL',
    'What is your main goal for this money?',
    ['PRESERVE', 'Keep its value safe', 0],
    ['INCOME', 'Earn regular income', 1],
    ['GROWTH_AND_INCOME', 'A mix of growth and income', 3],
    ['LONG_TERM_GROWTH', 'Long-term growth', 4],
  ),
  q(
    'T3_RANGE_CHOICE',
    'Which one-year range of results would you accept? These ranges are hypothetical illustrations, not forecasts.',
    ['A', 'Best +6%, worst −2%', 0],
    ['B', 'Best +12%, worst −8%', 1],
    ['C', 'Best +20%, worst −16%', 3],
    ['D', 'Best +30%, worst −28%', 4],
  ),
  q(
    'T4_LOSS_EXPERIENCE',
    'Have you ever held investments through a fall of 15% or more?',
    ['NEVER_INVESTED', 'I have never invested', 0],
    ['NO_SUCH_FALL', 'I have invested, but never through such a fall', 1],
    ['YES_SOLD', 'Yes, and I sold', 1],
    ['YES_HELD', 'Yes, and I kept them', 4],
  ),
  q(
    'T5_KNOWLEDGE',
    'Which statement best describes your investing knowledge?',
    ['NONE', 'I have no investing knowledge', 0],
    ['BASIC', 'I know the difference between stocks and bonds', 1],
    ['GOOD', 'I understand diversification and fees', 3],
    ['ADVANCED', 'I am an experienced investor', 4],
  ),
];

const DISCLAIMER =
  'VestAlign is an educational demonstration. It does not provide investment, legal or tax advice and is not ' +
  'affiliated with or endorsed by The Vanguard Group. Fund data is a snapshot of public information and may be out ' +
  'of date.';

export const METHODOLOGY_V1: Methodology = {
  policyVersion: 1,
  scoring: { axisMaximumPoints: 20, scoreMultiplier: 5, scoreMaximum: 100, noticeLevelGap: 2 },
  sections: [
    { axis: 'Capacity', title: 'Your financial situation', questions: capacity.map(withPoints) },
    { axis: 'Tolerance', title: 'Your attitude to risk', questions: tolerance.map(withPoints) },
  ],
  levelBands: [
    { minScore: 0, maxScore: 24, level: 'Conservative' },
    { minScore: 25, maxScore: 49, level: 'Moderate' },
    { minScore: 50, maxScore: 74, level: 'Balanced' },
    { minScore: 75, maxScore: 100, level: 'AggressiveGrowth' },
  ],
  caps: [
    {
      reasonCode: 'Cap.HorizonUnderOneYear',
      questionCode: 'C1_HORIZON',
      optionCode: 'LT1',
      maximumLevel: 'Conservative',
    },
    {
      reasonCode: 'Cap.HorizonUnderThreeYears',
      questionCode: 'C1_HORIZON',
      optionCode: 'Y1_2',
      maximumLevel: 'Moderate',
    },
    {
      reasonCode: 'Cap.HorizonUnderSixYears',
      questionCode: 'C1_HORIZON',
      optionCode: 'Y3_5',
      maximumLevel: 'Balanced',
    },
    {
      reasonCode: 'Cap.NoEmergencyFund',
      questionCode: 'C2_EMERGENCY_FUND',
      optionCode: 'NONE',
      maximumLevel: 'Moderate',
    },
    {
      reasonCode: 'Cap.HighLiquidityNeed',
      questionCode: 'C5_LIQUIDITY_NEED',
      optionCode: 'MORE_THAN_HALF',
      maximumLevel: 'Conservative',
    },
  ],
  parameters: [
    { level: 'Conservative', maxInstrumentRisk: 2, targetEquityShare: 20 },
    { level: 'Moderate', maxInstrumentRisk: 3, targetEquityShare: 40 },
    { level: 'Balanced', maxInstrumentRisk: 4, targetEquityShare: 60 },
    { level: 'AggressiveGrowth', maxInstrumentRisk: 5, targetEquityShare: 80 },
  ],
  // As GET /api/v1/methodology returns it after Brief #16.
  matching: {
    catalogPolicyVersion: 1,
    horizonClasses: [
      { horizonClass: 'Cash', minimumYears: 0 },
      { horizonClass: 'ShortTermBond', minimumYears: 1 },
      { horizonClass: 'CoreBond', minimumYears: 3 },
      { horizonClass: 'ConservativeAllocation', minimumYears: 3 },
      { horizonClass: 'LongTermBond', minimumYears: 5 },
      { horizonClass: 'ModerateAllocation', minimumYears: 5 },
      { horizonClass: 'BroadEquity', minimumYears: 5 },
      { horizonClass: 'TargetDate', minimumYears: null },
      { horizonClass: 'ConcentratedEquity', minimumYears: 7 },
    ],
    targetDate: { windowRule: 'yearsToTargetWithinBand' },
    rankingOrder: {
      primary: ['EquityShareDistance', 'ExpenseRatio', 'Ticker'],
      shortlist: ['DiversifiedFirst', 'RiskDistance', 'ExpenseRatio', 'Ticker'],
      shortlistSize: 5,
    },
    citationPolicy: {
      version: 1,
      sections: ['InvestmentObjective', 'PrincipalRisks'],
      excerptLimit: 500,
      statuses: ['Citation.Included', 'Citation.ProspectusNotIngested', 'Citation.SectionMissing'],
    },
    reasonCodes: [
      { code: 'Eligible.RiskWithinProfile', parameters: ['risk', 'max'] },
      { code: 'Ineligible.RiskAboveProfile', parameters: ['risk', 'max'] },
      { code: 'Eligible.HorizonCovered', parameters: ['minYears', 'bandLowerBound'] },
      { code: 'Ineligible.HorizonTooShort', parameters: ['minYears', 'bandLowerBound'] },
      { code: 'Eligible.TargetDateInWindow', parameters: ['yearsToTarget', 'band'] },
      { code: 'Ineligible.TargetDateOutsideWindow', parameters: ['yearsToTarget', 'band'] },
      { code: 'Ranked.EquityShareMatch', parameters: ['share', 'target'] },
      { code: 'Ranked.LowCost', parameters: ['expenseRatio'] },
      { code: 'Ranked.Diversified', parameters: [] },
      { code: 'Ranked.Concentrated', parameters: [] },
      { code: 'Ranked.RiskDistance', parameters: ['distance'] },
      { code: 'Ranked.CategoryAlreadyRepresented', parameters: [] },
      { code: 'Ranked.ShortlistFull', parameters: [] },
      { code: 'Notice.NoPrimaryPick', parameters: [] },
      { code: 'Notice.CitationsUnavailable', parameters: [] },
    ],
  },
  disclaimer: DISCLAIMER,
};

export const QUESTIONNAIRE_V1: Questionnaire = {
  policyVersion: 1,
  sections: [
    { axis: 'Capacity', title: 'Your financial situation', questions: capacity.map(withoutPoints) },
    { axis: 'Tolerance', title: 'Your attitude to risk', questions: tolerance.map(withoutPoints) },
  ],
};

/** Golden persona P03 (Brief #8): bold saver with a 1–2 year horizon. */
export const P03_ANSWERS: Readonly<Record<string, string>> = {
  C1_HORIZON: 'Y1_2',
  C2_EMERGENCY_FUND: 'GT6',
  C3_SHARE_OF_ASSETS: 'LT25',
  C4_INCOME_STABILITY: 'VERY_STABLE',
  C5_LIQUIDITY_NEED: 'NO',
  T1_DRAWDOWN_REACTION: 'BUY_MORE',
  T2_PRIMARY_GOAL: 'LONG_TERM_GROWTH',
  T3_RANGE_CHOICE: 'D',
  T4_LOSS_EXPERIENCE: 'YES_HELD',
  T5_KNOWLEDGE: 'ADVANCED',
};

export const P03_ASSESSMENT: Assessment = {
  id: '0193a0b0-0000-7000-8000-000000000003',
  completedAt: '2026-12-06T10:15:00.123456+00:00',
  policyVersion: 1,
  profile: 'Moderate',
  capacity: { score: 85, level: 'AggressiveGrowth' },
  tolerance: { score: 100, level: 'AggressiveGrowth' },
  cappedCapacityLevel: 'Moderate',
  appliedCaps: ['Cap.HorizonUnderThreeYears'],
  bindingAxis: 'Capacity',
  notices: ['Notice.ToleranceExceedsCapacity'],
  horizonBand: 'Y1_2',
  parameters: { maxInstrumentRisk: 3, targetEquityShare: 40 },
  answers: Object.entries(P03_ANSWERS).map(([questionCode, optionCode]) => ({
    questionCode,
    optionCode,
  })),
  disclaimer: DISCLAIMER,
};

function withPoints(question: ReturnType<typeof q>) {
  return {
    ...question,
    options: question.options.map(([code, label, points]) => ({ code, label, points })),
  };
}

function withoutPoints(question: ReturnType<typeof q>) {
  return { ...question, options: question.options.map(([code, label]) => ({ code, label })) };
}

import { METHODOLOGY_V1 } from '../../../testing/suitability-fixtures';
import {
  CRITERION_TEXT,
  criterionText,
  horizonBandLabel,
  placeholders,
  RECOMMENDATION_TEXT,
  recommendationText,
  UNKNOWN_RECOMMENDATION_TEXT,
  WINDOW_RULE_TEXT,
  windowRuleText,
} from './reason-text';

describe('recommendation reason texts', () => {
  it('has a text for every reason code the methodology publishes, using only its parameter names', () => {
    for (const { code, parameters } of METHODOLOGY_V1.matching.reasonCodes) {
      expect(Object.hasOwn(RECOMMENDATION_TEXT, code), code).toBe(true);
      for (const name of placeholders(RECOMMENDATION_TEXT[code])) {
        expect(parameters, `${code} {${name}}`).toContain(name);
      }
    }
  });

  it('has a text for every citation status except Included', () => {
    for (const status of METHODOLOGY_V1.matching.citationPolicy.statuses) {
      if (status !== 'Citation.Included') {
        expect(Object.hasOwn(RECOMMENDATION_TEXT, status), status).toBe(true);
      }
    }
  });

  it('fills in parameters, percentages without trailing zeros and years as integers', () => {
    expect(recommendationText('Eligible.RiskWithinProfile', { risk: '3', max: '4' })).toBe(
      'Risk level 3 of 5 is within your maximum of 4.',
    );
    expect(recommendationText('Ranked.EquityShareMatch', { share: '60', target: '60.0' })).toBe(
      'About 60% in stocks, closest to your target of 60%.',
    );
    expect(recommendationText('Ranked.EquityShareMatch', { share: '40.00', target: '40' })).toBe(
      'About 40% in stocks, closest to your target of 40%.',
    );
    expect(recommendationText('Ranked.LowCost', { expenseRatio: '0.07' })).toBe(
      'Expense ratio 0.07%.',
    );
    expect(recommendationText('Ranked.LowCost', { expenseRatio: '0.10' })).toBe(
      'Expense ratio 0.1%.',
    );
    expect(recommendationText('Ranked.LowCost', { expenseRatio: '0.080' })).toBe(
      'Expense ratio 0.08%.',
    );
    expect(
      recommendationText('Ineligible.HorizonTooShort', { minYears: '7', bandLowerBound: '6' }),
    ).toBe('Needs a horizon of at least 7 years; yours starts at 6.');
    expect(
      recommendationText('Eligible.TargetDateInWindow', { yearsToTarget: '9', band: 'Y6_10' }),
    ).toBe('Its target date is 9 years away, inside your horizon.');
    expect(recommendationText('Ranked.ShortlistFull')).toBe(
      'Eligible, but the shortlist already has five funds.',
    );
  });

  it('words the risk distance by count', () => {
    expect(recommendationText('Ranked.RiskDistance', { distance: '0' })).toBe(
      'At your highest fund risk level.',
    );
    expect(recommendationText('Ranked.RiskDistance', { distance: '1' })).toBe(
      '1 level below your highest fund risk level.',
    );
    expect(recommendationText('Ranked.RiskDistance', { distance: '3' })).toBe(
      '3 levels below your highest fund risk level.',
    );
    expect(recommendationText('Ranked.RiskDistance', { distance: 'x' })).toBe(
      UNKNOWN_RECOMMENDATION_TEXT,
    );
  });

  it('falls back to a neutral text for unknown codes, missing or malformed parameters', () => {
    expect(recommendationText('Ranked.SomethingNew')).toBe(UNKNOWN_RECOMMENDATION_TEXT);
    expect(recommendationText('toString')).toBe(UNKNOWN_RECOMMENDATION_TEXT);
    expect(recommendationText('Eligible.RiskWithinProfile', { risk: '3' })).toBe(
      UNKNOWN_RECOMMENDATION_TEXT,
    );
    expect(recommendationText('Ranked.LowCost', { expenseRatio: 'abc' })).toBe(
      UNKNOWN_RECOMMENDATION_TEXT,
    );
    expect(recommendationText('Ranked.LowCost', { expenseRatio: '' })).toBe(
      UNKNOWN_RECOMMENDATION_TEXT,
    );
  });

  it('has a text for every ranking criterion and the target-date rule the methodology publishes', () => {
    const { rankingOrder, targetDate } = METHODOLOGY_V1.matching;
    for (const code of [...rankingOrder.primary, ...rankingOrder.shortlist]) {
      expect(Object.hasOwn(CRITERION_TEXT, code), code).toBe(true);
    }
    expect(Object.hasOwn(WINDOW_RULE_TEXT, targetDate.windowRule)).toBe(true);
    expect(criterionText('Newest')).toBe('Newest');
    expect(windowRuleText('other')).toBe('Target-date funds follow their own horizon rule.');
  });

  it('labels horizon bands and shows an unknown band as its code', () => {
    expect(horizonBandLabel('Y6_10')).toBe('6 to 10 years');
    expect(horizonBandLabel('Y99')).toBe('Y99');
  });
});

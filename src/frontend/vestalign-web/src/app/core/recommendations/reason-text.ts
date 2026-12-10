/**
 * English sentences for the recommendation reason, notice and citation codes (Brief #16). The Api decides which codes
 * apply and sends their parameters as strings (ADR-0002); the SPA only fills in and formats the numbers. An unknown
 * code or a missing parameter renders a neutral fallback and never breaks a page.
 */
export const RECOMMENDATION_TEXT: Readonly<Record<string, string>> = {
  'Eligible.RiskWithinProfile': 'Risk level {risk} of 5 is within your maximum of {max}.',
  'Ineligible.RiskAboveProfile': 'Risk level {risk} of 5 is above your maximum of {max}.',
  'Eligible.HorizonCovered':
    'Suited to horizons of {minYears} years or more; yours starts at {bandLowerBound}.',
  'Ineligible.HorizonTooShort':
    'Needs a horizon of at least {minYears} years; yours starts at {bandLowerBound}.',
  'Eligible.TargetDateInWindow':
    'Its target date is {yearsToTarget} years away, inside your horizon.',
  'Ineligible.TargetDateOutsideWindow':
    'Its target date is {yearsToTarget} years away, outside your horizon.',
  'Ranked.EquityShareMatch': 'About {share}% in stocks, closest to your target of {target}%.',
  'Ranked.LowCost': 'Expense ratio {expenseRatio}%.',
  'Ranked.RiskDistance': '{distance} levels below your highest fund risk level.',
  'Ranked.Diversified': 'Broadly diversified.',
  'Ranked.Concentrated': 'Concentrated in one area, so it ranks after diversified funds.',
  'Ranked.CategoryAlreadyRepresented': 'Another fund of the same category is already listed.',
  'Ranked.ShortlistFull': 'Eligible, but the shortlist already has five funds.',
  'Notice.NoPrimaryPick':
    'No single all-in-one fund fits your horizon and risk level. The shortlist shows the funds that do.',
  'Notice.CitationsUnavailable':
    'Prospectus excerpts are not available for this older recommendation.',
  'Citation.ProspectusNotIngested':
    'The prospectus has not been loaded yet. Read it at the source.',
  'Citation.SectionMissing': 'This section was not found in the prospectus.',
};

/** `Ranked.RiskDistance` for 0 and 1; larger distances use the template. */
const RISK_DISTANCE_SINGULAR: Readonly<Record<string, string>> = {
  '0': 'At your highest fund risk level.',
  '1': '1 level below your highest fund risk level.',
};

export const UNKNOWN_RECOMMENDATION_TEXT = 'An additional rule applied to this fund.';

/** How a parameter is shown: percentages as the fund card shows them (no trailing zeros), years and levels as integers; others as sent. */
const PARAMETER_FORMAT: Readonly<Record<string, 'integer' | 'percent'>> = {
  risk: 'integer',
  max: 'integer',
  minYears: 'integer',
  bandLowerBound: 'integer',
  yearsToTarget: 'integer',
  distance: 'integer',
  share: 'percent',
  target: 'percent',
  expenseRatio: 'percent',
};

const PLACEHOLDER = /\{(\w+)\}/g;

/** The parameter names a text uses, in order. */
export const placeholders = (text: string) => [...text.matchAll(PLACEHOLDER)].map((m) => m[1]);

const format = (name: string, value: string): string | undefined => {
  const kind = Object.hasOwn(PARAMETER_FORMAT, name) ? PARAMETER_FORMAT[name] : undefined;
  if (kind === undefined) {
    return value;
  }
  const number = Number(value);
  if (value.trim() === '' || !Number.isFinite(number)) {
    return undefined;
  }
  return kind === 'percent' ? number.toString() : Math.trunc(number).toString();
};

export function recommendationText(
  code: string,
  parameters: Readonly<Record<string, string>> = {},
): string {
  const template = Object.hasOwn(RECOMMENDATION_TEXT, code) ? RECOMMENDATION_TEXT[code] : undefined;
  if (template === undefined) {
    return UNKNOWN_RECOMMENDATION_TEXT;
  }
  if (code === 'Ranked.RiskDistance' && Object.hasOwn(parameters, 'distance')) {
    const distance = format('distance', parameters['distance']);
    if (distance !== undefined && Object.hasOwn(RISK_DISTANCE_SINGULAR, distance)) {
      return RISK_DISTANCE_SINGULAR[distance];
    }
  }
  let complete = true;
  const text = template.replace(PLACEHOLDER, (_, name: string) => {
    const value = Object.hasOwn(parameters, name) ? format(name, parameters[name]) : undefined;
    complete &&= value !== undefined;
    return value ?? '';
  });
  return complete ? text : UNKNOWN_RECOMMENDATION_TEXT;
}

/** The C1_HORIZON option codes as the recommendation header shows them. */
const HORIZON_BAND_LABEL: Readonly<Record<string, string>> = {
  LT1: 'Less than 1 year',
  Y1_2: '1 to 2 years',
  Y3_5: '3 to 5 years',
  Y6_10: '6 to 10 years',
  Y11_20: '11 to 20 years',
  GT20: 'More than 20 years',
};

export const horizonBandLabel = (code: string) =>
  Object.hasOwn(HORIZON_BAND_LABEL, code) ? HORIZON_BAND_LABEL[code] : code;

/** Ranking criterion codes of `GET /api/v1/methodology` (`matching.rankingOrder`). */
export const CRITERION_TEXT: Readonly<Record<string, string>> = {
  EquityShareDistance: 'Share in stocks closest to your target share',
  ExpenseRatio: 'Lower expense ratio',
  Ticker: 'Ticker, alphabetically',
  DiversifiedFirst: 'Diversified funds before funds concentrated in one area',
  RiskDistance: 'Risk level closest to your highest fund risk level',
};

/** Target-date window rules (`matching.targetDate.windowRule`). */
export const WINDOW_RULE_TEXT: Readonly<Record<string, string>> = {
  yearsToTargetWithinBand:
    'A target-date fund has no minimum horizon. It is eligible when the years until its target year fall inside the horizon you answered.',
};

export const criterionText = (code: string) =>
  Object.hasOwn(CRITERION_TEXT, code) ? CRITERION_TEXT[code] : code;
export const windowRuleText = (code: string) =>
  Object.hasOwn(WINDOW_RULE_TEXT, code)
    ? WINDOW_RULE_TEXT[code]
    : 'Target-date funds follow their own horizon rule.';

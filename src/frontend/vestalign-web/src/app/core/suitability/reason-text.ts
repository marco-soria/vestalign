/**
 * English sentences for the codes the Api returns (VA-D-126, Brief #10). Texts only: the Api decides which codes
 * apply (ADR-0002). An unknown code renders a neutral fallback and never breaks a page.
 */
export const PROFILE_TEXT: Readonly<Record<string, string>> = {
  Conservative: 'Conservative: protecting what you have matters more than growth.',
  Moderate: 'Moderate: some growth, with limited ups and downs.',
  Balanced: 'Balanced: growth and stability in similar measure.',
  AggressiveGrowth: 'Aggressive growth: long-term growth, accepting large ups and downs.',
};

export const REASON_TEXT: Readonly<Record<string, string>> = {
  'Cap.HorizonUnderOneYear':
    'You need this money within a year, so your capacity is limited to Conservative.',
  'Cap.HorizonUnderThreeYears':
    'You need this money within 3 years, so your capacity is limited to Moderate.',
  'Cap.HorizonUnderSixYears':
    'You need this money within 6 years, so your capacity is limited to Balanced.',
  'Cap.NoEmergencyFund': 'You have no emergency savings, so your capacity is limited to Moderate.',
  'Cap.HighLiquidityNeed':
    'You need more than half of this money for a known expense, so your capacity is limited to Conservative.',
  'Notice.ToleranceExceedsCapacity':
    'Your attitude to risk is well above what your situation can support. Your profile follows your situation.',
};

export const BINDING_AXIS_TEXT: Readonly<Record<string, string>> = {
  Capacity: 'Your financial situation set your profile.',
  Tolerance: 'Your attitude to risk set your profile.',
  Both: 'Your situation and your attitude to risk point to the same profile.',
};

/** Display names of profile levels ("AggressiveGrowth" reads "Aggressive growth"). */
const LEVEL_NAME: Readonly<Record<string, string>> = {
  Conservative: 'Conservative',
  Moderate: 'Moderate',
  Balanced: 'Balanced',
  AggressiveGrowth: 'Aggressive growth',
};

export const UNKNOWN_REASON_TEXT = 'An additional rule applied to your profile.';
export const UNKNOWN_PROFILE_TEXT = 'A profile this version cannot describe yet.';
export const UNKNOWN_BINDING_TEXT = 'Your answers set your profile.';

const own = (table: Readonly<Record<string, string>>, code: string) =>
  Object.hasOwn(table, code) ? table[code] : undefined;

export const levelName = (code: string) => own(LEVEL_NAME, code) ?? code;
export const profileText = (code: string) => own(PROFILE_TEXT, code) ?? UNKNOWN_PROFILE_TEXT;
export const reasonText = (code: string) => own(REASON_TEXT, code) ?? UNKNOWN_REASON_TEXT;
export const bindingAxisText = (code: string) =>
  own(BINDING_AXIS_TEXT, code) ?? UNKNOWN_BINDING_TEXT;

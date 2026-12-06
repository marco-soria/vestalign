import { METHODOLOGY_V1, P03_ASSESSMENT } from '../../../testing/suitability-fixtures';
import {
  bindingAxisText,
  levelName,
  profileText,
  reasonText,
  UNKNOWN_BINDING_TEXT,
  UNKNOWN_PROFILE_TEXT,
  UNKNOWN_REASON_TEXT,
} from './reason-text';

describe('reason texts', () => {
  it('has a sentence for every cap reason code the methodology publishes', () => {
    for (const cap of METHODOLOGY_V1.caps) {
      expect(reasonText(cap.reasonCode), cap.reasonCode).not.toBe(UNKNOWN_REASON_TEXT);
    }
  });

  it('has a description for every profile level the methodology publishes', () => {
    for (const band of METHODOLOGY_V1.levelBands) {
      expect(profileText(band.level), band.level).not.toBe(UNKNOWN_PROFILE_TEXT);
    }
  });

  it('has a sentence for the notice and every binding axis', () => {
    expect(reasonText(P03_ASSESSMENT.notices[0])).toBe(
      'Your attitude to risk is well above what your situation can support. Your profile follows your situation.',
    );
    expect(bindingAxisText('Capacity')).toBe('Your financial situation set your profile.');
    expect(bindingAxisText('Tolerance')).toBe('Your attitude to risk set your profile.');
    expect(bindingAxisText('Both')).toBe(
      'Your situation and your attitude to risk point to the same profile.',
    );
  });

  it('uses the exact texts from Brief #10', () => {
    expect(profileText('Moderate')).toBe('Moderate: some growth, with limited ups and downs.');
    expect(reasonText('Cap.HorizonUnderThreeYears')).toBe(
      'You need this money within 3 years, so your capacity is limited to Moderate.',
    );
    expect(levelName('AggressiveGrowth')).toBe('Aggressive growth');
  });

  it('falls back to neutral texts for unknown codes, including inherited property names', () => {
    expect(reasonText('Cap.SomethingNew')).toBe(UNKNOWN_REASON_TEXT);
    expect(reasonText('toString')).toBe(UNKNOWN_REASON_TEXT);
    expect(profileText('Speculative')).toBe(UNKNOWN_PROFILE_TEXT);
    expect(bindingAxisText('Neither')).toBe(UNKNOWN_BINDING_TEXT);
    expect(levelName('Speculative')).toBe('Speculative');
  });
});

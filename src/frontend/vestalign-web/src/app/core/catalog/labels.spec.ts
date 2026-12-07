import { ASSET_CLASSES, HORIZON_CLASSES, MANAGEMENT_STYLES, VEHICLES } from '../api/catalog-api';
import { SECTION_KINDS } from '../api/prospectus-api';
import {
  ASSET_CLASS_LABEL,
  assetClassLabel,
  HORIZON_CLASS_LABEL,
  horizonClassLabel,
  INGESTION_STATUS_TEXT,
  MANAGEMENT_STYLE_LABEL,
  PROSPECTUS_ERROR_TEXT,
  prospectusErrorText,
  riskText,
  SECTION_LABEL,
  sectionLabel,
  VEHICLE_LABEL,
  vehicleLabel,
  warningText,
} from './labels';

/** Every code the Api can send, per Domain enum or error list (Brief #11/#12). A new code without a label fails here. */
const PROSPECTUS_CODES = [
  'Prospectus.NotIngested',
  'Prospectus.SectionNotFound',
  'Prospectus.FileRequired',
  'Prospectus.FileTooLarge',
  'Prospectus.TooLarge',
  'Prospectus.NotPdf',
  'Prospectus.Unreadable',
  'Prospectus.HostNotAllowed',
  'Prospectus.RedirectRejected',
  'Prospectus.SourceUnavailable',
];

describe('catalog labels', () => {
  it.each([
    ['vehicle', VEHICLES, VEHICLE_LABEL],
    ['asset class', ASSET_CLASSES, ASSET_CLASS_LABEL],
    ['management style', MANAGEMENT_STYLES, MANAGEMENT_STYLE_LABEL],
    ['horizon class', HORIZON_CLASSES, HORIZON_CLASS_LABEL],
    ['section', SECTION_KINDS, SECTION_LABEL],
    ['ingestion status', ['Created', 'Unchanged', 'Reinstated'], INGESTION_STATUS_TEXT],
  ] as const)('has a label for every %s code', (_, codes, table) => {
    const labels: Readonly<Record<string, string>> = table;
    for (const code of codes) {
      expect(Object.hasOwn(labels, code) && labels[code].length > 0, code).toBe(true);
    }
    expect(Object.keys(labels).sort()).toEqual([...codes].sort());
  });

  it('writes enum codes as people read them', () => {
    expect([vehicleLabel('Etf'), vehicleLabel('MutualFund')]).toEqual(['ETF', 'Mutual fund']);
    expect(assetClassLabel('FixedIncome')).toBe('Fixed income');
    expect(horizonClassLabel('ShortTermBond')).toBe('Short-term bond');
    expect(riskText(3)).toBe('3 of 5');
  });

  it('has a text for every Prospectus error code and nothing else', () => {
    expect(Object.keys(PROSPECTUS_ERROR_TEXT).sort()).toEqual([...PROSPECTUS_CODES].sort());
    expect(prospectusErrorText('Instrument.NotFound')).toBeUndefined();
    expect(prospectusErrorText(undefined)).toBeUndefined();
  });

  it('names the section of a warning and survives an unknown code', () => {
    expect(warningText('Prospectus.SectionTruncated', 'PrincipalRisks')).toBe(
      'A section was cut at the length limit: Principal risks.',
    );
    expect(warningText('Prospectus.Other', 'NewKind')).toBe('Warning: NewKind.');
  });

  it('falls back to the code for a code this version does not know', () => {
    expect(vehicleLabel('Bond')).toBe('Bond');
    expect(sectionLabel('toString')).toBe('toString');
  });
});

import { signal } from '@angular/core';
import { InstrumentDetail, InstrumentPage, InstrumentSummary } from '../app/core/api/catalog-api';
import { MeApi } from '../app/core/api/me-api';
import { Prospectus } from '../app/core/api/prospectus-api';

/** Synthetic catalog data shaped like the Api's responses; no Vanguard text (Brief #13). */
export const summary = (
  n: number,
  overrides: Partial<InstrumentSummary> = {},
): InstrumentSummary => ({
  ticker: `TST${String.fromCharCode(64 + n)}`,
  name: `Sample Fund ${n}`,
  vehicle: n % 2 ? 'Etf' : 'MutualFund',
  assetClass: 'FixedIncome',
  vanguardCategory: 'Sample Category',
  riskLevel: 2,
  expenseRatioPercent: 0.05,
  isActive: true,
  ...overrides,
});

export const catalogPage = (
  items: InstrumentSummary[],
  totalCount = items.length,
  page = 1,
): InstrumentPage => ({
  items,
  page,
  pageSize: 20,
  totalCount,
  snapshotDate: '2026-12-05',
  attribution: 'Sample attribution line.',
  disclaimer: 'Sample disclaimer.',
});

export const DETAIL: InstrumentDetail = {
  ticker: 'TSTB',
  vanguardFundId: '0001',
  name: 'Sample Balanced Fund',
  vehicle: 'MutualFund',
  assetClass: 'MultiAsset',
  vanguardStyle: 'Balanced',
  vanguardType: 'Balanced',
  vanguardCategory: 'Sample Allocation',
  managementStyle: 'Index',
  expenseRatioPercent: 0.07,
  expenseRatioAsOf: '2026-04-29',
  riskLevel: 3,
  minimumInitialInvestmentUsd: 3000,
  inceptionDate: '2000-11-13',
  horizonClass: 'ModerateAllocation',
  minimumHorizonYears: 5,
  equitySharePercent: 60,
  targetYear: null,
  profileUrl: 'https://example.com/profile',
  literatureUrl: 'https://example.com/literature',
  summaryProspectusUrl: 'https://example.com/prospectus.pdf',
  isActive: true,
  snapshotDate: '2026-12-05',
  attribution: 'Sample attribution line.',
  disclaimer: 'Sample disclaimer.',
};

export const PROSPECTUS: Prospectus = {
  ticker: 'TSTB',
  documentId: '0193a0b0-0000-7000-8000-000000000001',
  hash: 'ab'.repeat(32),
  pageCount: 4,
  source: 'Uploaded',
  sourceUrl: null,
  ingestedAt: '2026-12-06T09:30:00+00:00',
  sections: [
    { kind: 'InvestmentObjective', ordinal: 0, length: 120, isTruncated: false },
    { kind: 'PrincipalRisks', ordinal: 1, length: 4200, isTruncated: true },
  ],
  missingKinds: ['Performance'],
  warnings: [{ code: 'Prospectus.SectionTruncated', kind: 'PrincipalRisks' }],
  attribution: 'Sample prospectus attribution.',
};

/** A MeApi stand-in for pages that read `current()`. */
export const meProvider = (isCatalogAdmin: boolean) => ({
  provide: MeApi,
  useValue: {
    current: signal({ userId: 'u1', isCatalogAdmin, createdAt: '2026-12-01T00:00:00+00:00' }),
  },
});

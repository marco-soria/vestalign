import {
  Citation,
  InstrumentSnapshot,
  RankedInstrument,
  Reason,
  Recommendation,
} from '../app/core/api/recommendations-api';

/** Synthetic recommendation data shaped like the Api's responses; no Vanguard text (Brief #16). */
export const snapshot = (
  ticker: string,
  overrides: Partial<InstrumentSnapshot> = {},
): InstrumentSnapshot => ({
  ticker,
  name: `Sample Fund ${ticker}`,
  vehicle: 'Etf',
  assetClass: 'Equity',
  vanguardCategory: `Category ${ticker}`,
  riskLevel: 4,
  expenseRatioPercent: 0.03,
  expenseRatioAsOf: '2026-04-29',
  horizonClass: 'BroadEquity',
  minimumHorizonYears: 5,
  equitySharePercent: null,
  targetYear: null,
  ...overrides,
});

export const included = (
  section: Citation['section'],
  excerpt: string,
  truncated = false,
): Citation => ({
  section,
  status: 'Citation.Included',
  excerpt,
  truncated,
  document: {
    id: '0193f000-0000-7000-8000-000000000001',
    hashPrefix: 'abcdef12',
    ingestedAt: '2026-12-06T10:00:00Z',
    pageCount: 4,
    source: 'https://example.test/sample.pdf',
  },
  summaryProspectusUrl: 'https://example.test/sample.pdf',
});

export const notIngested = (section: Citation['section']): Citation => ({
  section,
  status: 'Citation.ProspectusNotIngested',
  excerpt: null,
  truncated: false,
  document: null,
  summaryProspectusUrl: 'https://example.test/not-ingested.pdf',
});

export const sectionMissing = (section: Citation['section']): Citation => ({
  ...included(section, ''),
  status: 'Citation.SectionMissing',
  excerpt: null,
});

const shortlisted = (ticker: string): RankedInstrument => ({
  instrument: snapshot(ticker),
  reasons: [
    { code: 'Ranked.Diversified', parameters: {} },
    { code: 'Ranked.RiskDistance', parameters: { distance: '0' } },
    { code: 'Ranked.LowCost', parameters: { expenseRatio: '0.03' } },
  ],
  citations: [notIngested('InvestmentObjective'), notIngested('PrincipalRisks')],
});

const RISK_OK: Reason = { code: 'Eligible.RiskWithinProfile', parameters: { risk: '4', max: '4' } };
const HORIZON_OK: Reason = {
  code: 'Eligible.HorizonCovered',
  parameters: { minYears: '5', bandLowerBound: '6' },
};

export const BALANCED: Recommendation = {
  id: '0193f000-0000-7000-8000-0000000000aa',
  assessmentId: '0193f000-0000-7000-8000-0000000000bb',
  createdAt: '2026-12-06T10:00:00Z',
  profile: { level: 'Balanced', horizonBand: 'Y6_10', maxInstrumentRisk: 4, targetEquityShare: 60 },
  evaluationYear: 2026,
  policyVersions: { suitability: 1, catalog: 1 },
  citationPolicyVersion: 1,
  catalogSnapshotDate: '2026-12-05',
  primary: {
    instrument: snapshot('TSTP', {
      vehicle: 'MutualFund',
      assetClass: 'MultiAsset',
      riskLevel: 3,
      expenseRatioPercent: 0.07,
      horizonClass: 'ModerateAllocation',
      equitySharePercent: 60,
    }),
    reasons: [
      { code: 'Ranked.EquityShareMatch', parameters: { share: '60', target: '60' } },
      { code: 'Ranked.LowCost', parameters: { expenseRatio: '0.07' } },
    ],
    citations: [
      included('InvestmentObjective', 'The fund seeks <b>growth</b> and income.'),
      included('PrincipalRisks', 'Share prices can fall sharply…', true),
    ],
  },
  shortlist: ['TSA1', 'TSA2', 'TSA3', 'TSA4', 'TSA5'].map(shortlisted),
  notices: [],
  counts: { evaluated: 8, eligible: 7, inactiveSkipped: 1 },
  outcomes: [
    ...['TSA1', 'TSA2', 'TSA3', 'TSA4', 'TSA5', 'TSTP'].map((ticker) => ({
      ticker,
      eligible: true,
      reasons: [RISK_OK, HORIZON_OK],
    })),
    {
      ticker: 'TSXA',
      eligible: false,
      reasons: [
        { code: 'Ineligible.RiskAboveProfile', parameters: { risk: '5', max: '4' } },
        HORIZON_OK,
      ],
    },
    {
      ticker: 'TSZB',
      eligible: true,
      reasons: [RISK_OK, HORIZON_OK, { code: 'Ranked.ShortlistFull', parameters: {} }],
    },
  ],
  attribution: 'Sample attribution line.',
  disclaimer: 'Sample disclaimer.',
  narrative: {
    templateVersion: 1,
    paragraphs: [
      'Your risk profile is Balanced for a horizon of 6 to 10 years.',
      'The primary pick is Test Primary Fund (TSTP).',
    ],
    context: null,
  },
};

export const NO_PRIMARY: Recommendation = {
  ...BALANCED,
  profile: {
    level: 'Conservative',
    horizonBand: 'Y1_2',
    maxInstrumentRisk: 2,
    targetEquityShare: 20,
  },
  primary: null,
  shortlist: BALANCED.shortlist.slice(0, 3),
  notices: ['Notice.NoPrimaryPick'],
};

import { AssetClass, HorizonClass, ManagementStyle, Vehicle } from '../api/catalog-api';
import { IngestionStatus } from '../api/admin-catalog-api';
import { SectionKind } from '../api/prospectus-api';

/**
 * Display texts for the catalog codes the Api returns (Brief #13): labels live in the SPA, like the reason texts.
 * `Record<Union, string>` makes a missing label a compile error; `labels.spec.ts` checks every code at runtime too.
 * An unknown code (a newer Api) renders as the code itself and never breaks a page.
 */
export const VEHICLE_LABEL: Readonly<Record<Vehicle, string>> = {
  Etf: 'ETF',
  MutualFund: 'Mutual fund',
};

export const ASSET_CLASS_LABEL: Readonly<Record<AssetClass, string>> = {
  Cash: 'Cash',
  FixedIncome: 'Fixed income',
  MultiAsset: 'Multi-asset',
  Equity: 'Equity',
};

export const MANAGEMENT_STYLE_LABEL: Readonly<Record<ManagementStyle, string>> = {
  Index: 'Index',
  Active: 'Active',
};

export const HORIZON_CLASS_LABEL: Readonly<Record<HorizonClass, string>> = {
  Cash: 'Cash',
  ShortTermBond: 'Short-term bond',
  CoreBond: 'Core bond',
  ConservativeAllocation: 'Conservative allocation',
  LongTermBond: 'Long-term bond',
  ModerateAllocation: 'Moderate allocation',
  BroadEquity: 'Broad equity',
  TargetDate: 'Target date',
  ConcentratedEquity: 'Concentrated equity',
};

export const SECTION_LABEL: Readonly<Record<SectionKind, string>> = {
  InvestmentObjective: 'Investment objective',
  FeesAndExpenses: 'Fees and expenses',
  PortfolioTurnover: 'Portfolio turnover',
  PrincipalInvestmentStrategies: 'Principal investment strategies',
  PrincipalRisks: 'Principal risks',
  Performance: 'Performance',
  InvestmentAdvisor: 'Investment advisor',
  PortfolioManagers: 'Portfolio managers',
  PurchaseAndSale: 'Purchase and sale',
  TaxInformation: 'Tax information',
  FinancialIntermediaries: 'Financial intermediaries',
};

export const INGESTION_STATUS_TEXT: Readonly<Record<IngestionStatus, string>> = {
  Created: 'Created: this file is now the current prospectus.',
  Unchanged: 'Unchanged: this file is already the current prospectus.',
  Reinstated: 'Reinstated: an earlier version of this prospectus is current again.',
};

/** Ingestion warnings (`ProspectusWarning.code`); the section follows the text. */
export const WARNING_TEXT: Readonly<Record<string, string>> = {
  'Prospectus.CitationSectionMissing': 'A section used for citations was not found',
  'Prospectus.SectionTruncated': 'A section was cut at the length limit',
};

/** Texts for every `Prospectus.*` error code of the ingestion and read endpoints. */
export const PROSPECTUS_ERROR_TEXT: Readonly<Record<string, string>> = {
  'Prospectus.NotIngested': 'No prospectus has been ingested for this instrument yet.',
  'Prospectus.SectionNotFound': 'The current prospectus has no such section.',
  'Prospectus.FileRequired': 'Choose a PDF file to upload.',
  'Prospectus.FileTooLarge': 'The file is larger than 10 MB.',
  'Prospectus.TooLarge': 'The prospectus at the source is larger than 10 MB.',
  'Prospectus.NotPdf': 'The file is not a PDF.',
  'Prospectus.Unreadable':
    'No text could be read from the PDF (a scanned document cannot be ingested).',
  'Prospectus.HostNotAllowed': 'The prospectus URL is not on the allowed host.',
  'Prospectus.RedirectRejected': 'The prospectus source answered with a redirect.',
  'Prospectus.SourceUnavailable': 'The prospectus source could not be reached. Try again later.',
};

const own = (table: Readonly<Record<string, string>>, code: string) =>
  Object.hasOwn(table, code) ? table[code] : undefined;

export const vehicleLabel = (code: string) => own(VEHICLE_LABEL, code) ?? code;
export const assetClassLabel = (code: string) => own(ASSET_CLASS_LABEL, code) ?? code;
export const managementStyleLabel = (code: string) => own(MANAGEMENT_STYLE_LABEL, code) ?? code;
export const horizonClassLabel = (code: string) => own(HORIZON_CLASS_LABEL, code) ?? code;
export const sectionLabel = (code: string) => own(SECTION_LABEL, code) ?? code;
export const ingestionStatusText = (code: string) => own(INGESTION_STATUS_TEXT, code) ?? code;
export const warningText = (code: string, kind: string) =>
  `${own(WARNING_TEXT, code) ?? 'Warning'}: ${sectionLabel(kind)}.`;
/** The text for a `Prospectus.*` code, or undefined for any other code (the caller falls back to `errorMessage`). */
export const prospectusErrorText = (code: string | undefined) =>
  code === undefined ? undefined : own(PROSPECTUS_ERROR_TEXT, code);

/** "3 of 5": the Vanguard risk scale, as text (never colour alone). */
export const riskText = (level: number) => `${level} of 5`;

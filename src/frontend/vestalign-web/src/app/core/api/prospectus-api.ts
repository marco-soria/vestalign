import { httpResource } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { API_BASE } from './api-base';

export const SECTION_KINDS = [
  'InvestmentObjective',
  'FeesAndExpenses',
  'PortfolioTurnover',
  'PrincipalInvestmentStrategies',
  'PrincipalRisks',
  'Performance',
  'InvestmentAdvisor',
  'PortfolioManagers',
  'PurchaseAndSale',
  'TaxInformation',
  'FinancialIntermediaries',
] as const;

export type SectionKind = (typeof SECTION_KINDS)[number];

/** 404 on `GET …/prospectus` before the first ingestion. */
export const NOT_INGESTED = 'Prospectus.NotIngested';

export interface ProspectusWarning {
  readonly code: string;
  readonly kind: SectionKind;
}

export interface SectionSummary {
  readonly kind: SectionKind;
  readonly ordinal: number;
  readonly length: number;
  readonly isTruncated: boolean;
}

/** The current summary prospectus without section text (text is admin-only until citations, #15). */
export interface Prospectus {
  readonly ticker: string;
  readonly documentId: string;
  readonly hash: string;
  readonly pageCount: number;
  readonly source: 'Fetched' | 'Uploaded';
  readonly sourceUrl: string | null;
  readonly ingestedAt: string;
  readonly sections: readonly SectionSummary[];
  readonly missingKinds: readonly SectionKind[];
  readonly warnings: readonly ProspectusWarning[];
  readonly attribution: string;
}

@Injectable({ providedIn: 'root' })
export class ProspectusApi {
  private readonly base = `${inject(API_BASE)}/instruments`;

  /** `GET /api/v1/instruments/{ticker}/prospectus`; 404 `Prospectus.NotIngested` before the first ingestion. */
  prospectus(ticker: () => string | undefined) {
    return httpResource<Prospectus>(() => {
      const value = ticker();
      return value ? `${this.base}/${encodeURIComponent(value)}/prospectus` : undefined;
    });
  }
}

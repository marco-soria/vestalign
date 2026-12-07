import { httpResource } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { API_BASE } from './api-base';
import { Page } from './assessments-api';

/** The catalog enums as the Api sends them (Domain `Catalog`). Labels live in `core/catalog/labels.ts`. */
export const VEHICLES = ['Etf', 'MutualFund'] as const;
export const ASSET_CLASSES = ['Cash', 'FixedIncome', 'MultiAsset', 'Equity'] as const;
export const MANAGEMENT_STYLES = ['Index', 'Active'] as const;
export const HORIZON_CLASSES = [
  'Cash',
  'ShortTermBond',
  'CoreBond',
  'ConservativeAllocation',
  'LongTermBond',
  'ModerateAllocation',
  'BroadEquity',
  'TargetDate',
  'ConcentratedEquity',
] as const;

export type Vehicle = (typeof VEHICLES)[number];
export type AssetClass = (typeof ASSET_CLASSES)[number];
export type ManagementStyle = (typeof MANAGEMENT_STYLES)[number];
export type HorizonClass = (typeof HORIZON_CLASSES)[number];

export interface InstrumentSummary {
  readonly ticker: string;
  readonly name: string;
  readonly vehicle: Vehicle;
  readonly assetClass: AssetClass;
  readonly vanguardCategory: string;
  readonly riskLevel: number;
  readonly expenseRatioPercent: number;
  readonly isActive: boolean;
}

export interface InstrumentPage extends Page<InstrumentSummary> {
  readonly snapshotDate: string;
  readonly attribution: string;
  readonly disclaimer: string;
}

export interface InstrumentDetail {
  readonly ticker: string;
  readonly vanguardFundId: string;
  readonly name: string;
  readonly vehicle: Vehicle;
  readonly assetClass: AssetClass;
  readonly vanguardStyle: string;
  readonly vanguardType: string;
  readonly vanguardCategory: string;
  readonly managementStyle: ManagementStyle;
  readonly expenseRatioPercent: number;
  readonly expenseRatioAsOf: string;
  readonly riskLevel: number;
  readonly minimumInitialInvestmentUsd: number;
  readonly inceptionDate: string;
  readonly horizonClass: HorizonClass;
  readonly minimumHorizonYears: number | null;
  readonly equitySharePercent: number | null;
  readonly targetYear: number | null;
  readonly profileUrl: string;
  readonly literatureUrl: string;
  readonly summaryProspectusUrl: string;
  readonly isActive: boolean;
  readonly snapshotDate: string;
  readonly attribution: string;
  readonly disclaimer: string;
}

/** The list sort whitelist: a field, `-` for descending. */
export type CatalogSortField = 'ticker' | 'expenseRatio' | 'riskLevel';
export type CatalogSort = CatalogSortField | `-${CatalogSortField}`;

export interface CatalogListParams {
  readonly page: number;
  readonly pageSize: number;
  readonly sort: CatalogSort;
  readonly assetClass: AssetClass | null;
  readonly maxRiskLevel: number | null;
  /** True: active instruments (the default list); false: inactive ones (admins). */
  readonly active: boolean;
}

/** `GET /api/v1/instruments` and `/{ticker}`: signed-in users only (Brief #11). */
@Injectable({ providedIn: 'root' })
export class CatalogApi {
  private readonly url = `${inject(API_BASE)}/instruments`;

  /** One catalog page; reloads when `params` changes. Unset filters are not sent. */
  list(params: () => CatalogListParams) {
    return httpResource<InstrumentPage>(() => {
      const { page, pageSize, sort, assetClass, maxRiskLevel, active } = params();
      return {
        url: this.url,
        params: {
          page,
          pageSize,
          sort,
          ...(assetClass === null ? {} : { assetClass }),
          ...(maxRiskLevel === null ? {} : { maxRiskLevel }),
          ...(active ? {} : { active: false }),
        },
      };
    });
  }

  /**
   * One instrument, active or not; 404 `Instrument.NotFound`. Its version is the `ETag` response header
   * (`resource.headers()?.get('ETag')`), sent back in `If-Match` by the admin actions.
   */
  instrument(ticker: () => string | undefined) {
    return httpResource<InstrumentDetail>(() => {
      const value = ticker();
      return value ? `${this.url}/${encodeURIComponent(value)}` : undefined;
    });
  }
}

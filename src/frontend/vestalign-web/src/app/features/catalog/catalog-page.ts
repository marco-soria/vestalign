import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { MatSlideToggle } from '@angular/material/slide-toggle';
import { MatSort, MatSortHeader, Sort } from '@angular/material/sort';
import {
  MatCell,
  MatCellDef,
  MatColumnDef,
  MatHeaderCell,
  MatHeaderCellDef,
  MatHeaderRow,
  MatHeaderRowDef,
  MatRow,
  MatRowDef,
  MatTable,
} from '@angular/material/table';
import { ActivatedRoute, Params, Router, RouterLink } from '@angular/router';
import {
  ASSET_CLASSES,
  AssetClass,
  CatalogApi,
  CatalogSort,
  CatalogSortField,
} from '../../core/api/catalog-api';
import { MeApi } from '../../core/api/me-api';
import { assetClassLabel, riskText, vehicleLabel } from '../../core/catalog/labels';
import { errorMessage } from '../../core/http/problem-details.interceptor';

export const CATALOG_PAGE_SIZE = 20;

const RISK_LEVELS = [1, 2, 3, 4, 5];
const SORTS: readonly string[] = (['ticker', 'expenseRatio', 'riskLevel'] as const).flatMap((f) => [
  f,
  `-${f}`,
]);

/** A whole number from 1 up, or undefined. */
const positiveInteger = (value: string | null) =>
  value !== null && /^[1-9]\d{0,5}$/.test(value) ? Number(value) : undefined;

/**
 * The instrument catalog, filtered, sorted and paged by the Api (the SPA never re-sorts, ADR-0002). The list state
 * lives in the URL (`?assetClass=&maxRisk=&sort=&page=&inactiveOnly=`, VA-R-024), so back from a detail page restores
 * it; an invalid value falls back to its default.
 */
@Component({
  selector: 'app-catalog-page',
  imports: [
    RouterLink,
    MatFormField,
    MatLabel,
    MatInput,
    MatPaginator,
    MatSlideToggle,
    MatSort,
    MatSortHeader,
    MatTable,
    MatColumnDef,
    MatHeaderCell,
    MatHeaderCellDef,
    MatCell,
    MatCellDef,
    MatHeaderRow,
    MatHeaderRowDef,
    MatRow,
    MatRowDef,
  ],
  templateUrl: './catalog-page.html',
  styleUrl: './catalog-page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export default class CatalogPage {
  protected readonly pageSize = CATALOG_PAGE_SIZE;
  protected readonly columns = [
    'ticker',
    'name',
    'vehicle',
    'assetClass',
    'category',
    'riskLevel',
    'expenseRatio',
    'status',
  ];
  protected readonly assetClasses = ASSET_CLASSES;
  protected readonly riskLevels = RISK_LEVELS;

  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly query = toSignal(this.route.queryParamMap, {
    initialValue: this.route.snapshot.queryParamMap,
  });

  /** One-based, like the Api. */
  protected readonly page = computed(() => positiveInteger(this.query().get('page')) ?? 1);
  protected readonly sort = computed(() => {
    const value = this.query().get('sort');
    return value !== null && SORTS.includes(value) ? (value as CatalogSort) : 'ticker';
  });
  protected readonly sortField = computed(() => this.sort().replace(/^-/, ''));
  protected readonly sortDirection = computed(() => (this.sort().startsWith('-') ? 'desc' : 'asc'));
  protected readonly assetClass = computed(() => {
    const value = this.query().get('assetClass');
    return ASSET_CLASSES.find((c) => c === value) ?? null;
  });
  protected readonly maxRiskLevel = computed(() => {
    const value = positiveInteger(this.query().get('maxRisk'));
    return value !== undefined && RISK_LEVELS.includes(value) ? value : null;
  });
  protected readonly inactiveOnly = computed(() => this.query().get('inactiveOnly') === 'true');

  private readonly me = inject(MeApi);
  protected readonly isCatalogAdmin = computed(() => this.me.current()?.isCatalogAdmin === true);

  protected readonly catalog = inject(CatalogApi).list(() => ({
    page: this.page(),
    pageSize: CATALOG_PAGE_SIZE,
    sort: this.sort(),
    assetClass: this.assetClass(),
    maxRiskLevel: this.maxRiskLevel(),
    // Only an admin can turn the toggle on; the Api returns the same rows to anyone who asks.
    active: !(this.inactiveOnly() && this.isCatalogAdmin()),
  }));

  protected readonly assetClassLabel = assetClassLabel;
  protected readonly vehicleLabel = vehicleLabel;
  protected readonly riskText = riskText;
  protected readonly errorMessage = errorMessage;

  protected changeAssetClass(value: string): void {
    this.filter({ assetClass: (value as AssetClass) || null });
  }

  protected changeMaxRisk(value: string): void {
    this.filter({ maxRisk: value || null });
  }

  protected changeInactiveOnly(checked: boolean): void {
    this.filter({ inactiveOnly: checked || null });
  }

  /** A page change is a new history entry, so back returns to the previous page. */
  protected changePage(event: PageEvent): void {
    void this.navigate({ page: event.pageIndex === 0 ? null : event.pageIndex + 1 }, false);
  }

  protected changeSort(event: Sort): void {
    const field = event.active as CatalogSortField;
    const sort: CatalogSort = event.direction === 'desc' ? `-${field}` : field;
    this.filter({ sort: sort === 'ticker' ? null : sort });
  }

  /** Filters and sort replace the current entry and go back to page 1. Defaults leave the URL (null). */
  private filter(params: Params): void {
    void this.navigate({ ...params, page: null }, true);
  }

  /** Rides along to the detail page, whose back link returns to this list state (VA-R-029). */
  protected listState(): { catalogUrl: string } {
    return { catalogUrl: this.router.url };
  }

  private navigate(params: Params, replaceUrl: boolean) {
    return this.router.navigate([], {
      relativeTo: this.route,
      queryParams: params,
      queryParamsHandling: 'merge',
      replaceUrl,
    });
  }
}

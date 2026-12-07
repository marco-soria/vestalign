import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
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
import { RouterLink } from '@angular/router';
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

/** The instrument catalog, filtered, sorted and paged by the Api (the SPA never re-sorts, ADR-0002). */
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
  protected readonly riskLevels = [1, 2, 3, 4, 5];

  /** One-based, like the Api. */
  protected readonly page = signal(1);
  protected readonly sort = signal<CatalogSort>('ticker');
  protected readonly assetClass = signal<AssetClass | null>(null);
  protected readonly maxRiskLevel = signal<number | null>(null);
  protected readonly showInactive = signal(false);

  private readonly me = inject(MeApi);
  protected readonly isCatalogAdmin = computed(() => this.me.current()?.isCatalogAdmin === true);

  protected readonly catalog = inject(CatalogApi).list(() => ({
    page: this.page(),
    pageSize: CATALOG_PAGE_SIZE,
    sort: this.sort(),
    assetClass: this.assetClass(),
    maxRiskLevel: this.maxRiskLevel(),
    // Only an admin can turn the toggle on; the Api returns the same rows to anyone who asks.
    active: !(this.showInactive() && this.isCatalogAdmin()),
  }));

  protected readonly assetClassLabel = assetClassLabel;
  protected readonly vehicleLabel = vehicleLabel;
  protected readonly riskText = riskText;
  protected readonly errorMessage = errorMessage;

  protected changeAssetClass(value: string): void {
    this.assetClass.set(value === '' ? null : (value as AssetClass));
    this.page.set(1);
  }

  protected changeMaxRisk(value: string): void {
    this.maxRiskLevel.set(value === '' ? null : Number(value));
    this.page.set(1);
  }

  protected changeShowInactive(checked: boolean): void {
    this.showInactive.set(checked);
    this.page.set(1);
  }

  protected changePage(event: PageEvent): void {
    this.page.set(event.pageIndex + 1);
  }

  protected changeSort(event: Sort): void {
    const field = event.active as CatalogSortField;
    this.sort.set(event.direction === 'desc' ? `-${field}` : field);
    this.page.set(1);
  }
}

import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatAnchor } from '@angular/material/button';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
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
import { AssessmentSort, AssessmentsApi } from '../../core/api/assessments-api';
import { errorMessage } from '../../core/http/problem-details.interceptor';
import { levelName } from '../../core/suitability/reason-text';

export const HISTORY_PAGE_SIZE = 20;

/** Past assessments of the signed-in user, paged and sorted by the Api (VA-D-129). */
@Component({
  selector: 'app-history-page',
  imports: [
    DatePipe,
    RouterLink,
    MatAnchor,
    MatPaginator,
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
  templateUrl: './history-page.html',
  styleUrl: './history-page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export default class HistoryPage {
  protected readonly pageSize = HISTORY_PAGE_SIZE;
  protected readonly columns = ['completedAt', 'profile', 'policyVersion'];
  /** One-based, like the Api. */
  protected readonly page = signal(1);
  protected readonly sort = signal<AssessmentSort>('-completedAt');
  protected readonly history = inject(AssessmentsApi).list(() => ({
    page: this.page(),
    pageSize: HISTORY_PAGE_SIZE,
    sort: this.sort(),
  }));

  protected readonly levelName = levelName;
  protected readonly errorMessage = errorMessage;

  protected changePage(event: PageEvent): void {
    this.page.set(event.pageIndex + 1);
  }

  protected changeSort(event: Sort): void {
    this.sort.set(event.direction === 'asc' ? 'completedAt' : '-completedAt');
    this.page.set(1);
  }
}

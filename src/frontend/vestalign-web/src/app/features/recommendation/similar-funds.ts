import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { ExplorationApi, SimilarFunds as SimilarFundsResult } from '../../core/api/exploration-api';
import { sourceNotCurrentText } from '../../core/exploration/exploration-text';
import { errorMessage } from '../../core/http/problem-details.interceptor';
import { ExplorationResults } from './exploration-results';

let nextId = 0;

/**
 * "Similar funds" on a primary or shortlist card: a disclosure button that loads the result once, on first open.
 */
@Component({
  selector: 'app-similar-funds',
  imports: [MatButton, ExplorationResults],
  template: `
    <button
      matButton="outlined"
      type="button"
      [attr.aria-expanded]="open()"
      [attr.aria-controls]="panelId"
      (click)="toggle()"
    >
      Similar funds
    </button>
    <section
      class="panel"
      [id]="panelId"
      [hidden]="!open()"
      [attr.aria-labelledby]="panelId + '-title'"
    >
      <h4 [id]="panelId + '-title'">
        Eligible funds whose prospectus reads most like {{ ticker() }}
      </h4>
      @if (result(); as r) {
        <app-exploration-results
          [items]="r.items"
          [excluded]="r.excludedWithoutCurrentEmbeddings"
          [attribution]="r.attribution"
          [emptyText]="r.sourceHasCurrentEmbeddings ? null : notCurrent(ticker())"
        />
      } @else if (error(); as message) {
        <p role="alert">{{ message }}</p>
      } @else if (open()) {
        <p role="status">Loading similar funds…</p>
      }
    </section>
  `,
  styles: `
    .panel {
      margin-block-start: 0.5rem;
    }

    h4 {
      margin: 0.5rem 0;
      font: var(--mat-sys-title-small);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SimilarFunds {
  readonly assessmentId = input.required<string>();
  readonly ticker = input.required<string>();

  private readonly api = inject(ExplorationApi);
  protected readonly panelId = `similar-funds-${nextId++}`;
  protected readonly open = signal(false);
  protected readonly result = signal<SimilarFundsResult | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly notCurrent = sourceNotCurrentText;
  private loading = false;

  protected async toggle(): Promise<void> {
    this.open.update((o) => !o);
    if (!this.open() || this.result() || this.loading) {
      return;
    }
    this.loading = true;
    this.error.set(null);
    try {
      this.result.set(await this.api.similar(this.assessmentId(), this.ticker()));
    } catch (error: unknown) {
      this.error.set(errorMessage(error));
    } finally {
      this.loading = false;
    }
  }
}

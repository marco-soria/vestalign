import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { Recommendation, RecommendationsApi } from '../../core/api/recommendations-api';
import { errorMessage } from '../../core/http/problem-details.interceptor';

/**
 * "See matching funds": asks the Api to create (or return) the recommendation of one assessment. The button stays
 * focusable while sending (`aria-disabled`), described by the status text.
 */
@Component({
  selector: 'app-see-matching-funds',
  imports: [MatButton],
  template: `
    <button
      matButton="filled"
      type="button"
      [disabled]="sending()"
      disabledInteractive
      [attr.aria-describedby]="sending() ? 'matching-status' : null"
      (click)="request()"
    >
      See matching funds
    </button>
    @if (sending()) {
      <span id="matching-status" class="status" role="status">Matching funds to your profile…</span>
    }
    @if (error(); as message) {
      <p role="alert">{{ message }}</p>
    }
  `,
  styles: `
    .status {
      margin-inline-start: 0.75rem;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SeeMatchingFunds {
  readonly assessmentId = input.required<string>();
  readonly created = output<Recommendation>();

  private readonly api = inject(RecommendationsApi);
  protected readonly sending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async request(): Promise<void> {
    if (this.sending()) {
      return;
    }
    this.sending.set(true);
    this.error.set(null);
    try {
      this.created.emit(await this.api.create(this.assessmentId()));
    } catch (error: unknown) {
      this.error.set(errorMessage(error));
    } finally {
      this.sending.set(false);
    }
  }
}

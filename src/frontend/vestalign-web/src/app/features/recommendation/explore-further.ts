import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { ExplorationApi, RiskTopicMatches } from '../../core/api/exploration-api';
import { riskTopicLabel } from '../../core/exploration/exploration-text';
import { errorMessage } from '../../core/http/problem-details.interceptor';
import { ExplorationResults } from './exploration-results';

/** "Explore further" below a recommendation: the exploration note and the risk topic chips (Brief #18). */
@Component({
  selector: 'app-explore-further',
  imports: [MatButton, ExplorationResults],
  template: `
    <section class="explore" aria-labelledby="explore-title">
      <h2 id="explore-title">Explore further</h2>
      <p role="note" class="note">
        Exploration only. These results compare the wording of summary prospectuses using
        precomputed language embeddings. They are not recommendations and do not change your
        profile, eligibility or ranking.
      </p>

      <h3 id="topics-title">Explore by risk topic</h3>
      @if (topics.hasValue()) {
        <ul class="chips" aria-labelledby="topics-title">
          @for (code of topics.value().codes; track code) {
            <li>
              <button
                [matButton]="selected() === code ? 'filled' : 'outlined'"
                type="button"
                [attr.aria-pressed]="selected() === code"
                aria-controls="topic-panel"
                (click)="choose(code)"
              >
                {{ label(code) }}
              </button>
            </li>
          }
        </ul>
      } @else if (topics.error()) {
        <p role="alert">{{ errorMessage(topics.error()) }}</p>
      } @else {
        <p role="status">Loading risk topics…</p>
      }

      <section id="topic-panel" [hidden]="!selected()" aria-labelledby="topic-panel-title">
        @if (selected(); as code) {
          <h4 id="topic-panel-title">
            Eligible funds whose prospectus discusses {{ label(code) }} most closely
          </h4>
          @if (result(); as r) {
            <app-exploration-results
              [items]="r.items"
              [excluded]="r.excludedWithoutCurrentEmbeddings"
              [attribution]="r.attribution"
            />
          } @else if (error(); as message) {
            <p role="alert">{{ message }}</p>
          } @else {
            <p role="status">Loading funds for this topic…</p>
          }
        }
      </section>
    </section>
  `,
  styles: `
    .explore {
      margin: 1.5rem 0;
    }

    h2 {
      margin: 1.5rem 0 0.75rem;
      font: var(--mat-sys-title-large);
    }

    h3 {
      margin: 1rem 0 0.5rem;
      font: var(--mat-sys-title-medium);
    }

    h4 {
      margin: 1rem 0 0.5rem;
      font: var(--mat-sys-title-small);
    }

    .note {
      margin: 0;
      padding: 0.75rem 1rem;
      border-radius: 0.5rem;
      background: var(--va-note-bg);
      color: var(--va-note-fg);
    }

    .chips {
      display: flex;
      flex-wrap: wrap;
      gap: 0.5rem;
      margin: 0;
      padding: 0;
      list-style: none;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ExploreFurther {
  readonly assessmentId = input.required<string>();

  private readonly api = inject(ExplorationApi);
  protected readonly topics = this.api.riskTopics();
  protected readonly selected = signal<string | null>(null);
  protected readonly result = signal<RiskTopicMatches | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly label = riskTopicLabel;
  protected readonly errorMessage = errorMessage;

  protected async choose(code: string): Promise<void> {
    if (this.selected() === code) {
      return;
    }
    this.selected.set(code);
    this.result.set(null);
    this.error.set(null);
    try {
      const result = await this.api.topic(this.assessmentId(), code);
      // A later click wins: drop an answer for a topic that is no longer selected.
      if (this.selected() === code) {
        this.result.set(result);
      }
    } catch (error: unknown) {
      if (this.selected() === code) {
        this.error.set(errorMessage(error));
      }
    }
  }
}

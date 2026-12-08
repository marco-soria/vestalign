import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { ExplorationItem } from '../../core/api/exploration-api';
import { sectionLabel } from '../../core/catalog/labels';
import { EMPTY_TEXT, excludedText, roleBadge } from '../../core/exploration/exploration-text';

/** Ranked exploration results as the Api sent them (never re-sorted), each with its excerpt and section. */
@Component({
  selector: 'app-exploration-results',
  template: `
    @if (items().length > 0) {
      <ol class="results">
        @for (item of items(); track item.ticker) {
          <li>
            <p class="fund">
              <strong>{{ item.ticker }} · {{ item.name }}</strong>
              @if (badge(item.role); as text) {
                {{ ' ' }}<span class="badge">{{ text }}</span>
              }
            </p>
            <p class="section">{{ sectionLabel(item.match.section) }}</p>
            <!-- Interpolation only: an excerpt is plain text, never HTML. -->
            <blockquote>
              <p>{{ item.match.excerpt }}</p>
            </blockquote>
          </li>
        }
      </ol>
      <p class="attribution">{{ attribution() }}</p>
    } @else {
      <p>{{ emptyText() ?? empty }}</p>
    }
    @if (excluded() > 0) {
      <p role="note" class="excluded">{{ excludedText(excluded()) }}</p>
    }
  `,
  styles: `
    .results {
      margin: 0;
      padding-inline-start: 1.5rem;
    }

    .fund {
      margin: 0.75rem 0 0;
      overflow-wrap: anywhere;
    }

    .badge {
      display: inline-block;
      margin-inline-start: 0.5rem;
      padding: 0 0.5rem;
      border-radius: 0.75rem;
      background: var(--va-note-bg);
      color: var(--va-note-fg);
      font: var(--mat-sys-label-medium);
    }

    .section,
    .attribution {
      margin: 0.25rem 0 0;
      color: var(--mat-sys-on-surface-variant);
      font: var(--mat-sys-body-small);
    }

    blockquote {
      margin: 0.25rem 0;
      padding: 0.25rem 0 0.25rem 0.75rem;
      border-inline-start: 0.25rem solid var(--mat-sys-outline-variant);
    }

    blockquote p {
      margin: 0;
    }

    .excluded {
      font: var(--mat-sys-body-small);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ExplorationResults {
  readonly items = input.required<readonly ExplorationItem[]>();
  readonly excluded = input.required<number>();
  readonly attribution = input.required<string>();
  /** Replaces the empty text (e.g. when the source fund itself is not current). */
  readonly emptyText = input<string | null>(null);

  protected readonly empty = EMPTY_TEXT;
  protected readonly badge = roleBadge;
  protected readonly excludedText = excludedText;
  protected readonly sectionLabel = sectionLabel;
}

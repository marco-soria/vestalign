import { ChangeDetectionStrategy, Component } from '@angular/core';

/**
 * The "VA" monogram: the right stroke of the V and the left stroke of the A rise in parallel (the alignment motif).
 * Decorative: always shown beside the visible name "VestAlign". public/favicon.svg is the same drawing.
 */
@Component({
  selector: 'app-brand-mark',
  template: `
    <svg viewBox="0 0 32 32" aria-hidden="true" focusable="false">
      <rect class="tile" width="32" height="32" rx="6" />
      <path class="letters" d="M5 9L10 23L15 9M17 23L22 9L27 23M19.2 17.5H24.8" />
    </svg>
  `,
  styles: `
    :host {
      display: inline-flex;
      inline-size: 2rem;
      block-size: 2rem;
    }
    svg {
      inline-size: 100%;
      block-size: 100%;
    }
    .tile {
      fill: var(--va-brand);
    }
    .letters {
      fill: none;
      stroke: var(--va-on-brand);
      stroke-width: 3;
      stroke-linecap: round;
      stroke-linejoin: round;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BrandMark {}

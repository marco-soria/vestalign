import { ChangeDetectionStrategy, Component } from '@angular/core';

/** The educational disclaimer, verbatim from docs/planning-baseline.md section 1. */
export const DISCLAIMER_TEXT =
  'VestAlign is an educational demonstration. It does not provide investment, legal or tax advice and is not ' +
  'affiliated with or endorsed by The Vanguard Group. Fund data is a snapshot of public information and may be out ' +
  'of date.';

/** Shown on every view by the app shell; mandatory and not dismissible. */
@Component({
  selector: 'app-disclaimer-banner',
  template: `<p class="disclaimer" role="note">{{ text }}</p>`,
  styleUrl: './disclaimer-banner.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DisclaimerBanner {
  protected readonly text = DISCLAIMER_TEXT;
}

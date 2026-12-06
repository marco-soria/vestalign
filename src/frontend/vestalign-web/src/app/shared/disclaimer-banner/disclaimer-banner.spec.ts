import { TestBed } from '@angular/core/testing';
import { DisclaimerBanner } from './disclaimer-banner';

// Copied from docs/planning-baseline.md section 1 on purpose: a change there must break this test.
const BASELINE_TEXT =
  'VestAlign is an educational demonstration. It does not provide investment, legal or tax advice and is not affiliated with or endorsed by The Vanguard Group. Fund data is a snapshot of public information and may be out of date.';

describe('DisclaimerBanner', () => {
  it('renders the exact baseline text as a note with no dismiss control', () => {
    const fixture = TestBed.createComponent(DisclaimerBanner);
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;

    const note = element.querySelector('[role="note"]');
    expect(note?.textContent?.trim()).toBe(BASELINE_TEXT);
    expect(element.querySelector('button')).toBeNull();
  });
});

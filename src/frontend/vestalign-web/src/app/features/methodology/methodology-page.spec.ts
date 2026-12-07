import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { RUNTIME_CONFIG } from '../../core/config/runtime-config';
import { UNKNOWN_REASON_TEXT } from '../../core/suitability/reason-text';
import { METHODOLOGY_V1 } from '../../../testing/suitability-fixtures';
import MethodologyPage from './methodology-page';

describe('MethodologyPage', () => {
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: RUNTIME_CONFIG, useValue: { apiBaseUrl: '' } },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  async function render(methodology = METHODOLOGY_V1) {
    const fixture = TestBed.createComponent(MethodologyPage);
    fixture.detectChanges();
    TestBed.tick();
    backend.expectOne('/api/v1/methodology').flush(methodology);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  const text = (element: Element | null) => element?.textContent?.replace(/\s+/g, ' ').trim();
  const table = (element: HTMLElement, caption: string) =>
    Array.from(element.querySelectorAll('table')).find(
      (t) => text(t.querySelector('caption')) === caption,
    )!;
  const rows = (t: HTMLTableElement) =>
    Array.from(t.querySelectorAll('tbody tr')).map((r) =>
      Array.from(r.querySelectorAll('td')).map(text),
    );

  it('explains the scoring with the numbers from the Api', async () => {
    const element = await render();

    const scores = text(element.querySelector('section[aria-labelledby="scores-title"]'));
    expect(scores).toContain('at most 20; multiplied by 5, they give a score from 0 to 100');
    expect(scores).toContain('When your tolerance is 2 or more levels above your limited capacity');
  });

  it('lists the points of every answer with its wording', async () => {
    const element = await render();

    expect(rows(table(element, 'When do you expect to withdraw most of this money?'))).toEqual([
      ['In less than 1 year', '0'],
      ['In 1 to 2 years', '1'],
      ['In 3 to 5 years', '2'],
      ['In 6 to 10 years', '3'],
      ['In 11 to 20 years', '4'],
      ['In more than 20 years', '4'],
    ]);
    expect(element.querySelectorAll('section[aria-labelledby="points-title"] table').length).toBe(
      10,
    );
  });

  it('shows the level bands, the caps and the parameters', async () => {
    const element = await render();

    expect(rows(table(element, 'Score ranges, both ends included'))[3]).toEqual([
      '75–100',
      'Aggressive growth',
      'Aggressive growth: long-term growth, accepting large ups and downs.',
    ]);
    const caps = rows(table(element, 'Answers that limit the capacity level'));
    expect(caps.length).toBe(5);
    expect(caps[1]).toEqual([
      'When do you expect to withdraw most of this money?',
      'In 1 to 2 years',
      'Moderate',
      'You need this money within 3 years, so your capacity is limited to Moderate.',
    ]);
    expect(
      rows(table(element, 'Fund risk on the 1 to 5 scale and target share in stocks'))[1],
    ).toEqual(['Moderate', '3 of 5', '40%']);
    expect(text(element.querySelector('[role="note"]'))).toBe(METHODOLOGY_V1.disclaimer);
  });

  it('explains how funds are matched from the matching rules of the Api', async () => {
    const element = await render();

    const matching = element.querySelector('section[aria-labelledby="matching-title"]')!;
    expect(text(matching.querySelector('h2'))).toBe('How funds are matched');
    expect(rows(table(element, 'Minimum horizon per horizon class'))).toContainEqual([
      'Concentrated equity',
      '7 years',
    ]);
    expect(rows(table(element, 'Minimum horizon per horizon class'))).toContainEqual([
      'Short-term bond',
      '1 year',
    ]);
    expect(rows(table(element, 'Minimum horizon per horizon class'))).toContainEqual([
      'Target date',
      'Set by the target year',
    ]);
    expect(text(matching)).toContain('fall inside the horizon you answered');
    const [primary, shortlist] = Array.from(matching.querySelectorAll('ol')).map((ol) =>
      Array.from(ol.querySelectorAll('li')).map(text),
    );
    expect(primary).toEqual([
      'Share in stocks closest to your target share',
      'Lower expense ratio',
      'Ticker, alphabetically',
    ]);
    expect(shortlist[0]).toBe('Diversified funds before funds concentrated in one area');
    expect(text(matching)).toContain('The shortlist holds up to 5 more eligible funds');
    expect(text(matching)).toContain('One fund per category');
    expect(text(matching)).toContain('in this order: Investment objective, Principal risks.');
    expect(text(matching)).toContain('An excerpt is at most 500 characters');
  });

  it('renders an unknown cap code with the neutral fallback', async () => {
    const element = await render({
      ...METHODOLOGY_V1,
      caps: [{ ...METHODOLOGY_V1.caps[0], reasonCode: 'Cap.SomethingNew' }],
    });

    expect(rows(table(element, 'Answers that limit the capacity level'))[0][3]).toBe(
      UNKNOWN_REASON_TEXT,
    );
  });
});

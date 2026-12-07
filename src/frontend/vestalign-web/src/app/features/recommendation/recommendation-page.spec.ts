import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Recommendation } from '../../core/api/recommendations-api';
import { RUNTIME_CONFIG } from '../../core/config/runtime-config';
import { problemDetailsInterceptor } from '../../core/http/problem-details.interceptor';
import {
  BALANCED,
  included,
  NO_PRIMARY,
  notIngested,
  sectionMissing,
} from '../../../testing/recommendation-fixtures';
import RecommendationPage from './recommendation-page';

describe('RecommendationPage', () => {
  let backend: HttpTestingController;
  const url = `/api/v1/assessments/${BALANCED.assessmentId}/recommendation`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'assessments/:id/recommendation', component: RecommendationPage }]),
        provideHttpClient(withInterceptors([problemDetailsInterceptor])),
        provideHttpClientTesting(),
        { provide: RUNTIME_CONFIG, useValue: { apiBaseUrl: '' } },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  const settle = async (harness: RouterTestingHarness) => {
    await new Promise((resolve) => setTimeout(resolve));
    await harness.fixture.whenStable();
  };

  async function open(answer?: (request: ReturnType<HttpTestingController['expectOne']>) => void) {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(`/assessments/${BALANCED.assessmentId}/recommendation`);
    TestBed.tick();
    if (answer) {
      answer(backend.expectOne({ method: 'GET', url }));
      await settle(harness);
    }
    return { harness, element: harness.routeNativeElement! };
  }

  const ok =
    (recommendation: Recommendation) => (request: ReturnType<HttpTestingController['expectOne']>) =>
      request.flush(recommendation);

  const notFound = (request: ReturnType<HttpTestingController['expectOne']>) =>
    request.flush(
      { title: 'Not found', status: 404, code: 'Recommendation.NotFound' },
      { status: 404, statusText: 'Not Found' },
    );

  const text = (element: Element | null) => element?.textContent?.replace(/\s+/g, ' ').trim();

  it('shows a loading status until the recommendation arrives', async () => {
    const { element } = await open();

    expect(text(element.querySelector('[role="status"]'))).toBe('Loading the matching funds…');
    backend.expectOne(url).flush(BALANCED);
  });

  it('shows the profile header, versions and the snapshot date', async () => {
    const { element } = await open(ok(BALANCED));

    const header = text(element);
    expect(header).toContain('Profile: Balanced');
    expect(header).toContain('Horizon: 6 to 10 years');
    expect(header).toContain('Highest fund risk level: 4 of 5');
    expect(header).toContain('Target share in stocks: 60%');
    expect(header).toContain('Evaluated in 2026 · catalog snapshot of 5 Dec 2026');
    expect(header).toContain('policies: suitability 1, catalog 1, citations 1');
  });

  it('shows the primary pick with its attributes and reasons, then the numbered shortlist in Api order', async () => {
    const { element } = await open(ok(BALANCED));

    const primary = element.querySelector('section[aria-labelledby="primary-title"]')!;
    expect(text(primary.querySelector('h3'))).toBe('TSTP · Sample Fund TSTP');
    const attributes = [...primary.querySelectorAll('dl div')].map(
      (d) => `${text(d.querySelector('dt'))}: ${text(d.querySelector('dd'))}`,
    );
    expect(attributes).toEqual([
      'Vehicle: Mutual fund',
      'Asset class: Multi-asset',
      'Category: Category TSTP',
      'Risk: 3 of 5',
      'Expense ratio: 0.07%',
      'Share in stocks: 60%',
    ]);
    expect([...primary.querySelectorAll('.reasons li')].map(text)).toEqual([
      'About 60.00% in stocks, closest to your target of 60.00%.',
      'Expense ratio 0.07%.',
    ]);
    expect(primary.querySelector('a[href="/catalog/TSTP"]')).not.toBeNull();

    const shortlist = [...element.querySelectorAll('ol.shortlist > li h3')].map(text);
    expect(shortlist).toEqual(
      ['TSA1', 'TSA2', 'TSA3', 'TSA4', 'TSA5'].map((t) => `${t} · Sample Fund ${t}`),
    );
  });

  it('renders an excerpt as plain text in a blockquote, with the shortened marker and the source line', async () => {
    const { element } = await open(ok(BALANCED));

    const citations = element.querySelectorAll(
      'section[aria-labelledby="primary-title"] .citation',
    );
    expect([...citations].map((c) => text(c.querySelector('h4')))).toEqual([
      'Investment objective',
      'Principal risks',
    ]);
    const objective = citations[0].querySelector('blockquote')!;
    expect(objective.textContent?.trim()).toBe('The fund seeks <b>growth</b> and income.');
    expect(objective.querySelector('b')).toBeNull();
    expect(text(citations[0])).not.toContain('(shortened)');
    expect(text(citations[1])).toContain('(shortened)');
    expect(text(citations[0])).toContain('Summary prospectus, loaded 6 Dec 2026');
    const link = citations[0].querySelector<HTMLAnchorElement>('a[target="_blank"]')!;
    expect(link.getAttribute('href')).toBe('https://example.test/sample.pdf');
    expect(link.rel).toBe('noopener noreferrer');
  });

  it('shows the not-ingested and section-missing statuses with the source link', async () => {
    const recommendation: Recommendation = {
      ...BALANCED,
      primary: {
        ...BALANCED.primary!,
        citations: [
          sectionMissing('InvestmentObjective'),
          included('PrincipalRisks', 'Risk text.'),
        ],
      },
    };
    const { element } = await open(ok(recommendation));

    const primary = element.querySelectorAll('section[aria-labelledby="primary-title"] .citation');
    expect(text(primary[0])).toContain('This section was not found in the prospectus.');
    expect(text(primary[0])).toContain('Summary prospectus, loaded');
    const shortlisted = element.querySelector('ol.shortlist .citation')!;
    expect(text(shortlisted)).toContain(
      'The prospectus has not been loaded yet. Read it at the source.',
    );
    expect(text(shortlisted)).not.toContain('loaded 6');
    expect(
      shortlisted.querySelector('a[href="https://example.test/not-ingested.pdf"]'),
    ).not.toBeNull();
    expect(notIngested('PrincipalRisks').status).toBe('Citation.ProspectusNotIngested');
  });

  it('shows notices first and no primary pick section when there is none', async () => {
    const { element } = await open(ok(NO_PRIMARY));

    const notice = element.querySelector('[role="note"]')!;
    expect(text(notice)).toBe(
      'No single all-in-one fund fits your horizon and risk level. The shortlist shows the funds that do.',
    );
    expect(element.querySelector('#primary-title')).toBeNull();
    expect(element.querySelectorAll('ol.shortlist > li')).toHaveLength(3);
  });

  it('shows the citations notice and no citation blocks for an older recommendation', async () => {
    const older: Recommendation = {
      ...BALANCED,
      citationPolicyVersion: null,
      notices: ['Notice.CitationsUnavailable'],
      primary: { ...BALANCED.primary!, citations: null },
    };
    const { element } = await open(ok(older));

    expect(text(element)).toContain(
      'Prospectus excerpts are not available for this older recommendation.',
    );
    expect(element.querySelector('section[aria-labelledby="primary-title"] .citation')).toBeNull();
    expect(text(element)).toContain('policies: suitability 1, catalog 1 ');
  });

  it('lists every other evaluated fund with its result and reasons, the counts, sortable by ticker', async () => {
    const { harness, element } = await open(ok(BALANCED));

    expect(text(element.querySelector('mat-panel-title'))).toBe('Why not other funds?');
    expect(text(element.querySelector('.counts'))).toBe(
      '8 evaluated, 7 eligible, 1 inactive not evaluated',
    );
    const rows = () =>
      [...element.querySelectorAll('table.others tbody tr')].map((row) =>
        text(row.querySelector('th')),
      );
    expect(rows()).toEqual(['TSXA', 'TSZB']);
    const [notEligible, notListed] = element.querySelectorAll('table.others tbody tr');
    expect(text(notEligible)).toContain('Not eligible');
    expect(text(notEligible)).toContain('Risk level 5 of 5 is above your maximum of 4.');
    expect(text(notListed)).toContain('Eligible, not listed');
    expect(text(notListed)).toContain('Eligible, but the shortlist already has five funds.');

    const sortButton = element.querySelector<HTMLElement>(
      'th[mat-sort-header] .mat-sort-header-container',
    )!;
    sortButton.click();
    await settle(harness);
    expect(rows()).toEqual(['TSXA', 'TSZB']);
    sortButton.click();
    await settle(harness);
    expect(rows()).toEqual(['TSZB', 'TSXA']);
  });

  it('shows the attribution and the disclaimer at the bottom', async () => {
    const { element } = await open(ok(BALANCED));

    expect(text(element.querySelector('.attribution'))).toBe('Sample attribution line.');
    expect(text(element.querySelector('.disclaimer[role="note"]'))).toBe('Sample disclaimer.');
  });

  it('offers "See matching funds" on 404, posts and shows the created recommendation', async () => {
    const { harness, element } = await open(notFound);

    expect(text(element.querySelector('h1'))).toBe('No recommendation found');
    const button = [...element.querySelectorAll('button')].find(
      (b) => text(b) === 'See matching funds',
    )!;
    button.click();
    await settle(harness);
    expect(button.getAttribute('aria-disabled')).toBe('true');
    expect(text(element.querySelector('#matching-status'))).toBe('Matching funds to your profile…');

    backend
      .expectOne({ method: 'POST', url })
      .flush(BALANCED, { status: 201, statusText: 'Created' });
    await settle(harness);
    expect(text(element.querySelector('h1'))).toBe('Funds that match your profile');
  });

  it('shows the error when the request fails', async () => {
    const { harness, element } = await open(notFound);

    [...element.querySelectorAll('button')].find((b) => text(b) === 'See matching funds')!.click();
    await settle(harness);
    backend
      .expectOne({ method: 'POST', url })
      .flush(
        {
          title: 'The catalog has not been imported yet.',
          status: 409,
          code: 'Catalog.NotImported',
        },
        { status: 409, statusText: 'Conflict' },
      );
    await settle(harness);

    expect(text(element.querySelector('[role="alert"]'))).toContain(
      'The catalog has not been imported yet.',
    );
  });
});

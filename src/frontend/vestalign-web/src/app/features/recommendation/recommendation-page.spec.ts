import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { ExplorationItem, RiskTopicMatches, SimilarFunds } from '../../core/api/exploration-api';
import { Recommendation } from '../../core/api/recommendations-api';
import { RISK_TOPIC_LABEL } from '../../core/exploration/exploration-text';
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

  const TOPICS = {
    version: 1,
    codes: [
      'InterestRate',
      'Credit',
      'Inflation',
      'Currency',
      'EmergingMarkets',
      'Concentration',
      'StockMarketDeclines',
      'Liquidity',
    ],
  };
  const topicsUrl = '/api/v1/risk-topics';

  afterEach(() => backend.verify());

  // The pending topic list keeps the app unstable: answer it as soon as the explore section asks.
  const settle = async (harness: RouterTestingHarness) => {
    for (let round = 0; round < 2; round++) {
      await new Promise((resolve) => setTimeout(resolve));
      backend.match(topicsUrl).forEach((request) => request.flush(TOPICS));
    }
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

  it('shows the summary paragraphs above the primary pick, with no context paragraph when it is null', async () => {
    const { element } = await open(ok(BALANCED));

    const summary = element.querySelector('section[aria-labelledby="summary-title"]')!;
    expect(text(summary.querySelector('h2'))).toBe('Summary');
    expect([...summary.querySelectorAll('p')].map(text)).toEqual(BALANCED.narrative.paragraphs);
    expect(summary.querySelector('.context')).toBeNull();
    const primary = element.querySelector('section[aria-labelledby="primary-title"]')!;
    expect(
      summary.compareDocumentPosition(primary) & Node.DOCUMENT_POSITION_FOLLOWING,
    ).toBeTruthy();
  });

  it('shows the context paragraph under the summary with its exact label', async () => {
    const withContext: Recommendation = {
      ...BALANCED,
      narrative: {
        ...BALANCED.narrative,
        context: {
          text: 'A fixed context paragraph.',
          model: 'test-model:1b',
          catalogVersion: 2,
          reviewedOn: '2026-12-08',
        },
      },
    };
    const { element } = await open(ok(withContext));

    const summary = element.querySelector('section[aria-labelledby="summary-title"]')!;
    const paragraphs = [...summary.querySelectorAll('p')].map(text);
    expect(paragraphs).toEqual([
      ...BALANCED.narrative.paragraphs,
      'A fixed context paragraph.',
      'Context written offline by an AI model (test-model:1b) and reviewed, and where needed edited, by the author. It contains no figures, fund names or advice; everything above comes from fixed rules.',
    ]);
  });

  it('renders the context paragraph as text, never as markup', async () => {
    const injected: Recommendation = {
      ...BALANCED,
      narrative: {
        ...BALANCED.narrative,
        context: {
          text: 'A <b>bold</b> context.',
          model: '<i>m</i>',
          catalogVersion: 2,
          reviewedOn: '2026-12-08',
        },
      },
    };
    const { element } = await open(ok(injected));

    const summary = element.querySelector('section[aria-labelledby="summary-title"]')!;
    expect(summary.querySelector('b, i')).toBeNull();
    expect(text(summary.querySelector('.context'))).toBe('A <b>bold</b> context.');
    expect(text(summary.querySelector('.context-label'))).toContain('(<i>m</i>)');
  });

  it('renders summary text as text, never as markup', async () => {
    const injected: Recommendation = {
      ...BALANCED,
      narrative: { ...BALANCED.narrative, paragraphs: ['A <b>bold</b> claim.'] },
    };
    const { element } = await open(ok(injected));

    const summary = element.querySelector('section[aria-labelledby="summary-title"]')!;
    expect(summary.querySelector('b')).toBeNull();
    expect(text(summary.querySelector('p'))).toBe('A <b>bold</b> claim.');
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
    backend.expectOne({ method: 'POST', url }).flush(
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

  describe('Explore further', () => {
    const item = (
      ticker: string,
      rank: number,
      role: ExplorationItem['role'],
    ): ExplorationItem => ({
      ticker,
      name: `${ticker} Example Fund`,
      rank,
      role,
      match: { section: 'PrincipalRisks', excerpt: `<i>Risk</i> excerpt of ${ticker}.` },
    });
    const meta = {
      model: 'nomic-embed-text:v1.5',
      chunkingPolicyVersion: 1,
      riskTopicsVersion: 1,
      attribution: 'Excerpts from Vanguard summary prospectuses.',
      disclaimer: 'Educational only.',
    };
    const similar = (overrides: Partial<SimilarFunds> = {}): SimilarFunds => ({
      source: { ticker: 'TSTP', name: 'TSTP Example Fund', role: 'Primary' },
      sourceHasCurrentEmbeddings: true,
      items: [item('TSA2', 1, 'Shortlist'), item('TSXA', 2, 'None')],
      excludedWithoutCurrentEmbeddings: 0,
      ...meta,
      ...overrides,
    });
    const topic = (overrides: Partial<RiskTopicMatches> = {}): RiskTopicMatches => ({
      topic: 'Currency',
      items: [item('TSTP', 1, 'Primary'), item('TSA1', 2, 'Shortlist'), item('TSXA', 3, 'None')],
      excludedWithoutCurrentEmbeddings: 2,
      ...meta,
      ...overrides,
    });
    const similarUrl = `${url}/similar/TSTP`;

    const openWithTopics = () => open(ok(BALANCED));

    const buttons = (element: HTMLElement, name: string) =>
      [...element.querySelectorAll('button')].filter((b) => text(b) === name);

    const panelOf = (element: HTMLElement, control: Element) =>
      element.querySelector(`#${control.getAttribute('aria-controls')}`) as HTMLElement;

    it('shows the heading, the exploration note and one chip per topic code with its label', async () => {
      const { element } = await openWithTopics();

      const section = element.querySelector('section[aria-labelledby="explore-title"]')!;
      expect(text(section.querySelector('h2'))).toBe('Explore further');
      expect(text(section.querySelector('[role="note"]'))).toBe(
        'Exploration only. These results compare the wording of summary prospectuses using precomputed language embeddings. They are not recommendations and do not change your profile, eligibility or ranking.',
      );
      expect(text(section.querySelector('h3'))).toBe('Explore by risk topic');
      expect([...section.querySelectorAll('.chips button')].map((b) => text(b))).toEqual([
        'Interest rate risk',
        'Credit risk',
        'Inflation risk',
        'Currency risk',
        'Emerging markets risk',
        'Concentration risk',
        'Stock market risk',
        'Liquidity risk',
      ]);
    });

    it('has a label for every code of /risk-topics', () => {
      for (const code of TOPICS.codes) {
        expect(RISK_TOPIC_LABEL[code], code).toBeTruthy();
      }
    });

    it('shows a topic result in Api order with badges, plain-text excerpts, sections and the excluded note', async () => {
      const { harness, element } = await openWithTopics();
      const chip = buttons(element, 'Currency risk')[0];

      chip.click();
      await settle(harness);
      backend.expectOne({ method: 'GET', url: `${url}/topics/Currency` }).flush(topic());
      await settle(harness);

      expect(chip.getAttribute('aria-pressed')).toBe('true');
      const panel = panelOf(element, chip);
      expect(text(panel.querySelector('h4'))).toBe(
        'Eligible funds whose prospectus discusses Currency risk most closely',
      );
      const rows = [...panel.querySelectorAll('li')];
      expect(rows.map((r) => text(r.querySelector('.fund')))).toEqual([
        'TSTP · TSTP Example Fund Your primary pick',
        'TSA1 · TSA1 Example Fund In your shortlist',
        'TSXA · TSXA Example Fund',
      ]);
      expect(text(rows[0].querySelector('.section'))).toBe('Principal risks');
      expect(rows[0].querySelector('blockquote i')).toBeNull();
      expect(text(rows[0].querySelector('blockquote'))).toBe('<i>Risk</i> excerpt of TSTP.');
      expect(text(panel.querySelector('.attribution'))).toBe(meta.attribution);
      expect(text(panel.querySelector('[role="note"]'))).toBe(
        '2 eligible fund(s) were left out because their prospectus analysis is not current.',
      );
      expect(panel.textContent).not.toMatch(/distance|score|%/i);
    });

    it('shows the empty text and no excluded note when nothing matches', async () => {
      const { harness, element } = await openWithTopics();
      const chip = buttons(element, 'Credit risk')[0];

      chip.click();
      await settle(harness);
      backend
        .expectOne(`${url}/topics/Credit`)
        .flush(topic({ topic: 'Credit', items: [], excludedWithoutCurrentEmbeddings: 0 }));
      await settle(harness);

      const panel = panelOf(element, chip);
      expect(text(panel)).toContain('No other eligible fund has a current prospectus analysis.');
      expect(panel.querySelector('[role="note"]')).toBeNull();
    });

    it('shows the error of a failed topic request', async () => {
      const { harness, element } = await openWithTopics();
      const chip = buttons(element, 'Liquidity risk')[0];

      chip.click();
      await settle(harness);
      backend
        .expectOne(`${url}/topics/Liquidity`)
        .flush(
          { title: 'Too many requests.', status: 429, code: 'RateLimit.Exceeded' },
          { status: 429, statusText: 'Too Many Requests' },
        );
      await settle(harness);

      expect(panelOf(element, chip).querySelector('[role="alert"]')).not.toBeNull();
    });

    it('offers "Similar funds" on the primary and every shortlist card, as a keyboard disclosure', async () => {
      const { harness, element } = await openWithTopics();
      const all = buttons(element, 'Similar funds');
      const primary = all[0];
      const panel = panelOf(element, primary);

      expect(all).toHaveLength(6);
      expect(primary.getAttribute('type')).toBe('button');
      expect(primary.getAttribute('aria-expanded')).toBe('false');
      expect(panel.hidden).toBe(true);

      primary.focus();
      primary.click();
      await settle(harness);
      expect(text(panel.querySelector('[role="status"]'))).toBe('Loading similar funds…');
      backend.expectOne({ method: 'GET', url: similarUrl }).flush(similar());
      await settle(harness);

      expect(document.activeElement).toBe(primary);
      expect(primary.getAttribute('aria-expanded')).toBe('true');
      expect(panel.hidden).toBe(false);
      expect(text(panel.querySelector('h4'))).toBe(
        'Eligible funds whose prospectus reads most like TSTP',
      );
      expect([...panel.querySelectorAll('li')].map((r) => text(r.querySelector('.fund')))).toEqual([
        'TSA2 · TSA2 Example Fund In your shortlist',
        'TSXA · TSXA Example Fund',
      ]);

      // Closing and opening again keeps the loaded result.
      primary.click();
      await settle(harness);
      expect(primary.getAttribute('aria-expanded')).toBe('false');
      primary.click();
      await settle(harness);
      expect(primary.getAttribute('aria-expanded')).toBe('true');
      backend.expectNone(similarUrl);
    });

    it('says when the source fund itself is not current instead of the empty text', async () => {
      const { harness, element } = await openWithTopics();
      const primary = buttons(element, 'Similar funds')[0];

      primary.click();
      await settle(harness);
      backend.expectOne(similarUrl).flush(
        similar({
          sourceHasCurrentEmbeddings: false,
          items: [],
          excludedWithoutCurrentEmbeddings: 0,
        }),
      );
      await settle(harness);

      const panel = panelOf(element, primary);
      expect(text(panel)).toContain(
        "The prospectus analysis for TSTP is not current, so similar funds can't be shown.",
      );
      expect(text(panel)).not.toContain('No other eligible fund');
    });

    it('shows the error of a failed similar request', async () => {
      const { harness, element } = await openWithTopics();
      const primary = buttons(element, 'Similar funds')[0];

      primary.click();
      await settle(harness);
      backend
        .expectOne(similarUrl)
        .flush(
          { title: 'Not found', status: 404, code: 'Exploration.InstrumentNotRecommended' },
          { status: 404, statusText: 'Not Found' },
        );
      await settle(harness);

      expect(panelOf(element, primary).querySelector('[role="alert"]')).not.toBeNull();
    });
  });
});

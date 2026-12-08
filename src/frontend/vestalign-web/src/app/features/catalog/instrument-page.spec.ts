import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { InstrumentDetail } from '../../core/api/catalog-api';
import { Prospectus } from '../../core/api/prospectus-api';
import { RUNTIME_CONFIG } from '../../core/config/runtime-config';
import { problemDetailsInterceptor } from '../../core/http/problem-details.interceptor';
import { DETAIL, meProvider, PROSPECTUS } from '../../../testing/catalog-fixtures';
import { MatDialog } from '@angular/material/dialog';
import { of } from 'rxjs';
import { MeApi } from '../../core/api/me-api';
import InstrumentPage from './instrument-page';

describe('InstrumentPage', () => {
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'catalog/:ticker', component: InstrumentPage }]),
        provideHttpClient(withInterceptors([problemDetailsInterceptor])),
        provideHttpClientTesting(),
        { provide: RUNTIME_CONFIG, useValue: { apiBaseUrl: '' } },
        meProvider(false),
      ],
    });
  });

  afterEach(() => backend.verify());

  const notIngested = {
    status: 404,
    statusText: 'Not Found',
  };

  async function render(
    detail: InstrumentDetail | 'missing' = DETAIL,
    prospectus: Prospectus | 'none' = 'none',
    state?: Record<string, unknown>,
  ) {
    // Injected here, not in beforeEach, so a test can still override providers first.
    backend = TestBed.inject(HttpTestingController);
    const harness = await RouterTestingHarness.create();
    await TestBed.inject(Router).navigateByUrl('/catalog/TSTB', { state });
    harness.detectChanges();
    TestBed.tick();
    const detailRequest = backend.expectOne('/api/v1/instruments/TSTB');
    if (detail === 'missing') {
      detailRequest.flush(
        { title: 'Resource not found', code: 'Instrument.NotFound', status: 404 },
        notIngested,
      );
    } else {
      detailRequest.flush(detail, { headers: { ETag: '"41"' } });
    }
    const prospectusRequest = backend.expectOne('/api/v1/instruments/TSTB/prospectus');
    if (prospectus === 'none') {
      prospectusRequest.flush(
        { title: 'Resource not found', code: 'Prospectus.NotIngested', status: 404 },
        notIngested,
      );
    } else {
      prospectusRequest.flush(prospectus);
    }
    await new Promise((resolve) => setTimeout(resolve));
    await harness.fixture.whenStable();
    return harness.routeNativeElement!;
  }

  const text = (element: Element) => element.textContent?.replace(/\s+/g, ' ').trim();

  const attributes = (element: Element) =>
    Object.fromEntries(
      Array.from(element.querySelectorAll('.attributes > div')).map((row) => [
        text(row.querySelector('dt')!),
        text(row.querySelector('dd')!),
      ]),
    );

  it('shows every attribute with labels', async () => {
    const element = await render();

    expect(text(element.querySelector('h1')!)).toBe('TSTB · Sample Balanced Fund');
    expect(text(element)).toContain('Status: Active');
    expect(attributes(element)).toEqual({
      Vehicle: 'Mutual fund',
      'Asset class': 'Multi-asset',
      Management: 'Index',
      Category: 'Sample Allocation',
      Style: 'Balanced',
      Type: 'Balanced',
      Risk: '3 of 5',
      'Expense ratio': '0.07% (as of 29 Apr 2026)',
      'Horizon class': 'Moderate allocation',
      'Minimum horizon': '5 years',
      'Equity share': '60%',
      'Minimum initial investment': '$3,000',
      'Inception date': '13 Nov 2000',
      'Vanguard fund id': '0001',
    });
  });

  it('shows the target year and no equity share for a target-date fund', async () => {
    const element = await render({
      ...DETAIL,
      horizonClass: 'TargetDate',
      minimumHorizonYears: null,
      equitySharePercent: null,
      targetYear: 2030,
    });

    const shown = attributes(element);
    expect(shown['Target year']).toBe('2030');
    expect(shown['Minimum horizon']).toBe('Set by the target year');
    expect(shown['Equity share']).toBeUndefined();
  });

  it('opens each external link in a new tab, safely, and says so', async () => {
    const element = await render();

    const links = Array.from(element.querySelectorAll<HTMLAnchorElement>('.links a'));
    expect(links.map((a) => a.getAttribute('href'))).toEqual([
      'https://example.com/profile',
      'https://example.com/literature',
      'https://example.com/prospectus.pdf',
    ]);
    for (const link of links) {
      expect(link.getAttribute('target')).toBe('_blank');
      expect(link.getAttribute('rel')).toBe('noopener noreferrer');
      expect(text(link)).toContain('(external site, opens in a new tab)');
    }
  });

  it('says "Not ingested yet" before the first ingestion', async () => {
    const element = await render();

    const section = element.querySelector('section[aria-labelledby="prospectus-title"]')!;
    expect(text(section.querySelector('p')!)).toBe('Not ingested yet.');
  });

  it('shows the ingested date, pages, sections with lengths, missing sections and warnings', async () => {
    const element = await render(DETAIL, PROSPECTUS);

    const section = text(element.querySelector('section[aria-labelledby="prospectus-title"]')!);
    expect(section).toContain('Ingested 6 Dec 2026');
    expect(section).toContain('4 pages · uploaded by an admin');
    expect(Array.from(element.querySelectorAll('.sections li')).map(text)).toEqual([
      'Investment objective: 120 characters',
      'Principal risks: 4,200 characters (cut at the length limit)',
    ]);
    expect(section).toContain('Not found: Performance.');
    expect(section).toContain('A section was cut at the length limit: Principal risks.');
    expect(section).toContain('Sample prospectus attribution.');
  });

  it('shows the attribution and the disclaimer', async () => {
    const element = await render();

    const sources = Array.from(element.querySelectorAll(':scope > article > .source')).map(text);
    expect(sources).toEqual(['Sample attribution line.', 'Sample disclaimer.']);
  });

  it('links back to the catalog list state it came from (VA-R-029)', async () => {
    const element = await render(DETAIL, 'none', {
      catalogUrl: '/catalog?assetClass=Equity&sort=-ticker&page=2',
    });

    const back = element.querySelector('.back a')!;
    expect(back.getAttribute('href')).toBe('/catalog?assetClass=Equity&sort=-ticker&page=2');
  });

  it.each([
    undefined,
    { catalogUrl: '/assessments' },
    { catalogUrl: 'https://example.com/catalog' },
  ])('links back to /catalog without a catalog list state (%o)', async (state) => {
    const element = await render(DETAIL, 'none', state);

    expect(element.querySelector('.back a')!.getAttribute('href')).toBe('/catalog');
  });

  it('says the instrument is not found for an unknown ticker', async () => {
    const element = await render('missing');

    expect(text(element.querySelector('h1')!)).toBe('Instrument not found');
    expect(element.querySelector('a[href="/catalog"]')).not.toBeNull();
  });

  describe('admin panel', () => {
    it('is not shown to an investor', async () => {
      const element = await render();

      expect(element.textContent).not.toContain('Catalog admin');
      expect(element.querySelector('app-instrument-admin-panel')).toBeNull();
    });

    it('on 412 reloads the instrument and its prospectus and says it changed', async () => {
      TestBed.overrideProvider(MeApi, meProvider(true));
      TestBed.overrideProvider(MatDialog, {
        useValue: { open: () => ({ afterClosed: () => of(true) }) },
      });
      const element = await render();
      expect(text(element.querySelector('#admin-title')!)).toBe('Catalog admin');

      Array.from(element.querySelectorAll('button'))
        .find((b) => text(b) === 'Deactivate')!
        .click();
      await new Promise((resolve) => setTimeout(resolve));
      const action = backend.expectOne('/api/v1/admin/instruments/TSTB/deactivate');
      expect(action.request.headers.get('If-Match')).toBe('"41"');
      action.flush(
        { title: 'Precondition failed', code: 'Instrument.VersionMismatch', status: 412 },
        { status: 412, statusText: 'Precondition Failed' },
      );
      await new Promise((resolve) => setTimeout(resolve));
      TestBed.tick();

      backend
        .expectOne('/api/v1/instruments/TSTB')
        .flush({ ...DETAIL, isActive: false }, { headers: { ETag: '"43"' } });
      backend.expectOne('/api/v1/instruments/TSTB/prospectus').flush(PROSPECTUS);
      await new Promise((resolve) => setTimeout(resolve));
      TestBed.tick();

      expect(text(element.querySelector('[role="alert"]')!)).toBe(
        'This instrument changed. Review it and try again.',
      );
      expect(text(element)).toContain('Status: Inactive');
      expect(Array.from(element.querySelectorAll('button')).map(text)).toContain('Activate');
    });
  });
});

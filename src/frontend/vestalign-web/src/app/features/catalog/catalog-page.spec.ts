import { Location } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
  TestRequest,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { RUNTIME_CONFIG } from '../../core/config/runtime-config';
import { catalogPage, meProvider, summary } from '../../../testing/catalog-fixtures';
import CatalogPage from './catalog-page';

describe('CatalogPage', () => {
  let backend: HttpTestingController;

  function configure(isCatalogAdmin: boolean) {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: 'catalog', component: CatalogPage },
          { path: 'catalog/:ticker', children: [] },
        ]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: RUNTIME_CONFIG, useValue: { apiBaseUrl: '' } },
        meProvider(isCatalogAdmin),
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  }

  afterEach(() => backend.verify());

  /** Waits for a pending navigation, then expects the list request. */
  const expectList = async () => {
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    return backend.expectOne((r) => r.url === '/api/v1/instruments');
  };

  async function render(
    answer: (request: TestRequest) => void,
    isCatalogAdmin = false,
    url = '/catalog',
  ) {
    configure(isCatalogAdmin);
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    answer(await expectList());
    await harness.fixture.whenStable();
    return { harness, fixture: harness.fixture, element: harness.routeNativeElement! };
  }

  const text = (element: Element) => element.textContent?.replace(/\s+/g, ' ').trim();

  async function select(element: HTMLElement, label: string, value: string) {
    const field = Array.from(element.querySelectorAll('mat-form-field')).find((f) =>
      f.querySelector('mat-label')?.textContent?.includes(label),
    )!;
    const control = field.querySelector('select')!;
    control.value = value;
    control.dispatchEvent(new Event('change'));
  }

  it('asks for page 1 of 20 by ticker, active only, without unset filters', async () => {
    let params = '';
    await render((r) => {
      params = r.request.params.toString();
      r.flush(catalogPage([summary(1)]));
    });

    expect(params).toBe('page=1&pageSize=20&sort=ticker');
  });

  it('shows each column with labels, "of 5" risk and the expense ratio in percent', async () => {
    const { element } = await render((r) => r.flush(catalogPage([summary(1), summary(2)])));

    const rows = Array.from(element.querySelectorAll('tbody tr'));
    expect(rows.length).toBe(2);
    const cells = Array.from(rows[0].querySelectorAll('td')).map(text);
    expect(cells).toEqual([
      'TSTA',
      'Sample Fund 1',
      'ETF',
      'Fixed income',
      'Sample Category',
      '2 of 5',
      '0.05%',
      'Active',
    ]);
    expect(rows[0].querySelector('a')?.getAttribute('href')).toBe('/catalog/TSTA');
    expect(text(rows[1].querySelectorAll('td')[2])).toBe('Mutual fund');
  });

  it('shows the attribution and the disclaimer under the table', async () => {
    const { element } = await render((r) => r.flush(catalogPage([summary(1)])));

    const after = Array.from(element.querySelectorAll('.source')).map(text);
    expect(after).toEqual(['Sample attribution line.', 'Sample disclaimer.']);
  });

  it('sends the asset class and maximum risk filters and goes back to page 1', async () => {
    const { fixture, element } = await render((r) => r.flush(catalogPage([summary(1)], 45)));

    await select(element, 'Asset class', 'Equity');
    const byClass = await expectList();
    expect(byClass.request.params.toString()).toBe(
      'page=1&pageSize=20&sort=ticker&assetClass=Equity',
    );
    byClass.flush(catalogPage([summary(1)]));
    await fixture.whenStable();

    await select(element, 'Maximum risk', '3');
    const byRisk = await expectList();
    expect(byRisk.request.params.toString()).toBe(
      'page=1&pageSize=20&sort=ticker&assetClass=Equity&maxRiskLevel=3',
    );
    byRisk.flush(catalogPage([]));
    await fixture.whenStable();

    expect(element.textContent).toContain('No instruments match these filters.');
  });

  it.each([
    ['Sort by expense ratio', 'expenseRatio'],
    ['Sort by risk', 'riskLevel'],
  ])('sorts from the "%s" header', async (description, sort) => {
    const { element } = await render((r) => r.flush(catalogPage([summary(1)])));

    const header = Array.from(element.querySelectorAll('th')).find((th) =>
      th.textContent?.includes(description === 'Sort by risk' ? 'Risk' : 'Expense ratio'),
    )!;
    header.querySelector<HTMLElement>('.mat-sort-header-container')!.click();

    const request = await expectList();
    expect(request.request.params.get('sort')).toBe(sort);
    request.flush(catalogPage([summary(1)]));
  });

  it('sorts by ticker descending from the ticker header', async () => {
    const { element } = await render((r) => r.flush(catalogPage([summary(1)])));

    element.querySelector<HTMLElement>('th .mat-sort-header-container')!.click();

    const request = await expectList();
    expect(request.request.params.get('sort')).toBe('-ticker');
    request.flush(catalogPage([summary(1)]));
  });

  it('requests the next page from the paginator', async () => {
    const items = Array.from({ length: 20 }, (_, i) => summary((i % 26) + 1));
    const { element } = await render((r) => r.flush(catalogPage(items, 37)));

    element.querySelector<HTMLButtonElement>('button[aria-label="Next page"]')!.click();

    const request = await expectList();
    expect(request.request.params.toString()).toBe('page=2&pageSize=20&sort=ticker');
    request.flush(catalogPage([summary(1)], 37, 2));
  });

  it('offers no "Inactive only" toggle to an investor', async () => {
    const { element } = await render((r) => r.flush(catalogPage([summary(1)])));

    expect(element.textContent).not.toContain('Inactive only');
  });

  it('lets an admin list the inactive instruments', async () => {
    const { fixture, element } = await render((r) => r.flush(catalogPage([summary(1)])), true);

    element.querySelector<HTMLButtonElement>('mat-slide-toggle button')!.click();

    const request = await expectList();
    expect(request.request.params.toString()).toBe('page=1&pageSize=20&sort=ticker&active=false');
    request.flush(catalogPage([summary(2, { isActive: false })]));
    await fixture.whenStable();
    expect(text(element.querySelector('tbody tr td:last-child')!)).toBe('Inactive');
  });

  it('reads the list state from the URL on load', async () => {
    let params = '';
    const { element } = await render(
      (r) => {
        params = r.request.params.toString();
        r.flush(catalogPage([summary(1)], 45, 2));
      },
      false,
      '/catalog?assetClass=Equity&maxRisk=3&sort=-expenseRatio&page=2',
    );

    expect(params).toBe('page=2&pageSize=20&sort=-expenseRatio&assetClass=Equity&maxRiskLevel=3');
    expect(element.querySelectorAll('select')[0].value).toBe('Equity');
    expect(element.querySelectorAll('select')[1].value).toBe('3');
    const expenseHeader = Array.from(element.querySelectorAll('th')).find((th) =>
      th.textContent?.includes('Expense ratio'),
    )!;
    expect(expenseHeader.getAttribute('aria-sort')).toBe('descending');
  });

  it('falls back to the defaults for invalid values', async () => {
    let params = '';
    await render(
      (r) => {
        params = r.request.params.toString();
        r.flush(catalogPage([summary(1)]));
      },
      false,
      '/catalog?assetClass=Gold&maxRisk=9&sort=name&page=-1&inactiveOnly=yes',
    );

    expect(params).toBe('page=1&pageSize=20&sort=ticker');
  });

  it('writes filters to the URL replacing the entry, and pages as new entries', async () => {
    const items = Array.from({ length: 20 }, (_, i) => summary((i % 26) + 1));
    const { fixture, element } = await render((r) => r.flush(catalogPage(items, 45)));
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate');

    await select(element, 'Asset class', 'Equity');
    (await expectList()).flush(catalogPage(items, 45));
    await fixture.whenStable();
    expect(router.url).toBe('/catalog?assetClass=Equity');
    expect(navigate.mock.lastCall?.[1]?.replaceUrl).toBe(true);

    element.querySelector<HTMLButtonElement>('button[aria-label="Next page"]')!.click();
    (await expectList()).flush(catalogPage(items, 45, 2));
    expect(router.url).toBe('/catalog?assetClass=Equity&page=2');
    expect(navigate.mock.lastCall?.[1]?.replaceUrl).toBe(false);

    await select(element, 'Maximum risk', '2');
    (await expectList()).flush(catalogPage([summary(1)]));
    expect(router.url).toBe('/catalog?assetClass=Equity&maxRisk=2');
  });

  it('hands its list URL to the detail page as navigation state (VA-R-029)', async () => {
    const { harness, element } = await render(
      (r) => r.flush(catalogPage([summary(1)])),
      false,
      '/catalog?assetClass=Equity&page=2',
    );

    (element.querySelector('table a') as HTMLAnchorElement).click();
    await harness.fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/catalog/TSTA');
    expect(TestBed.inject(Location).getState()).toEqual(
      expect.objectContaining({ catalogUrl: '/catalog?assetClass=Equity&page=2' }),
    );
  });

  it('restores the list state when its URL is opened again after a detail page', async () => {
    const { harness } = await render(
      (r) => r.flush(catalogPage([summary(1)])),
      false,
      '/catalog?assetClass=Equity&page=2',
    );

    await harness.navigateByUrl('/catalog/TSTA');
    // The browser's back button restores this URL (checked end to end in catalog.e2e.ts).
    await harness.navigateByUrl('/catalog?assetClass=Equity&page=2');

    const request = await expectList();
    expect(request.request.params.toString()).toBe(
      'page=2&pageSize=20&sort=ticker&assetClass=Equity',
    );
    request.flush(catalogPage([summary(1)]));
  });
});

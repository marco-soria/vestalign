import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
  TestRequest,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AssessmentSummary, Page } from '../../core/api/assessments-api';
import { RUNTIME_CONFIG } from '../../core/config/runtime-config';
import HistoryPage from './history-page';

describe('HistoryPage', () => {
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: RUNTIME_CONFIG, useValue: { apiBaseUrl: '' } },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  const row = (n: number): AssessmentSummary => ({
    id: `0193a0b0-0000-7000-8000-0000000000${String(n).padStart(2, '0')}`,
    completedAt: `2026-12-${String(n).padStart(2, '0')}T10:00:00+00:00`,
    profile: n % 2 ? 'Balanced' : 'AggressiveGrowth',
    policyVersion: 1,
  });

  const page = (
    items: AssessmentSummary[],
    totalCount = items.length,
    pageNumber = 1,
  ): Page<AssessmentSummary> => ({
    items,
    page: pageNumber,
    pageSize: 20,
    totalCount,
  });

  const expectList = () => {
    TestBed.tick();
    return backend.expectOne((r) => r.url === '/api/v1/assessments');
  };

  async function render(answer: (request: TestRequest) => void) {
    const fixture = TestBed.createComponent(HistoryPage);
    fixture.detectChanges();
    answer(expectList());
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement };
  }

  it('asks for page 1 of 20, newest first', async () => {
    let params = '';
    await render((r) => {
      params = r.request.params.toString();
      r.flush(page([row(2), row(1)]));
    });

    expect(params).toBe('page=1&pageSize=20&sort=-completedAt');
  });

  it('shows one row per assessment with date link, profile name and policy version', async () => {
    const { element } = await render((r) => r.flush(page([row(2), row(1)])));

    const rows = Array.from(element.querySelectorAll('tbody tr'));
    expect(rows.length).toBe(2);
    const cells = Array.from(rows[0].querySelectorAll('td')).map((c) => c.textContent?.trim());
    expect(cells[0]).toContain('Dec 2026');
    expect(cells.slice(1)).toEqual(['Aggressive growth', '1']);
    expect(rows[0].querySelector('a')?.getAttribute('href')).toBe(`/assessments/${row(2).id}`);
  });

  it('requests the next page from the paginator', async () => {
    const { element } = await render((r) =>
      r.flush(
        page(
          Array.from({ length: 20 }, (_, i) => row(i + 1)),
          25,
        ),
      ),
    );

    element.querySelector<HTMLButtonElement>('button[aria-label="Next page"]')!.click();

    const request = expectList();
    expect(request.request.params.toString()).toBe('page=2&pageSize=20&sort=-completedAt');
    request.flush(page([row(21)], 25, 2));
  });

  it('sorts oldest first from the date header and goes back to page 1', async () => {
    const { element } = await render((r) => r.flush(page([row(2), row(1)])));

    element.querySelector<HTMLElement>('th .mat-sort-header-container')!.click();

    const request = expectList();
    expect(request.request.params.toString()).toBe('page=1&pageSize=20&sort=completedAt');
    request.flush(page([row(1), row(2)]));
  });

  it('shows an empty state with a link to the questionnaire', async () => {
    const { element } = await render((r) => r.flush(page([])));

    expect(element.textContent).toContain('You have not completed an assessment yet.');
    expect(element.querySelector('a[href="/assessment"]')?.textContent?.trim()).toBe(
      'Start assessment',
    );
    expect(element.querySelector('table')).toBeNull();
  });
});

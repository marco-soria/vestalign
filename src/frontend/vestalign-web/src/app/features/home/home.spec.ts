import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
  TestRequest,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ALIVE_TIMEOUT_MS } from '../../core/api/health-api';
import { AuthProvider } from '../../core/auth/auth-provider';
import { FakeAuthProvider } from '../../core/auth/fake-auth-provider';
import { P03_ASSESSMENT } from '../../../testing/suitability-fixtures';
import { RUNTIME_CONFIG } from '../../core/config/runtime-config';
import { Home } from './home';

describe('Home', () => {
  let backend: HttpTestingController;
  let provider: FakeAuthProvider;

  beforeEach(() => {
    provider = new FakeAuthProvider();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthProvider, useValue: provider },
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: RUNTIME_CONFIG, useValue: { apiBaseUrl: '' } },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  /** Renders the page and answers its `GET /alive` with `answer` (and `GET current` with `current` when signed in). */
  async function render(
    answer: (request: TestRequest) => void = (r) => r.flush('Healthy'),
    current?: (request: TestRequest) => void,
  ) {
    const fixture = TestBed.createComponent(Home);
    fixture.detectChanges();
    TestBed.tick(); // the resource sends its request from an effect
    answer(backend.expectOne('/alive'));
    if (current) {
      current(backend.expectOne('/api/v1/assessments/current'));
    }
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  const status = (element: HTMLElement) =>
    element.querySelector('[role="status"]')?.textContent?.trim();

  it('shows the heading and the three steps', async () => {
    const element = await render();

    expect(element.querySelector('h1')?.textContent).toBe(
      'Find investments that match your risk profile',
    );
    expect(element.querySelectorAll('ol li').length).toBe(3);
  });

  it('says "API online" when /alive answers 200', async () => {
    expect(status(await render())).toBe('API online');
  });

  it('gives up on /alive after ALIVE_TIMEOUT_MS, so a silent Api cannot leave the check pending', async () => {
    let timeout: number | undefined;
    await render((r) => {
      timeout = r.request.timeout;
      r.flush('Healthy');
    });

    expect(timeout).toBe(ALIVE_TIMEOUT_MS);
  });

  it('says "API unreachable" when /alive fails', async () => {
    const element = await render((r) => r.error(new ProgressEvent('error')));

    expect(status(element)).toBe('API unreachable');
  });

  it('links "Start assessment" to the questionnaire and asks for no profile when signed out', async () => {
    const element = await render();

    const start = Array.from(element.querySelectorAll('a')).find(
      (a) => a.textContent?.trim() === 'Start assessment',
    )!;
    expect(start.getAttribute('href')).toBe('/assessment');
    expect(element.textContent).not.toContain('Your current profile');
    backend.expectNone('/api/v1/assessments/current');
  });

  it('shows the current profile with a link to it when signed in', async () => {
    provider.stored = { accessToken: 't', expiresAt: '2999-01-01T00:00:00Z' };
    const element = await render(undefined, (r) => r.flush(P03_ASSESSMENT));

    const line = element.querySelector('.current')!;
    expect(line.textContent?.replace(/\s+/g, ' ').trim()).toBe(
      'Your current profile: Moderate · View',
    );
    expect(line.querySelector('a')?.getAttribute('href')).toBe(`/assessments/${P03_ASSESSMENT.id}`);
  });

  it('shows no profile line when the signed-in user has none yet', async () => {
    provider.stored = { accessToken: 't', expiresAt: '2999-01-01T00:00:00Z' };
    const element = await render(undefined, (r) =>
      r.flush(
        { title: 'Resource not found', code: 'Assessment.NoneCompleted' },
        { status: 404, statusText: 'Not Found' },
      ),
    );

    expect(element.textContent).not.toContain('Your current profile');
    expect(element.querySelector('a[href="/assessment"]')).not.toBeNull();
  });
});

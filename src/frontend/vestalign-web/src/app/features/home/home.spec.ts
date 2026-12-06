import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
  TestRequest,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ALIVE_TIMEOUT_MS } from '../../core/api/health-api';
import { RUNTIME_CONFIG } from '../../core/config/runtime-config';
import { Home } from './home';

describe('Home', () => {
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

  /** Renders the page and answers its `GET /alive` with `answer`. */
  async function render(answer: (request: TestRequest) => void = (r) => r.flush('Healthy')) {
    const fixture = TestBed.createComponent(Home);
    fixture.detectChanges();
    TestBed.tick(); // the resource sends its request from an effect
    answer(backend.expectOne('/alive'));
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

  it('keeps "Start assessment" focusable but aria-disabled, described by "Available soon"', async () => {
    const element = await render();
    const button = Array.from(element.querySelectorAll('button')).find(
      (b) => b.textContent?.trim() === 'Start assessment',
    )!;

    expect(button.getAttribute('aria-disabled')).toBe('true');
    expect(button.hasAttribute('disabled')).toBe(false);
    expect(button.tabIndex).toBeGreaterThanOrEqual(0);
    button.focus();
    expect(document.activeElement).toBe(button);

    const hintId = button.getAttribute('aria-describedby')!;
    expect(element.querySelector(`#${hintId}`)?.textContent?.trim()).toBe('Available soon');

    // A click is a no-op: no request, no navigation, no error.
    expect(() => button.click()).not.toThrow();
    backend.expectNone(() => true);
  });
});

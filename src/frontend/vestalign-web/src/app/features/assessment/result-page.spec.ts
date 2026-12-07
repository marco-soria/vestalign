import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Assessment } from '../../core/api/assessments-api';
import { RUNTIME_CONFIG } from '../../core/config/runtime-config';
import { problemDetailsInterceptor } from '../../core/http/problem-details.interceptor';
import { UNKNOWN_REASON_TEXT } from '../../core/suitability/reason-text';
import { P03_ASSESSMENT, QUESTIONNAIRE_V1 } from '../../../testing/suitability-fixtures';
import ResultPage from './result-page';

describe('ResultPage', () => {
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: 'assessments/:id', component: ResultPage },
          { path: 'assessments/:id/recommendation', children: [] },
        ]),
        provideHttpClient(withInterceptors([problemDetailsInterceptor])),
        provideHttpClientTesting(),
        { provide: RUNTIME_CONFIG, useValue: { apiBaseUrl: '' } },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  async function render(answer: (id: string) => void) {
    const harness = await RouterTestingHarness.create();
    const navigation = harness.navigateByUrl(`/assessments/${P03_ASSESSMENT.id}`);
    await navigation;
    TestBed.tick();
    answer(P03_ASSESSMENT.id);
    backend.expectOne('/api/v1/questionnaire').flush(QUESTIONNAIRE_V1);
    await new Promise((resolve) => setTimeout(resolve));
    await harness.fixture.whenStable();
    return harness.routeNativeElement!;
  }

  const ok = (assessment: Assessment) => (id: string) =>
    backend.expectOne(`/api/v1/assessments/${id}`).flush(assessment);

  const text = (element: Element) => element.textContent?.replace(/\s+/g, ' ').trim();

  it('shows the profile name and its description', async () => {
    const element = await render(ok(P03_ASSESSMENT));

    expect(text(element.querySelector('h1')!)).toBe('Your risk profile: Moderate');
    expect(text(element)).toContain('Moderate: some growth, with limited ups and downs.');
  });

  it('labels both scores as meters with value text and level, never colour alone', async () => {
    const element = await render(ok(P03_ASSESSMENT));

    const capacity = element.querySelector<HTMLMeterElement>('meter#capacity-meter')!;
    expect(capacity.value).toBe(85);
    expect(text(element.querySelector('label[for="capacity-meter"]')!)).toBe(
      'Capacity: your financial situation',
    );
    expect(capacity.getAttribute('aria-valuetext')).toBe('85 of 100, Aggressive growth');
    expect(text(element.querySelector('#capacity-value')!)).toBe('85 of 100 · Aggressive growth');
    expect(text(element.querySelector('#tolerance-value')!)).toBe('100 of 100 · Aggressive growth');
  });

  it('explains the binding axis, the applied cap and the notice', async () => {
    const element = await render(ok(P03_ASSESSMENT));

    expect(text(element)).toContain('Your financial situation set your profile.');
    expect(text(element)).toContain('Capacity after limits: Moderate');
    const reasons = Array.from(element.querySelectorAll('.reasons li')).map(text);
    expect(reasons).toEqual([
      'You need this money within 3 years, so your capacity is limited to Moderate.',
      'Your attitude to risk is well above what your situation can support. Your profile follows your situation.',
    ]);
  });

  it('shows the parameters, the answers with wording, the disclaimer and the next steps', async () => {
    const element = await render(ok(P03_ASSESSMENT));

    expect(text(element)).toContain('Highest fund risk level: 3 of 5');
    expect(text(element)).toContain('Target share in stocks: 40%');
    expect(text(element.querySelector('.answers dt')!)).toBe(
      'When do you expect to withdraw most of this money?',
    );
    expect(text(element.querySelector('.answers dd')!)).toBe('In 1 to 2 years');
    expect(text(element.querySelector('[role="note"]')!)).toBe(P03_ASSESSMENT.disclaimer);
    expect(element.querySelector('a[href="/assessment"]')?.textContent?.trim()).toBe(
      'Take the questionnaire again',
    );
    expect(element.querySelector('a[href="/methodology"]')).not.toBeNull();
  });

  it('asks for the recommendation with "See matching funds", then shows it', async () => {
    const element = await render(ok(P03_ASSESSMENT));
    const button = Array.from(element.querySelectorAll('button')).find(
      (b) => text(b) === 'See matching funds',
    )!;

    button.click();
    await new Promise((resolve) => setTimeout(resolve));
    expect(button.getAttribute('aria-disabled')).toBe('true');
    backend
      .expectOne({ method: 'POST', url: `/api/v1/assessments/${P03_ASSESSMENT.id}/recommendation` })
      .flush({}, { status: 201, statusText: 'Created' });
    await new Promise((resolve) => setTimeout(resolve));

    expect(TestBed.inject(Router).url).toBe(`/assessments/${P03_ASSESSMENT.id}/recommendation`);
  });

  it('renders unknown codes with neutral fallbacks instead of breaking', async () => {
    const element = await render(
      ok({
        ...P03_ASSESSMENT,
        appliedCaps: ['Cap.SomethingNew'],
        notices: [],
        bindingAxis: 'Neither',
      }),
    );

    expect(Array.from(element.querySelectorAll('.reasons li')).map(text)).toEqual([
      UNKNOWN_REASON_TEXT,
    ]);
    expect(text(element)).toContain('Your answers set your profile.');
  });

  it('shows a not-found message for a 404', async () => {
    const element = await render((id) =>
      backend
        .expectOne(`/api/v1/assessments/${id}`)
        .flush(
          { title: 'Resource not found', code: 'Assessment.NotFound' },
          { status: 404, statusText: 'Not Found' },
        ),
    );

    expect(text(element.querySelector('h1')!)).toBe('Assessment not found');
    expect(text(element.querySelector('[role="alert"]')!)).toBe(
      'We could not find this assessment.',
    );
  });
});

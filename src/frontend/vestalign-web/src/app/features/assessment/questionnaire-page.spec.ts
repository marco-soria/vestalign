import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { problemDetailsInterceptor } from '../../core/http/problem-details.interceptor';
import { RUNTIME_CONFIG } from '../../core/config/runtime-config';
import { Questionnaire } from '../../core/api/questionnaire-api';
import {
  P03_ANSWERS,
  P03_ASSESSMENT,
  QUESTIONNAIRE_V1,
} from '../../../testing/suitability-fixtures';
import QuestionnairePage, { POLICY_UPDATED_TEXT } from './questionnaire-page';

describe('QuestionnairePage', () => {
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([problemDetailsInterceptor])),
        provideHttpClientTesting(),
        { provide: RUNTIME_CONFIG, useValue: { apiBaseUrl: '' } },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  /** Lets a rejected request reach the component (a macrotask), then renders. */
  async function settle(fixture: { whenStable(): Promise<unknown> }) {
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();
  }

  async function render(questionnaire: Questionnaire = QUESTIONNAIRE_V1) {
    const fixture = TestBed.createComponent(QuestionnairePage);
    fixture.detectChanges();
    TestBed.tick();
    backend.expectOne('/api/v1/questionnaire').flush(questionnaire);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    return { fixture, element };
  }

  const radio = (element: HTMLElement, question: string, option: string) =>
    element.querySelector<HTMLInputElement>(
      `#q-${question} input[type="radio"][value="${option}"]`,
    ) ??
    Array.from(
      element.querySelectorAll<HTMLInputElement>(`#q-${question} input[type="radio"]`),
    ).find(
      (input) =>
        input.closest('mat-radio-button')?.textContent?.trim() === labelOf(question, option),
    )!;

  const labelOf = (question: string, option: string) =>
    QUESTIONNAIRE_V1.sections
      .flatMap((s) => s.questions)
      .find((q) => q.code === question)!
      .options.find((o) => o.code === option)!.label;

  async function answer(
    fixture: { whenStable(): Promise<unknown> },
    element: HTMLElement,
    answers: Record<string, string>,
  ) {
    for (const [question, option] of Object.entries(answers)) {
      radio(element, question, option).click();
    }
    await fixture.whenStable();
  }

  const submitButton = (element: HTMLElement) =>
    Array.from(element.querySelectorAll('button')).find(
      (b) => b.textContent?.trim() === 'See my profile',
    )!;

  it('renders two fieldsets with a legend per question and one radio per option', async () => {
    const { element } = await render();

    const sections = Array.from(element.querySelectorAll('fieldset.section > legend')).map((l) =>
      l.textContent?.trim(),
    );
    expect(sections).toEqual(['Your financial situation', 'Your attitude to risk']);
    const questions = element.querySelectorAll('fieldset.question');
    expect(questions.length).toBe(10);
    expect(questions[0].querySelector('legend')?.textContent?.trim()).toBe(
      'When do you expect to withdraw most of this money?',
    );
    expect(questions[0].querySelectorAll('input[type="radio"]').length).toBe(6);
  });

  it('shows an error summary linking to every unanswered question and sends nothing', async () => {
    const { fixture, element } = await render();
    const allButOne = Object.fromEntries(
      Object.entries(P03_ANSWERS).filter(([question]) => question !== 'T5_KNOWLEDGE'),
    );
    await answer(fixture, element, allButOne);

    submitButton(element).click();
    await fixture.whenStable();

    const summary = element.querySelector('[role="alert"]')!;
    expect(summary.querySelector('h2')?.textContent).toBe('Answer every question');
    const links = Array.from(summary.querySelectorAll('a'));
    expect(links.map((a) => a.textContent?.trim())).toEqual([
      'Which statement best describes your investing knowledge?',
    ]);
    expect(document.activeElement).toBe(summary);
    expect(element.querySelector('#q-T5_KNOWLEDGE-error')?.textContent).toBe('Select an answer.');
    backend.expectNone('/api/v1/assessments');
  });

  it('moves focus to the question when its error summary link is used', async () => {
    const { fixture, element } = await render();
    document.body.appendChild(element);
    submitButton(element).click();
    await fixture.whenStable();

    element
      .querySelector<HTMLAnchorElement>('[role="alert"] a[href="#q-C3_SHARE_OF_ASSETS"]')!
      .click();

    expect((document.activeElement as HTMLElement).closest('fieldset')?.id).toBe(
      'q-C3_SHARE_OF_ASSETS',
    );
    element.remove();
  });

  it('submits every answer in question order and opens the result', async () => {
    const { fixture, element } = await render();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    await answer(fixture, element, P03_ANSWERS);

    submitButton(element).click();
    await fixture.whenStable();
    expect(submitButton(element).getAttribute('aria-disabled')).toBe('true');
    const request = backend.expectOne({ method: 'POST', url: '/api/v1/assessments' });
    expect(request.request.body).toEqual({
      policyVersion: 1,
      answers: Object.entries(P03_ANSWERS).map(([questionCode, optionCode]) => ({
        questionCode,
        optionCode,
      })),
    });
    request.flush(P03_ASSESSMENT, { status: 201, statusText: 'Created' });
    await fixture.whenStable();

    expect(navigate).toHaveBeenCalledWith(['/assessments', P03_ASSESSMENT.id]);
  });

  it('on 409 PolicyOutdated reloads the questionnaire, keeps answers that still exist and says why', async () => {
    const { fixture, element } = await render();
    await answer(fixture, element, P03_ANSWERS);
    submitButton(element).click();
    await fixture.whenStable();
    backend
      .expectOne({ method: 'POST', url: '/api/v1/assessments' })
      .flush(
        { title: 'Conflict', code: 'Assessment.PolicyOutdated' },
        { status: 409, statusText: 'Conflict' },
      );
    await fixture.whenStable();

    // Version 2 drops the option D of T3 and keeps everything else.
    const v2: Questionnaire = {
      policyVersion: 2,
      sections: QUESTIONNAIRE_V1.sections.map((s) => ({
        ...s,
        questions: s.questions.map((q) =>
          q.code === 'T3_RANGE_CHOICE'
            ? { ...q, options: q.options.filter((o) => o.code !== 'D') }
            : q,
        ),
      })),
    };
    TestBed.tick();
    backend.expectOne('/api/v1/questionnaire').flush(v2);
    await fixture.whenStable();

    expect(element.querySelector('[role="status"]')?.textContent?.trim()).toBe(POLICY_UPDATED_TEXT);
    expect(radio(element, 'C1_HORIZON', 'Y1_2').checked).toBe(true);
    expect(element.querySelectorAll('#q-T3_RANGE_CHOICE input[type="radio"]:checked').length).toBe(
      0,
    );

    submitButton(element).click();
    await fixture.whenStable();
    expect(
      Array.from(element.querySelectorAll('[role="alert"] a')).map((a) => a.getAttribute('href')),
    ).toEqual(['#q-T3_RANGE_CHOICE']);
    backend.expectNone('/api/v1/assessments');
  });

  it('shows the error message of any other failure', async () => {
    const { fixture, element } = await render();
    await answer(fixture, element, P03_ANSWERS);
    submitButton(element).click();
    await fixture.whenStable();
    backend
      .expectOne({ method: 'POST', url: '/api/v1/assessments' })
      .flush(
        { title: 'Forbidden', detail: 'The user is not provisioned.', code: 'User.NotProvisioned' },
        { status: 403, statusText: 'Forbidden' },
      );
    await fixture.whenStable();
    await settle(fixture);

    expect(element.querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      'Forbidden: The user is not provisioned.',
    );
  });
});

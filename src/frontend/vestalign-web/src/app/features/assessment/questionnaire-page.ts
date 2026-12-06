import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  effect,
  ElementRef,
  inject,
  Injector,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormRecord, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButton } from '@angular/material/button';
import { MatRadioButton, MatRadioGroup } from '@angular/material/radio';
import { Router } from '@angular/router';
import { AssessmentsApi, POLICY_OUTDATED } from '../../core/api/assessments-api';
import { Questionnaire, QuestionnaireApi } from '../../core/api/questionnaire-api';
import { ApiError } from '../../core/http/api-error';
import { errorMessage } from '../../core/http/problem-details.interceptor';

export const POLICY_UPDATED_TEXT = 'The questionnaire was updated. Please review your answers.';

/** Questionnaire v1 on one page, two sections (Brief #10). Answers are sent as-is; the Api scores them. */
@Component({
  selector: 'app-questionnaire-page',
  imports: [ReactiveFormsModule, MatButton, MatRadioGroup, MatRadioButton],
  templateUrl: './questionnaire-page.html',
  styleUrl: './questionnaire-page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export default class QuestionnairePage {
  private readonly assessments = inject(AssessmentsApi);
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);
  private readonly summary = viewChild<ElementRef<HTMLElement>>('summary');

  protected readonly questionnaire = inject(QuestionnaireApi).questionnaire();
  protected readonly form = new FormRecord<FormControl<string | null>>({});
  /** Unanswered question codes, shown after a submit attempt. */
  protected readonly missing = signal<readonly string[]>([]);
  protected readonly submitted = signal(false);
  protected readonly sending = signal(false);
  protected readonly updated = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly errorMessage = errorMessage;
  protected readonly updatedText = POLICY_UPDATED_TEXT;

  constructor() {
    // A (re)loaded questionnaire rebuilds the controls and keeps the answers whose codes still exist.
    effect(() => {
      if (this.questionnaire.hasValue()) {
        this.rebuild(this.questionnaire.value());
      }
    });
    this.form.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.submitted() && this.missing.set(this.unanswered()));
  }

  protected questionText(code: string): string {
    const questions = this.questionnaire.hasValue()
      ? this.questionnaire.value().sections.flatMap((s) => s.questions)
      : [];
    return questions.find((q) => q.code === code)?.text ?? code;
  }

  protected isMissing(code: string): boolean {
    return this.missing().includes(code);
  }

  /** Error summary link: focus the question's selected option, or its first one. */
  protected focusQuestion(event: Event, code: string): void {
    event.preventDefault();
    const group = document.getElementById(`q-${code}`);
    const radio =
      group?.querySelector<HTMLInputElement>('input[type="radio"]:checked') ??
      group?.querySelector<HTMLInputElement>('input[type="radio"]');
    radio?.focus();
  }

  protected async submit(): Promise<void> {
    if (this.sending() || !this.questionnaire.hasValue()) {
      return;
    }
    this.submitted.set(true);
    this.error.set(null);
    const missing = this.unanswered();
    this.missing.set(missing);
    if (missing.length > 0) {
      afterNextRender(
        { write: () => this.summary()?.nativeElement.focus() },
        { injector: this.injector },
      );
      return;
    }
    const questionnaire = this.questionnaire.value();
    this.sending.set(true);
    try {
      const assessment = await this.assessments.submit({
        policyVersion: questionnaire.policyVersion,
        answers: questionnaire.sections
          .flatMap((s) => s.questions)
          .map((q) => ({ questionCode: q.code, optionCode: this.form.controls[q.code].value! })),
      });
      await this.router.navigate(['/assessments', assessment.id]);
    } catch (error: unknown) {
      if (error instanceof ApiError && error.code === POLICY_OUTDATED) {
        this.updated.set(true);
        this.submitted.set(false);
        this.missing.set([]);
        this.questionnaire.reload();
      } else {
        this.error.set(errorMessage(error));
      }
    } finally {
      this.sending.set(false);
    }
  }

  private unanswered(): string[] {
    return Object.entries(this.form.controls)
      .filter(([, control]) => control.invalid)
      .map(([code]) => code);
  }

  private rebuild(questionnaire: Questionnaire): void {
    const questions = questionnaire.sections.flatMap((s) => s.questions);
    for (const code of Object.keys(this.form.controls)) {
      if (!questions.some((q) => q.code === code)) {
        this.form.removeControl(code, { emitEvent: false });
      }
    }
    for (const question of questions) {
      const previous = this.form.controls[question.code]?.value ?? null;
      const kept = question.options.some((o) => o.code === previous) ? previous : null;
      this.form.setControl(question.code, new FormControl(kept, Validators.required), {
        emitEvent: false,
      });
    }
  }
}

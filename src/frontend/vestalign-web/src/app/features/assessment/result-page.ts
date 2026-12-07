import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatAnchor } from '@angular/material/button';
import {
  MatExpansionPanel,
  MatExpansionPanelHeader,
  MatExpansionPanelTitle,
} from '@angular/material/expansion';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { map } from 'rxjs';
import { AssessmentsApi } from '../../core/api/assessments-api';
import { QuestionnaireApi } from '../../core/api/questionnaire-api';
import { ApiError } from '../../core/http/api-error';
import { errorMessage } from '../../core/http/problem-details.interceptor';
import {
  bindingAxisText,
  levelName,
  profileText,
  reasonText,
} from '../../core/suitability/reason-text';
import { SeeMatchingFunds } from '../recommendation/see-matching-funds';

/** One assessment as the Api computed it (ADR-0002): codes rendered as sentences, numbers as-is. */
@Component({
  selector: 'app-result-page',
  imports: [
    DatePipe,
    RouterLink,
    MatAnchor,
    MatExpansionPanel,
    MatExpansionPanelHeader,
    MatExpansionPanelTitle,
    SeeMatchingFunds,
  ],
  templateUrl: './result-page.html',
  styleUrl: './result-page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export default class ResultPage {
  private readonly router = inject(Router);
  private readonly id = toSignal(
    inject(ActivatedRoute).paramMap.pipe(map((p) => p.get('id') ?? undefined)),
  );

  protected readonly assessment = inject(AssessmentsApi).assessment(this.id);
  /** Wording for "Your answers"; a code without wording is shown as the code. */
  private readonly questionnaire = inject(QuestionnaireApi).questionnaire();

  protected readonly notFound = computed(() => {
    const error = this.assessment.error();
    return error instanceof ApiError && error.status === 404;
  });

  protected readonly answers = computed(() => {
    if (!this.assessment.hasValue()) {
      return [];
    }
    const questions = this.questionnaire.hasValue()
      ? this.questionnaire.value().sections.flatMap((s) => s.questions)
      : [];
    return this.assessment.value().answers.map((a) => {
      const question = questions.find((q) => q.code === a.questionCode);
      return {
        code: a.questionCode,
        question: question?.text ?? a.questionCode,
        answer: question?.options.find((o) => o.code === a.optionCode)?.label ?? a.optionCode,
      };
    });
  });

  protected showRecommendation(id: string): Promise<boolean> {
    return this.router.navigate(['/assessments', id, 'recommendation']);
  }

  protected readonly levelName = levelName;
  protected readonly profileText = profileText;
  protected readonly reasonText = reasonText;
  protected readonly bindingAxisText = bindingAxisText;
  protected readonly errorMessage = errorMessage;
}

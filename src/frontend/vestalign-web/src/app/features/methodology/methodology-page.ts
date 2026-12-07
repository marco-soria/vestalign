import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { MethodologyApi } from '../../core/api/methodology-api';
import { errorMessage } from '../../core/http/problem-details.interceptor';
import { horizonClassLabel, sectionLabel } from '../../core/catalog/labels';
import { criterionText, windowRuleText } from '../../core/recommendations/reason-text';
import { levelName, profileText, reasonText } from '../../core/suitability/reason-text';

/** The published rules (public): everything comes from `GET /api/v1/methodology`; no rule lives here (ADR-0002). */
@Component({
  selector: 'app-methodology-page',
  templateUrl: './methodology-page.html',
  styleUrl: './methodology-page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export default class MethodologyPage {
  protected readonly methodology = inject(MethodologyApi).methodology();

  /** Cap rows with the wording of the question and the answer that trigger them. */
  protected readonly caps = computed(() => {
    if (!this.methodology.hasValue()) {
      return [];
    }
    const questions = this.methodology.value().sections.flatMap((s) => s.questions);
    return this.methodology.value().caps.map((cap) => {
      const question = questions.find((q) => q.code === cap.questionCode);
      return {
        ...cap,
        question: question?.text ?? cap.questionCode,
        answer: question?.options.find((o) => o.code === cap.optionCode)?.label ?? cap.optionCode,
      };
    });
  });

  protected readonly levelName = levelName;
  protected readonly profileText = profileText;
  protected readonly reasonText = reasonText;
  protected readonly horizonClassLabel = horizonClassLabel;
  protected readonly sectionLabel = sectionLabel;
  protected readonly criterionText = criterionText;
  protected readonly windowRuleText = windowRuleText;
  protected readonly errorMessage = errorMessage;
}

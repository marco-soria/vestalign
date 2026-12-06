import { httpResource } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { API_BASE } from './api-base';
import { Axis } from './suitability-types';

/** `GET /api/v1/questionnaire`: codes and wording, never points (VA-D-123). */
export interface Questionnaire {
  readonly policyVersion: number;
  readonly sections: readonly QuestionnaireSection[];
}

export interface QuestionnaireSection {
  readonly axis: Axis;
  readonly title: string;
  readonly questions: readonly QuestionnaireQuestion[];
}

export interface QuestionnaireQuestion {
  readonly code: string;
  readonly text: string;
  readonly options: readonly { readonly code: string; readonly label: string }[];
}

@Injectable({ providedIn: 'root' })
export class QuestionnaireApi {
  private readonly url = `${inject(API_BASE)}/questionnaire`;

  /** Call from an injection context; `reload()` fetches the current questionnaire again (409 PolicyOutdated). */
  questionnaire() {
    return httpResource<Questionnaire>(() => this.url);
  }
}

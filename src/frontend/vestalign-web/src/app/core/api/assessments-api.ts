import { HttpClient, httpResource } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE } from './api-base';
import { ProfileLevel } from './suitability-types';

export const POLICY_OUTDATED = 'Assessment.PolicyOutdated';

export interface Answer {
  readonly questionCode: string;
  readonly optionCode: string;
}

export interface SubmitAssessment {
  readonly policyVersion: number;
  readonly answers: readonly Answer[];
}

export interface AxisResult {
  readonly score: number;
  readonly level: ProfileLevel;
}

/** A completed, immutable assessment: codes and numbers only, plus the disclaimer (VA-D-126). */
export interface Assessment {
  readonly id: string;
  readonly completedAt: string;
  readonly policyVersion: number;
  readonly profile: ProfileLevel;
  readonly capacity: AxisResult;
  readonly tolerance: AxisResult;
  readonly cappedCapacityLevel: ProfileLevel;
  readonly appliedCaps: readonly string[];
  readonly bindingAxis: string;
  readonly notices: readonly string[];
  readonly horizonBand: string;
  readonly parameters: { readonly maxInstrumentRisk: number; readonly targetEquityShare: number };
  readonly answers: readonly Answer[];
  readonly disclaimer: string;
}

export interface AssessmentSummary {
  readonly id: string;
  readonly completedAt: string;
  readonly profile: ProfileLevel;
  readonly policyVersion: number;
}

export interface Page<T> {
  readonly items: readonly T[];
  readonly page: number;
  readonly pageSize: number;
  readonly totalCount: number;
}

/** The history sort whitelist (VA-D-129). */
export type AssessmentSort = 'completedAt' | '-completedAt';

export interface AssessmentListParams {
  readonly page: number;
  readonly pageSize: number;
  readonly sort: AssessmentSort;
}

@Injectable({ providedIn: 'root' })
export class AssessmentsApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE)}/assessments`;

  /** `POST /api/v1/assessments`: 201 with the assessment; 409 `Assessment.PolicyOutdated` for an old questionnaire. */
  submit(request: SubmitAssessment): Promise<Assessment> {
    return firstValueFrom(this.http.post<Assessment>(this.url, request));
  }

  /**
   * The latest assessment; 404 `Assessment.NoneCompleted` when there is none. Sends nothing while `enabled` is false
   * (signed out). Call from an injection context.
   */
  current(enabled: () => boolean = () => true) {
    return httpResource<Assessment>(() => (enabled() ? `${this.url}/current` : undefined));
  }

  /** One assessment of the signed-in user; another user's is 404 `Assessment.NotFound` (VA-D-127). */
  assessment(id: () => string | undefined) {
    return httpResource<Assessment>(() => {
      const value = id();
      return value ? `${this.url}/${encodeURIComponent(value)}` : undefined;
    });
  }

  /** One history page; reloads when `params` changes. */
  list(params: () => AssessmentListParams) {
    return httpResource<Page<AssessmentSummary>>(() => {
      const { page, pageSize, sort } = params();
      return { url: this.url, params: { page, pageSize, sort } };
    });
  }
}

import { httpResource } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { API_BASE } from './api-base';
import { Axis, ProfileLevel } from './suitability-types';

/** `GET /api/v1/methodology` (anonymous): the current policy as published rules, with wording and points. */
export interface Methodology {
  readonly policyVersion: number;
  readonly scoring: {
    readonly axisMaximumPoints: number;
    readonly scoreMultiplier: number;
    readonly scoreMaximum: number;
    readonly noticeLevelGap: number;
  };
  readonly sections: readonly MethodologySection[];
  readonly levelBands: readonly {
    readonly minScore: number;
    readonly maxScore: number;
    readonly level: ProfileLevel;
  }[];
  readonly caps: readonly MethodologyCap[];
  readonly parameters: readonly {
    readonly level: ProfileLevel;
    readonly maxInstrumentRisk: number;
    readonly targetEquityShare: number;
  }[];
  readonly disclaimer: string;
}

export interface MethodologySection {
  readonly axis: Axis;
  readonly title: string;
  readonly questions: readonly {
    readonly code: string;
    readonly text: string;
    readonly options: readonly {
      readonly code: string;
      readonly label: string;
      readonly points: number;
    }[];
  }[];
}

export interface MethodologyCap {
  readonly reasonCode: string;
  readonly questionCode: string;
  readonly optionCode: string;
  readonly maximumLevel: ProfileLevel;
}

@Injectable({ providedIn: 'root' })
export class MethodologyApi {
  private readonly url = `${inject(API_BASE)}/methodology`;

  /** Call from an injection context. */
  methodology() {
    return httpResource<Methodology>(() => this.url);
  }
}

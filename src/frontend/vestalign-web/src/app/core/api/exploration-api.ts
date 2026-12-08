import { HttpClient, httpResource } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE } from './api-base';
import { SectionKind } from './prospectus-api';

export type ExplorationRole = 'Primary' | 'Shortlist' | 'None';

/** One result, by rank only: the Api never sends distances or scores (Brief #18). */
export interface ExplorationItem {
  readonly ticker: string;
  readonly name: string;
  readonly rank: number;
  readonly role: ExplorationRole;
  /** Plain text: render with interpolation only, never as HTML. */
  readonly match: { readonly section: SectionKind; readonly excerpt: string };
}

interface ExplorationResult {
  readonly items: readonly ExplorationItem[];
  readonly excludedWithoutCurrentEmbeddings: number;
  readonly model: string | null;
  readonly chunkingPolicyVersion: number;
  readonly riskTopicsVersion: number;
  readonly attribution: string;
  readonly disclaimer: string;
}

export interface SimilarFunds extends ExplorationResult {
  readonly source: {
    readonly ticker: string;
    readonly name: string;
    readonly role: ExplorationRole;
  };
  /** False when the source fund's own prospectus analysis is not current (then no items). */
  readonly sourceHasCurrentEmbeddings: boolean;
}

export interface RiskTopicMatches extends ExplorationResult {
  readonly topic: string;
}

export interface RiskTopicList {
  readonly version: number;
  readonly codes: readonly string[];
}

/** Exploration only: never changes the recommendation, computed live (ADR-0009). */
@Injectable({ providedIn: 'root' })
export class ExplorationApi {
  private readonly http = inject(HttpClient);
  private readonly base = inject(API_BASE);

  private url(assessmentId: string, path: string) {
    return `${this.base}/assessments/${encodeURIComponent(assessmentId)}/recommendation/${path}`;
  }

  /** `GET /risk-topics`: codes in list order. Call from an injection context. */
  riskTopics() {
    return httpResource<RiskTopicList>(() => `${this.base}/risk-topics`);
  }

  similar(assessmentId: string, ticker: string): Promise<SimilarFunds> {
    return firstValueFrom(
      this.http.get<SimilarFunds>(this.url(assessmentId, `similar/${encodeURIComponent(ticker)}`)),
    );
  }

  topic(assessmentId: string, code: string): Promise<RiskTopicMatches> {
    return firstValueFrom(
      this.http.get<RiskTopicMatches>(this.url(assessmentId, `topics/${encodeURIComponent(code)}`)),
    );
  }
}

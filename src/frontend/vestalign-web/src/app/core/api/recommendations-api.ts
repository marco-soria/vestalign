import { HttpClient, httpResource } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE } from './api-base';
import { AssetClass, HorizonClass, Vehicle } from './catalog-api';
import { SectionKind } from './prospectus-api';
import { ProfileLevel } from './suitability-types';

/** 404 on `GET …/recommendation` before one was created (or for another user's assessment). */
export const RECOMMENDATION_NOT_FOUND = 'Recommendation.NotFound';

/** A reason code with its parameters as invariant-culture strings (VA-D-226); texts live in `core/recommendations`. */
export interface Reason {
  readonly code: string;
  readonly parameters: Readonly<Record<string, string>>;
}

export interface InstrumentSnapshot {
  readonly ticker: string;
  readonly name: string;
  readonly vehicle: Vehicle;
  readonly assetClass: AssetClass;
  readonly vanguardCategory: string;
  readonly riskLevel: number;
  readonly expenseRatioPercent: number;
  readonly expenseRatioAsOf: string;
  readonly horizonClass: HorizonClass;
  readonly minimumHorizonYears: number | null;
  readonly equitySharePercent: number | null;
  readonly targetYear: number | null;
}

export interface CitationDocument {
  readonly id: string;
  readonly hashPrefix: string;
  readonly ingestedAt: string;
  readonly pageCount: number;
  /** The fetched URL, or `Uploaded`. */
  readonly source: string;
}

export interface Citation {
  readonly section: SectionKind;
  /** `Citation.Included`, `Citation.ProspectusNotIngested` or `Citation.SectionMissing`. */
  readonly status: string;
  /** Plain text: render with interpolation only, never as HTML. */
  readonly excerpt: string | null;
  readonly truncated: boolean;
  readonly document: CitationDocument | null;
  readonly summaryProspectusUrl: string;
}

export interface RankedInstrument {
  readonly instrument: InstrumentSnapshot;
  readonly reasons: readonly Reason[];
  /** Null in recommendations created before citations (`Notice.CitationsUnavailable`). */
  readonly citations: readonly Citation[] | null;
}

export interface InstrumentOutcome {
  readonly ticker: string;
  readonly eligible: boolean;
  readonly reasons: readonly Reason[];
}

/**
 * The server-written summary (ADR-0002's one exception), rendered from the stored facts with `templateVersion`.
 * Plain text: bind it with interpolation only. `context` is the optional paragraph written offline by a model and
 * reviewed (ADR-0010); null when the catalog has no entry for the recommendation.
 */
export interface Narrative {
  readonly templateVersion: number;
  readonly paragraphs: readonly string[];
  readonly context: NarrativeContext | null;
}

/** A precomputed context paragraph and its provenance; `reviewedOn` is `yyyy-MM-dd`. */
export interface NarrativeContext {
  readonly text: string;
  readonly model: string;
  readonly catalogVersion: number;
  readonly reviewedOn: string;
}

/** An immutable recommendation snapshot: codes and numbers, plus the template `narrative` (ADR-0002). */
export interface Recommendation {
  readonly id: string;
  readonly assessmentId: string;
  readonly createdAt: string;
  readonly profile: {
    readonly level: ProfileLevel;
    readonly horizonBand: string;
    readonly maxInstrumentRisk: number;
    readonly targetEquityShare: number;
  };
  readonly evaluationYear: number;
  readonly policyVersions: { readonly suitability: number; readonly catalog: number };
  readonly citationPolicyVersion: number | null;
  readonly catalogSnapshotDate: string;
  readonly primary: RankedInstrument | null;
  readonly shortlist: readonly RankedInstrument[];
  readonly notices: readonly string[];
  readonly counts: {
    readonly evaluated: number;
    readonly eligible: number;
    readonly inactiveSkipped: number;
  };
  readonly outcomes: readonly InstrumentOutcome[];
  readonly attribution: string;
  readonly disclaimer: string;
  readonly narrative: Narrative;
}

@Injectable({ providedIn: 'root' })
export class RecommendationsApi {
  private readonly http = inject(HttpClient);
  private readonly base = `${inject(API_BASE)}/assessments`;

  private url(assessmentId: string) {
    return `${this.base}/${encodeURIComponent(assessmentId)}/recommendation`;
  }

  /** `POST`: 201 on creation, 200 with the existing one afterwards; 404 for a missing or foreign assessment. */
  create(assessmentId: string): Promise<Recommendation> {
    return firstValueFrom(this.http.post<Recommendation>(this.url(assessmentId), null));
  }

  /** `GET`: 404 `Recommendation.NotFound` until one is created. Call from an injection context. */
  recommendation(assessmentId: () => string | undefined) {
    return httpResource<Recommendation>(() => {
      const id = assessmentId();
      return id ? this.url(id) : undefined;
    });
  }
}

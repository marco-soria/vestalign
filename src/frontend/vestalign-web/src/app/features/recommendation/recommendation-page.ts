import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatAnchor } from '@angular/material/button';
import {
  MatExpansionPanel,
  MatExpansionPanelHeader,
  MatExpansionPanelTitle,
} from '@angular/material/expansion';
import { MatSort, MatSortHeader, Sort } from '@angular/material/sort';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { map } from 'rxjs';
import { RecommendationsApi } from '../../core/api/recommendations-api';
import { ApiError } from '../../core/http/api-error';
import { errorMessage } from '../../core/http/problem-details.interceptor';
import { horizonBandLabel, recommendationText } from '../../core/recommendations/reason-text';
import { levelName } from '../../core/suitability/reason-text';
import { ExploreFurther } from './explore-further';
import { InstrumentCard } from './instrument-card';
import { SeeMatchingFunds } from './see-matching-funds';
import { SimilarFunds } from './similar-funds';

/**
 * The recommendation of one assessment as the Api ranked it (ADR-0002): notices, the primary pick, the shortlist in
 * Api order, and why every other evaluated fund was not listed. `GET` only; on 404 the user asks for one explicitly.
 */
@Component({
  selector: 'app-recommendation-page',
  imports: [
    DatePipe,
    RouterLink,
    MatAnchor,
    MatExpansionPanel,
    MatExpansionPanelHeader,
    MatExpansionPanelTitle,
    MatSort,
    MatSortHeader,
    InstrumentCard,
    SeeMatchingFunds,
    SimilarFunds,
    ExploreFurther,
  ],
  templateUrl: './recommendation-page.html',
  styleUrl: './recommendation-page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export default class RecommendationPage {
  protected readonly id = toSignal(
    inject(ActivatedRoute).paramMap.pipe(map((p) => p.get('id') ?? undefined)),
  );

  protected readonly recommendation = inject(RecommendationsApi).recommendation(this.id);

  protected readonly notFound = computed(() => {
    const error = this.recommendation.error();
    return error instanceof ApiError && error.status === 404;
  });

  protected readonly versions = computed(() => {
    if (!this.recommendation.hasValue()) {
      return '';
    }
    const { policyVersions: v, citationPolicyVersion: citations } = this.recommendation.value();
    const text = `policies: suitability ${v.suitability}, catalog ${v.catalog}`;
    return citations === null ? text : `${text}, citations ${citations}`;
  });

  /** Display order of the why-not table only; the Api sends outcomes by ticker. */
  protected readonly tickerDescending = signal(false);

  /** Every evaluated fund that is neither the primary pick nor on the shortlist. */
  protected readonly others = computed(() => {
    if (!this.recommendation.hasValue()) {
      return [];
    }
    const r = this.recommendation.value();
    const listed = new Set([
      ...(r.primary ? [r.primary.instrument.ticker] : []),
      ...r.shortlist.map((s) => s.instrument.ticker),
    ]);
    const rows = r.outcomes.filter((o) => !listed.has(o.ticker));
    return this.tickerDescending() ? [...rows].reverse() : rows;
  });

  protected readonly levelName = levelName;
  protected readonly horizonBandLabel = horizonBandLabel;
  protected readonly text = recommendationText;
  protected readonly errorMessage = errorMessage;

  protected changeSort(sort: Sort): void {
    this.tickerDescending.set(sort.direction === 'desc');
  }
}

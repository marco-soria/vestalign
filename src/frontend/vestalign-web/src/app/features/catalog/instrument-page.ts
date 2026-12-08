import { DatePipe, DecimalPipe, Location } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatAnchor } from '@angular/material/button';
import { ActivatedRoute, Router, RouterLink, UrlTree } from '@angular/router';
import { map } from 'rxjs';
import { CatalogApi } from '../../core/api/catalog-api';
import { MeApi } from '../../core/api/me-api';
import { NOT_INGESTED, ProspectusApi } from '../../core/api/prospectus-api';
import {
  assetClassLabel,
  horizonClassLabel,
  managementStyleLabel,
  riskText,
  sectionLabel,
  vehicleLabel,
  warningText,
} from '../../core/catalog/labels';
import { ApiError } from '../../core/http/api-error';
import { errorMessage } from '../../core/http/problem-details.interceptor';
import { InstrumentAdminPanel } from './instrument-admin-panel';

/** One instrument with every attribute and its prospectus status, as the Api returns them. */
@Component({
  selector: 'app-instrument-page',
  imports: [DatePipe, DecimalPipe, RouterLink, MatAnchor, InstrumentAdminPanel],
  templateUrl: './instrument-page.html',
  styleUrl: './instrument-page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export default class InstrumentPage {
  protected readonly ticker = toSignal(
    inject(ActivatedRoute).paramMap.pipe(map((p) => p.get('ticker') ?? undefined)),
  );

  /** The catalog list the user came from, with its filters, sort and page (VA-R-029); `/catalog` otherwise. */
  protected readonly backLink = catalogBackLink(inject(Router), inject(Location).getState());

  protected readonly instrument = inject(CatalogApi).instrument(this.ticker);
  protected readonly prospectus = inject(ProspectusApi).prospectus(this.ticker);
  private readonly me = inject(MeApi);
  protected readonly isCatalogAdmin = computed(() => this.me.current()?.isCatalogAdmin === true);

  /** The instrument's version for `If-Match`, from the `ETag` header of the detail response. */
  protected readonly etag = computed(() =>
    this.instrument.hasValue() ? (this.instrument.headers()?.get('ETag') ?? null) : null,
  );

  protected readonly notFound = computed(() => {
    const error = this.instrument.error();
    return error instanceof ApiError && error.status === 404;
  });

  protected readonly notIngested = computed(() => {
    const error = this.prospectus.error();
    return error instanceof ApiError && error.code === NOT_INGESTED;
  });

  protected readonly assetClassLabel = assetClassLabel;
  protected readonly vehicleLabel = vehicleLabel;
  protected readonly managementStyleLabel = managementStyleLabel;
  protected readonly horizonClassLabel = horizonClassLabel;
  protected readonly sectionLabel = sectionLabel;
  protected readonly warningText = warningText;
  protected readonly riskText = riskText;
  protected readonly errorMessage = errorMessage;

  /** After an admin action: the state, the ETag and the prospectus status come from the Api again. */
  protected reload(): void {
    this.instrument.reload();
    this.prospectus.reload();
  }
}

/** Only a catalog list URL from the navigation state is followed; anything else falls back to `/catalog`. */
function catalogBackLink(router: Router, state: unknown): UrlTree {
  const url =
    typeof state === 'object' && state !== null && 'catalogUrl' in state ? state.catalogUrl : null;
  return router.parseUrl(
    typeof url === 'string' && /^\/catalog(\?|$)/.test(url) ? url : '/catalog',
  );
}

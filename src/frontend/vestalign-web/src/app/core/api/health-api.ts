import { httpResource } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { RUNTIME_CONFIG } from '../config/runtime-config';

export const ALIVE_TIMEOUT_MS = 5000;

/** The Api's liveness probe (contract row 4). Not under `/api/v1`: the dev proxy and nginx forward `/alive` as is. */
@Injectable({ providedIn: 'root' })
export class HealthApi {
  private readonly origin = inject(RUNTIME_CONFIG).apiBaseUrl;

  /** `GET /alive` (plain text). Call from an injection context, for example a component field initializer. */
  alive() {
    // A stopped Api can leave the connection open with no answer (Aspire's proxy does): give up and report an error.
    return httpResource.text(() => ({ url: `${this.origin}/alive`, timeout: ALIVE_TIMEOUT_MS }));
  }
}

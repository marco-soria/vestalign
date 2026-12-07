import { HttpClient, HttpHeaders } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE } from './api-base';
import { ProspectusWarning, SectionKind } from './prospectus-api';

/** 412 on activate/deactivate: the instrument changed since its ETag was read. */
export const VERSION_MISMATCH = 'Instrument.VersionMismatch';

/** The client-side size check of an upload; the server stays authoritative (413 `Prospectus.FileTooLarge`). */
export const MAX_UPLOAD_BYTES = 10 * 1024 * 1024;

export type IngestionStatus = 'Created' | 'Unchanged' | 'Reinstated';

export interface IngestionResult {
  readonly ticker: string;
  readonly documentId: string;
  readonly hashPrefix: string;
  readonly pageCount: number;
  readonly sectionsFound: readonly SectionKind[];
  readonly missingKinds: readonly SectionKind[];
  readonly warnings: readonly ProspectusWarning[];
  readonly status: IngestionStatus;
}

/** Catalog-admin actions (`CatalogAdmin` policy); a non-admin gets 403. */
@Injectable({ providedIn: 'root' })
export class AdminCatalogApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE)}/admin/instruments`;

  /** `POST …/activate` with `If-Match`; resolves to the new ETag. 412 when stale, 428 without an ETag. */
  activate(ticker: string, etag: string): Promise<string | null> {
    return this.changeState(ticker, 'activate', etag);
  }

  /** `POST …/deactivate` with `If-Match`; resolves to the new ETag. 412 when stale, 428 without an ETag. */
  deactivate(ticker: string, etag: string): Promise<string | null> {
    return this.changeState(ticker, 'deactivate', etag);
  }

  /** `POST …/prospectus/fetch`: the server fetches the instrument's own URL; the request names none (ADR-0007). */
  fetchProspectus(ticker: string): Promise<IngestionResult> {
    return firstValueFrom(
      this.http.post<IngestionResult>(`${this.prospectusUrl(ticker)}/fetch`, null),
    );
  }

  /** `POST …/prospectus` with the PDF in the form field `file`. */
  uploadProspectus(ticker: string, file: File): Promise<IngestionResult> {
    const form = new FormData();
    form.append('file', file, file.name);
    return firstValueFrom(this.http.post<IngestionResult>(this.prospectusUrl(ticker), form));
  }

  private async changeState(ticker: string, action: string, etag: string): Promise<string | null> {
    const response = await firstValueFrom(
      this.http.post(`${this.url}/${encodeURIComponent(ticker)}/${action}`, null, {
        headers: new HttpHeaders({ 'If-Match': etag }),
        observe: 'response',
      }),
    );
    return response.headers.get('ETag');
  }

  private prospectusUrl(ticker: string): string {
    return `${this.url}/${encodeURIComponent(ticker)}/prospectus`;
  }
}

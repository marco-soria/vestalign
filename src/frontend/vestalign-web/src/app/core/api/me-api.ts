import { HttpClient } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../http/api-error';
import { API_BASE } from './api-base';

/** `GET`/`POST`/`DELETE /api/v1/me`: no name or email, which VestAlign never stores. */
export interface Me {
  readonly userId: string;
  readonly isCatalogAdmin: boolean;
  readonly createdAt: string;
}

export const NOT_PROVISIONED = 'User.NotProvisioned';

/** The signed-in user, provisioned on first sign-in and cached for the session. */
@Injectable({ providedIn: 'root' })
export class MeApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE)}/me`;
  private readonly cached = signal<Me | null>(null);

  /** The provisioned user of this session, or null before `provision` or after sign-out. */
  readonly current = this.cached.asReadonly();

  /** `GET /api/v1/me`; on `User.NotProvisioned`, `POST /api/v1/me` (idempotent). Cached after the first success. */
  async provision(): Promise<Me> {
    const cached = this.cached();
    if (cached !== null) {
      return cached;
    }
    let me: Me;
    try {
      me = await firstValueFrom(this.http.get<Me>(this.url));
    } catch (error: unknown) {
      if (!(error instanceof ApiError && error.code === NOT_PROVISIONED)) {
        throw error;
      }
      me = await firstValueFrom(this.http.post<Me>(this.url, null));
    }
    this.cached.set(me);
    return me;
  }

  /** `DELETE /api/v1/me`: the user's answers, risk profiles and recommendations; idempotent. Clears the cache. */
  async deleteMine(): Promise<void> {
    await firstValueFrom(this.http.delete<void>(this.url));
    this.cached.set(null);
  }

  clear(): void {
    this.cached.set(null);
  }
}

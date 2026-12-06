import { inject } from '@angular/core';
import { CanActivateFn, Router, RouterStateSnapshot, UrlTree } from '@angular/router';
import { MeApi } from '../api/me-api';
import { ApiError } from '../http/api-error';
import { AuthService } from './auth.service';
import { HOME_URL, safeReturnUrl } from './return-url';

/**
 * Needs a session; an expired one is renewed silently first (Entra), otherwise the user signs in again and comes back
 * to the page they asked for (FinGuard D-390).
 */
export const authGuard: CanActivateFn = (_route, state) => requireSession(state);

/** Injects synchronously (before any await), so callers can await it inside their own guard. */
async function requireSession(state: RouterStateSnapshot | undefined): Promise<true | UrlTree> {
  const router = inject(Router);
  if (await inject(AuthService).ensureSession()) {
    return true;
  }
  const returnUrl = safeReturnUrl(state?.url);
  return router.createUrlTree(
    ['/login'],
    returnUrl === HOME_URL ? {} : { queryParams: { returnUrl } },
  );
}

/**
 * Makes sure a signed-in user exists in the Api before the page renders (`GET /api/v1/me`, and `POST` on
 * `User.NotProvisioned`); the result is cached for the session, so this runs once. Signed-out visitors pass: the
 * pages under it are public. A 401 goes to `/login` (the interceptor signs out); any other failure to `/error`.
 */
export const provisionedGuard: CanActivateFn = async () => {
  const router = inject(Router);
  const me = inject(MeApi);
  if (!(await inject(AuthService).ensureSession())) {
    return true;
  }
  try {
    await me.provision();
    return true;
  } catch (error: unknown) {
    return router.parseUrl(error instanceof ApiError && error.status === 401 ? '/login' : '/error');
  }
};

/** `/login` never renders for a signed-in session: it goes to the return URL, or home (FinGuard D-390). */
export const guestGuard: CanActivateFn = async (route) => {
  const router = inject(Router);
  if (!(await inject(AuthService).ensureSession())) {
    return true;
  }
  return router.parseUrl(safeReturnUrl(route.queryParamMap.get('returnUrl')));
};

import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  convertToParamMap,
  provideRouter,
  Router,
  RouterStateSnapshot,
  UrlTree,
} from '@angular/router';
import { MeApi, NOT_PROVISIONED } from '../api/me-api';
import { authInterceptor } from '../http/auth.interceptor';
import { problemDetailsInterceptor } from '../http/problem-details.interceptor';
import { AuthProvider } from './auth-provider';
import { authGuard, guestGuard, provisionedGuard } from './auth.guard';
import { AuthService } from './auth.service';
import { FakeAuthProvider } from './fake-auth-provider';

describe('authGuard', () => {
  let provider: FakeAuthProvider;

  beforeEach(() => {
    provider = new FakeAuthProvider();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthProvider, useValue: provider }],
    });
  });

  const run = () =>
    TestBed.runInInjectionContext(() =>
      authGuard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot),
    );

  it('redirects to /login when signed out', async () => {
    const result = await run();

    expect(result).toBeInstanceOf(UrlTree);
    expect(String(result)).toBe('/login');
  });

  it('keeps the requested page as returnUrl when signed out', async () => {
    const result = await TestBed.runInInjectionContext(() =>
      authGuard({} as ActivatedRouteSnapshot, { url: '/submissions/42' } as RouterStateSnapshot),
    );

    expect(String(result)).toBe('/login?returnUrl=%2Fsubmissions%2F42');
  });

  it('allows navigation when signed in', async () => {
    provider.stored = { accessToken: 't', expiresAt: '2999-01-01T00:00:00Z' };

    expect(await run()).toBe(true);
  });

  it('renews an expired session silently and allows navigation', async () => {
    provider.stored = { accessToken: 'old', expiresAt: '2000-01-01T00:00:00Z' };
    provider.refreshed = { accessToken: 'new', expiresAt: '2999-01-01T00:00:00Z' };

    expect(await run()).toBe(true);
    expect(TestBed.inject(AuthService).accessToken()).toBe('new');
  });

  it('redirects to /login when an expired session cannot be renewed', async () => {
    provider.stored = { accessToken: 'old', expiresAt: '2000-01-01T00:00:00Z' };

    const result = await run();

    expect(String(result)).toBe('/login');
    expect(TestBed.inject(AuthService).isAuthenticated()).toBe(false);
  });
});

describe('guestGuard', () => {
  let provider: FakeAuthProvider;

  beforeEach(() => {
    provider = new FakeAuthProvider();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthProvider, useValue: provider }],
    });
  });

  const signedIn = { accessToken: 't', expiresAt: '2999-01-01T00:00:00Z' };

  const run = (returnUrl?: string) =>
    TestBed.runInInjectionContext(() =>
      guestGuard(
        {
          queryParamMap: convertToParamMap(returnUrl ? { returnUrl } : {}),
        } as ActivatedRouteSnapshot,
        {} as RouterStateSnapshot,
      ),
    );

  it('shows the sign-in page when signed out', async () => {
    expect(await run('/submissions/42')).toBe(true);
  });

  it('sends a signed-in session home', async () => {
    provider.stored = signedIn;

    expect(String(await run())).toBe('/');
  });

  it('sends a signed-in session to the returnUrl', async () => {
    provider.stored = signedIn;

    expect(String(await run('/submissions/42'))).toBe('/submissions/42');
  });

  it('sends a signed-in session home when the returnUrl leaves the app', async () => {
    provider.stored = signedIn;

    expect(String(await run('https://evil.example/'))).toBe('/');
  });

  it('renews an expired session silently, then leaves the sign-in page', async () => {
    provider.stored = { accessToken: 'old', expiresAt: '2000-01-01T00:00:00Z' };
    provider.refreshed = signedIn;

    expect(String(await run())).toBe('/');
  });
});

describe('provisionedGuard', () => {
  const me = {
    userId: '0197a1b2-0000-7000-8000-000000000001',
    isCatalogAdmin: false,
    createdAt: '2026-12-06T10:00:00Z',
  };
  let provider: FakeAuthProvider;
  let backend: HttpTestingController;

  beforeEach(() => {
    provider = new FakeAuthProvider();
    provider.stored = { accessToken: 't', expiresAt: '2999-01-01T00:00:00Z' };
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthProvider, useValue: provider },
        provideHttpClient(withInterceptors([authInterceptor, problemDetailsInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    backend = TestBed.inject(HttpTestingController);
    vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
  });

  afterEach(() => backend.verify());

  const run = () =>
    TestBed.runInInjectionContext(() =>
      provisionedGuard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot),
    ) as Promise<boolean | UrlTree>;

  // Lets the guard reach its next HTTP call.
  const settle = () => new Promise((resolve) => setTimeout(resolve));

  it('lets a signed-out visitor through without calling the Api', async () => {
    provider.stored = null;

    expect(await run()).toBe(true);
  });

  it('caches an existing user and calls the Api once per session', async () => {
    const first = run();
    await settle();
    backend.expectOne({ method: 'GET', url: '/api/v1/me' }).flush(me);

    expect(await first).toBe(true);
    expect(await run()).toBe(true);
    expect(TestBed.inject(MeApi).current()).toEqual(me);
  });

  it('provisions a new user with POST after User.NotProvisioned', async () => {
    const result = run();
    await settle();
    backend
      .expectOne({ method: 'GET', url: '/api/v1/me' })
      .flush(
        { title: 'Resource not found', status: 404, code: NOT_PROVISIONED },
        { status: 404, statusText: 'Not Found' },
      );
    await settle();
    backend
      .expectOne({ method: 'POST', url: '/api/v1/me' })
      .flush(me, { status: 201, statusText: 'Created' });

    expect(await result).toBe(true);
    expect(TestBed.inject(MeApi).current()).toEqual(me);
  });

  it('sends the user to the error page when the Api fails', async () => {
    const result = run();
    await settle();
    backend.expectOne('/api/v1/me').flush(null, { status: 500, statusText: 'Server Error' });

    expect(String(await result)).toBe('/error');
    expect(TestBed.inject(MeApi).current()).toBeNull();
  });

  it('sends the user to sign in again on a 401', async () => {
    const result = run();
    await settle();
    backend.expectOne('/api/v1/me').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(String(await result)).toBe('/login');
    expect(TestBed.inject(AuthService).isAuthenticated()).toBe(false);
  });

  it('forgets the cached user on sign-out', async () => {
    const first = run();
    await settle();
    backend.expectOne('/api/v1/me').flush(me);
    await first;

    TestBed.inject(AuthService).signOut();

    expect(TestBed.inject(MeApi).current()).toBeNull();
  });
});

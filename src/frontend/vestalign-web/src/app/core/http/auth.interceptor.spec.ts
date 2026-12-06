import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthProvider } from '../auth/auth-provider';
import { AuthService } from '../auth/auth.service';
import { FakeAuthProvider } from '../auth/fake-auth-provider';
import { RUNTIME_CONFIG } from '../config/runtime-config';
import { ApiError } from './api-error';
import { authInterceptor } from './auth.interceptor';
import { problemDetailsInterceptor } from './problem-details.interceptor';

describe('authInterceptor', () => {
  let provider: FakeAuthProvider;
  let http: HttpClient;
  let backend: HttpTestingController;

  beforeEach(() => {
    provider = new FakeAuthProvider();
    provider.stored = { accessToken: 'secret-token', expiresAt: '2999-01-01T00:00:00Z' };
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthProvider, useValue: provider },
        // Same order as app.config.ts.
        provideHttpClient(withInterceptors([authInterceptor, problemDetailsInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
  });

  afterEach(() => backend.verify());

  it('adds the bearer token to /api/ calls', () => {
    http.get('/api/v1/me').subscribe();

    const request = backend.expectOne('/api/v1/me');
    expect(request.request.headers.get('Authorization')).toBe('Bearer secret-token');
    request.flush({});
  });

  it.each(['/dev/token', '/health', '/alive', 'https://example.com/api/v1/me', '/apix/other'])(
    'does not add the token to %s',
    (url) => {
      http.get(url).subscribe();

      const request = backend.expectOne(url);
      expect(request.request.headers.has('Authorization')).toBe(false);
      request.flush({});
    },
  );

  it('signs out on a 401 from /api/', async () => {
    const auth = TestBed.inject(AuthService);
    const call = firstValueFrom(http.get('/api/v1/me'));

    backend.expectOne('/api/v1/me').flush(null, { status: 401, statusText: 'Unauthorized' });

    await expect(call).rejects.toBeInstanceOf(ApiError);
    expect(auth.isAuthenticated()).toBe(false);
    expect(provider.signOutCalls).toBe(1);
  });

  it('keeps the session on other errors', async () => {
    const auth = TestBed.inject(AuthService);
    const call = firstValueFrom(http.get('/api/v1/me'));

    backend.expectOne('/api/v1/me').flush(null, { status: 403, statusText: 'Forbidden' });

    await expect(call).rejects.toBeInstanceOf(ApiError);
    expect(auth.isAuthenticated()).toBe(true);
  });
});

describe('authInterceptor with an Api on another origin', () => {
  const apiOrigin = 'https://api.vestalign.example';
  let http: HttpClient;
  let backend: HttpTestingController;

  beforeEach(() => {
    const provider = new FakeAuthProvider();
    provider.stored = { accessToken: 'secret-token', expiresAt: '2999-01-01T00:00:00Z' };
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthProvider, useValue: provider },
        { provide: RUNTIME_CONFIG, useValue: { apiBaseUrl: apiOrigin, auth: { mode: 'dev' } } },
        provideHttpClient(withInterceptors([authInterceptor, problemDetailsInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('adds the bearer token to calls under the Api origin', () => {
    http.get(`${apiOrigin}/api/v1/me`).subscribe();

    const request = backend.expectOne(`${apiOrigin}/api/v1/me`);
    expect(request.request.headers.get('Authorization')).toBe('Bearer secret-token');
    request.flush({});
  });

  it.each([
    'https://vestalignid.ciamlogin.com/tenant/oauth2/v2.0/token',
    'https://api.vestalign.example.evil.test/api/v1/me',
    'https://evil.test/api/v1/me',
    'http://api.vestalign.example/api/v1/me',
    '/api/v1/me',
  ])('does not add the token to %s', (url) => {
    http.get(url).subscribe();

    const request = backend.expectOne(url);
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush({});
  });
});

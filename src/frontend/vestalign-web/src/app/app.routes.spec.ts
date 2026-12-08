import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from './app.routes';
import { AuthProvider } from './core/auth/auth-provider';
import { FakeAuthProvider } from './core/auth/fake-auth-provider';
import { RUNTIME_CONFIG } from './core/config/runtime-config';

describe('app routes', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: RUNTIME_CONFIG, useValue: { apiBaseUrl: '', auth: { mode: 'dev' } } },
        { provide: AuthProvider, useValue: new FakeAuthProvider() },
      ],
    });
  });

  it('renders the home page at the root URL', async () => {
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/');

    expect(harness.routeNativeElement?.querySelector('h1')?.textContent).toBe(
      'Find investments that match your risk profile',
    );
  });

  it('renders the methodology page for a signed-out visitor', async () => {
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/methodology');

    expect(TestBed.inject(Router).url).toBe('/methodology');
    expect(harness.routeNativeElement?.querySelector('h1')?.textContent).toBe(
      'How VestAlign computes a risk profile',
    );
  });

  it('redirects an unknown URL to the root URL', async () => {
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/does-not-exist');

    expect(TestBed.inject(Router).url).toBe('/');
  });

  it.each([
    '/assessment',
    '/assessments',
    '/assessments/0193a0b0-0000-7000-8000-000000000003',
    '/assessments/0193a0b0-0000-7000-8000-000000000003/recommendation',
    '/catalog',
    '/catalog/VTI',
    '/account/data',
  ])('sends a signed-out visitor of %s to sign-in with a returnUrl', async (url) => {
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl(url);

    expect(TestBed.inject(Router).url).toBe(`/login?returnUrl=${encodeURIComponent(url)}`);
  });
});

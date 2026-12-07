import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { App } from './app';
import { MeApi } from './core/api/me-api';
import { AuthProvider } from './core/auth/auth-provider';
import { FakeAuthProvider } from './core/auth/fake-auth-provider';
import { registerThemeIcons } from './core/theme/theme-icons';
import { ThemeService } from './core/theme/theme.service';

/** Stands in for the lazy login page: signing out navigates to /login. */
@Component({ template: '' })
class LoginStub {}

describe('App', () => {
  let provider: FakeAuthProvider;

  beforeEach(() => {
    localStorage.clear();
    provider = new FakeAuthProvider();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'login', component: LoginStub }]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: AuthProvider, useValue: provider },
      ],
    });
    TestBed.runInInjectionContext(registerThemeIcons);
  });

  afterEach(() => (document.documentElement.style.colorScheme = ''));

  const render = () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    return fixture;
  };

  it('renders the brand name, the disclaimer, the outlet and the footer', () => {
    const element = render().nativeElement as HTMLElement;

    expect(element.querySelector('header a')?.textContent?.trim()).toBe('VestAlign');
    expect(element.querySelector('header svg')?.getAttribute('aria-hidden')).toBe('true');
    expect(element.querySelector('[role="note"]')).not.toBeNull();
    expect(element.querySelector('main router-outlet')).not.toBeNull();
    expect(element.querySelector('footer')).not.toBeNull();
  });

  it('shows the icon and label of the theme a click switches to', () => {
    const fixture = render();
    const button = (fixture.nativeElement as HTMLElement).querySelector(
      'header button[aria-label]',
    )!;
    const icon = () => button.querySelector('mat-icon')?.getAttribute('data-mat-icon-name');
    expect(button.getAttribute('aria-label')).toBe('Switch to dark theme');
    expect(icon()).toBe('dark_mode');

    (button as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(TestBed.inject(ThemeService).effective()).toBe('dark');
    expect(button.getAttribute('aria-label')).toBe('Switch to light theme');
    expect(icon()).toBe('light_mode');
  });

  const header = (fixture: ReturnType<typeof render>) =>
    (fixture.nativeElement as HTMLElement).querySelector('header')!;

  /** Signs in through the fake provider and caches the Api's answer, as provisionedGuard would. */
  async function signInAs(isCatalogAdmin: boolean): Promise<void> {
    provider.stored = { accessToken: 't', expiresAt: '2999-01-01T00:00:00Z' };
    const me = TestBed.inject(MeApi);
    vi.spyOn(me, 'current').mockReturnValue({
      userId: '0197a1b2-0000-7000-8000-000000000001',
      isCatalogAdmin,
      createdAt: '2026-12-06T10:00:00Z',
    });
  }

  it('offers Sign in and no badge when signed out', () => {
    const element = header(render());

    expect(element.querySelector('a[href="/login"]')?.textContent?.trim()).toBe('Sign in');
    expect(element.textContent).not.toContain('Sign out');
    expect(element.textContent).not.toContain('Catalog admin');
    expect(element.textContent).not.toContain('My assessments');
    expect(element.querySelector('a[href="/catalog"]')).toBeNull();
  });

  it('links to the Catalog when signed in', async () => {
    await signInAs(false);
    const element = header(render());

    expect(element.querySelector('a[href="/catalog"]')?.textContent?.trim()).toBe('Catalog');
  });

  it('links to My assessments when signed in', async () => {
    await signInAs(false);
    const element = header(render());

    expect(element.querySelector('a[href="/assessments"]')?.textContent?.trim()).toBe(
      'My assessments',
    );
  });

  it('offers Sign out without a badge for an investor', async () => {
    await signInAs(false);
    const element = header(render());

    expect(element.textContent).toContain('Sign out');
    expect(element.textContent).not.toContain('Catalog admin');
  });

  it('shows the Catalog admin badge for an admin', async () => {
    await signInAs(true);
    const element = header(render());

    expect(element.textContent).toContain('Catalog admin');
  });

  it('signs out from the header', async () => {
    await signInAs(false);
    const fixture = render();
    const signOut = Array.from(header(fixture).querySelectorAll('button')).find(
      (b) => b.textContent?.trim() === 'Sign out',
    )!;

    signOut.click();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(provider.signOutCalls).toBe(1);
    expect(TestBed.inject(Router).url).toBe('/login');
    expect(header(fixture).textContent).toContain('Sign in');
  });
});

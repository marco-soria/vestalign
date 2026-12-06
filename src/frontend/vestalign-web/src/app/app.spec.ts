import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';
import { registerThemeIcons } from './core/theme/theme-icons';
import { ThemeService } from './core/theme/theme.service';

describe('App', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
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
    const button = (fixture.nativeElement as HTMLElement).querySelector('header button')!;
    const icon = () => button.querySelector('mat-icon')?.getAttribute('data-mat-icon-name');
    expect(button.getAttribute('aria-label')).toBe('Switch to dark theme');
    expect(icon()).toBe('dark_mode');

    (button as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(TestBed.inject(ThemeService).effective()).toBe('dark');
    expect(button.getAttribute('aria-label')).toBe('Switch to light theme');
    expect(icon()).toBe('light_mode');
  });
});

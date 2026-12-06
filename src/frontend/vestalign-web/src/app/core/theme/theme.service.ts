import { DOCUMENT } from '@angular/common';
import { computed, inject, Injectable, signal } from '@angular/core';

export type ThemeMode = 'system' | 'light' | 'dark';

export const THEME_STORAGE_KEY = 'vestalign.theme';

/** The toggle's cycle: system → light → dark → system. */
export const THEME_ORDER: readonly ThemeMode[] = ['system', 'light', 'dark'];

const DARK_QUERY = '(prefers-color-scheme: dark)';

const isThemeMode = (value: unknown): value is ThemeMode =>
  THEME_ORDER.includes(value as ThemeMode);

/**
 * Owns `color-scheme` on <html>. The `--mat-sys-*` and `--va-*` tokens are `light-dark()` values, so this one
 * property switches the whole app. `system` sets `light dark` and the browser follows the operating system live.
 * The choice is stored in `localStorage`; when storage is blocked it lasts for this page only.
 */
@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly document = inject(DOCUMENT);
  private readonly selected = signal<ThemeMode>(this.read());
  private readonly osDark = signal(false);

  /** The user's choice. */
  readonly mode = this.selected.asReadonly();

  /** The theme on screen: the choice, or the operating system's for `system`. */
  readonly effective = computed<'light' | 'dark'>(() => {
    const mode = this.selected();
    return mode === 'system' ? (this.osDark() ? 'dark' : 'light') : mode;
  });

  constructor() {
    const media = this.document.defaultView?.matchMedia?.(DARK_QUERY);
    if (media) {
      this.osDark.set(media.matches);
      media.addEventListener('change', (event) => this.osDark.set(event.matches));
    }
  }

  /** Called once at startup (`provideAppInitializer`), so the stored theme applies before the first render. */
  apply(): void {
    const mode = this.selected();
    this.document.documentElement.style.colorScheme = mode === 'system' ? 'light dark' : mode;
  }

  /** Moves to the next mode in `THEME_ORDER` and stores it. */
  cycle(): void {
    const next = THEME_ORDER[(THEME_ORDER.indexOf(this.selected()) + 1) % THEME_ORDER.length];
    this.selected.set(next);
    this.apply();
    try {
      localStorage.setItem(THEME_STORAGE_KEY, next);
    } catch {
      // Storage blocked (private mode, policy): the choice lasts for this page only.
    }
  }

  private read(): ThemeMode {
    try {
      const stored = localStorage.getItem(THEME_STORAGE_KEY);
      return isThemeMode(stored) ? stored : 'system';
    } catch {
      return 'system';
    }
  }
}

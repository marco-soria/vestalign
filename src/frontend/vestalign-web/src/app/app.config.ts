import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideHttpClient, withFetch } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { routes } from './app.routes';
import { registerThemeIcons } from './core/theme/theme-icons';
import { ThemeService } from './core/theme/theme.service';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    // The stored theme applies before the first render; no inline script in index.html (CSP, Brief #7).
    provideAppInitializer(() => {
      inject(ThemeService).apply();
      registerThemeIcons();
    }),
    provideRouter(routes),
    provideHttpClient(withFetch()),
    // RUNTIME_CONFIG is provided in main.ts after the file is loaded.
  ],
};

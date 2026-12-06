import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { routes } from './app.routes';
import { authInterceptor } from './core/http/auth.interceptor';
import { problemDetailsInterceptor } from './core/http/problem-details.interceptor';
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
    // The bearer token first, so it sees the ApiError the problem-details interceptor maps on the way back.
    provideHttpClient(withFetch(), withInterceptors([authInterceptor, problemDetailsInterceptor])),
    // RUNTIME_CONFIG and the auth provider are provided in main.ts after the file is loaded (provideAuth).
  ],
};

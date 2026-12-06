import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';
import { provideAuth } from './app/core/auth/provide-auth';
import { loadRuntimeConfig } from './app/core/config/runtime-config';
import { renderStartupError } from './app/core/config/startup-error';

// The runtime config is read before bootstrap (contract row 10): an invalid file shows the error page, never a
// partial start. It also picks the auth provider (dev or Entra), so MSAL is downloaded only in Entra mode.
loadRuntimeConfig()
  .then(async (config) =>
    bootstrapApplication(App, {
      ...appConfig,
      providers: [...appConfig.providers, ...(await provideAuth(config))],
    }),
  )
  .catch((err: unknown) => {
    console.error(err);
    renderStartupError(document, err);
  });

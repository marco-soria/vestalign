import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';
import { loadRuntimeConfig, RUNTIME_CONFIG } from './app/core/config/runtime-config';
import { renderStartupError } from './app/core/config/startup-error';

// The runtime config is read before bootstrap (contract row 10): an invalid file shows the error page, never a
// partial start.
loadRuntimeConfig()
  .then((config) =>
    bootstrapApplication(App, {
      ...appConfig,
      providers: [...appConfig.providers, { provide: RUNTIME_CONFIG, useValue: config }],
    }),
  )
  .catch((err: unknown) => {
    console.error(err);
    renderStartupError(document, err);
  });

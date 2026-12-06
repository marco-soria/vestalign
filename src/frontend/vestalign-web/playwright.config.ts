import { defineConfig, devices } from '@playwright/test';

// Runs against a stack started with `pwsh scripts/dev-session.ps1 -StartAspire -DevAuth`; there is no webServer block
// on purpose (FinGuard D-99): Aspire owns the Api, the database and ng serve.
const baseURL = process.env['E2E_BASE_URL'];
if (!baseURL) {
  throw new Error(
    'Start the stack with scripts/dev-session.ps1 -StartAspire -DevAuth and set E2E_BASE_URL to the web endpoint',
  );
}

export default defineConfig({
  testDir: './e2e',
  testMatch: '**/*.e2e.ts',
  // README screenshots run only on request: $env:E2E_SCREENSHOTS = '1'; pnpm e2e --grep '@screenshots'.
  grepInvert: process.env['E2E_SCREENSHOTS'] ? undefined : /@screenshots/,
  // The flows share two development users and one database: one worker keeps "newest first" assertions exact.
  workers: 1,
  retries: 0,
  reporter: 'list',
  use: {
    baseURL,
    trace: 'on-first-retry',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
});

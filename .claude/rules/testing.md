---
paths:
  - "tests/**"
  - "**/*.spec.ts"
---

# Testing rules

## Frontend
- Vitest through `ng test` (`@angular/build:unit-test`); `pnpm test` runs once and exits when `CI` is set.
- Test component behaviour and services through the DOM and their public API; no snapshot tests.
- HTTP through `provideHttpClientTesting` and `HttpTestingController`; `verify()` after each test. Never call the real
  Api from a unit test.
- Query by role, label or text the user sees (`role="note"`, `role="status"`), not by CSS classes.
- Routes are tested with `RouterTestingHarness`.
- E2E (Playwright, Chromium) arrives with the questionnaire (Brief #10).

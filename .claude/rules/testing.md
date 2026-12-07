---
paths:
  - "tests/**"
  - "**/*.spec.ts"
  - "**/*.e2e.ts"
---

# Testing rules

## Backend
- Pyramid: domain unit tests (fast, no I/O) > integration tests through HTTP (real PostgreSQL via Testcontainers) >
  architecture tests > AppHost model tests > a few end-to-end flows.
- Projects: `VestAlign.Domain.UnitTests` (references Domain only), `VestAlign.Application.UnitTests` (use cases with
  hand-written fakes), `VestAlign.Infrastructure.UnitTests` (Infrastructure without a database: PDF extraction, the
  prospectus fetcher with a fake handler, address checks), `VestAlign.Api.IntegrationTests`,
  `VestAlign.ArchitectureTests`, `VestAlign.AppHost.Tests`.
- Name tests `Method_Scenario_ExpectedResult`. Arrange-Act-Assert. One behaviour per test.
- Every slice has at least one integration test through its HTTP endpoint, including an ownership-isolation case
  (user A cannot read or change user B's data).
- Never mock the DbContext and never use an in-memory provider. Integration tests use the shared PostgreSQL container
  (`PostgresFixture`, one per test assembly) and `VestAlignApiFactory`; the image comes from
  `src/backend/Shared/PostgresImage.cs`, the same digest the AppHost runs.
- xUnit v3 with its built-in `Assert`. No FluentAssertions and no mocking library without an ADR.
- Tests never call a real model. Use the deterministic template narrator or a fake.
- Suitability boundary tables and golden personas are mandatory (see `suitability-domain.md`).
- Architecture tests in `tests/VestAlign.ArchitectureTests` encode the layer rules from `AGENTS.md` and must stay
  green. A rule over a set that is empty today uses `WithoutRequiringPositiveResults()`. A new rule is shown failing
  with a temporary violation before it is committed.
- AppHost tests build the model in publish mode and never start resources.
- A bug fix starts with a failing test that reproduces it.

## Frontend
- Vitest through `ng test` (`@angular/build:unit-test`); `pnpm test` runs once and exits when `CI` is set.
- Test component behaviour and services through the DOM and their public API; no snapshot tests.
- HTTP through `provideHttpClientTesting` and `HttpTestingController`; `verify()` after each test. Never call the real
  Api from a unit test.
- Query by role, label or text the user sees (`role="note"`, `role="status"`), not by CSS classes.
- Routes are tested with `RouterTestingHarness`.
- E2E (Playwright, Chromium) arrives with the questionnaire (Brief #10).

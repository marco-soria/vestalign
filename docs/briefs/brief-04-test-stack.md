# Brief #4 — Test stack: unit, integration (Testcontainers), architecture and AppHost tests

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`; Docker Desktop running). Run after #3a merges.
1. `git switch main; git pull --ff-only`. This file is in `docs/briefs/` (committed on the branch).
2. `claude` → `Read docs/briefs/brief-04-test-stack.md and execute it. Present your plan first and wait for my approval.`

| Item | Value |
| --- | --- |
| Branch | `test/test-stack` |
| PR title (exact, becomes the squash commit) | `test: add unit, integration, architecture and AppHost test projects` |
| Phase | 0 Foundations |

---

## Goal
Put the backend test pyramid in place before any business code: four test projects that build, run in CI and encode
the Clean Architecture rules, plus integration tests for what exists today (health, API docs). Remove the temporary
CI guard from Brief #2 so a missing test project fails CI.

## Context
- Binding: `AGENTS.md`, ADR-0001, ADR-0004, `docs/decisions.md` (newest first; the Brief #2 delta records the
  temporary `hashFiles('tests/**/*.csproj')` guard on `dotnet test`).
- Reference: FinGuard `tests/` (`Directory.Build.props`, `FinGuard.Api.IntegrationTests` fixture,
  `FinGuard.ArchitectureTests`, `FinGuard.AppHost.Tests`) and `.claude/rules/testing.md`, in `$env:TEMP\finguard-ref`
  (refresh with `git pull --ff-only`).
- Packages already in CPM (Brief #1): `xunit.v3`, `Microsoft.AspNetCore.Mvc.Testing`,
  `Microsoft.Extensions.TimeProvider.Testing`, `Testcontainers.PostgreSql`, `TngTech.ArchUnitNET`,
  `Aspire.Hosting.Testing`. Microsoft.Testing.Platform is the runner (`global.json`).
- VestAlign keeps two unit projects (baseline section 2) instead of FinGuard's single one, so Domain tests can never
  reference Application or Infrastructure.

## Environment rules
Same as previous briefs: never push, versions only from CPM (add with the script and a comment), `-Snapshot` first,
`-Stop` last.

## Preflight
```powershell
pwsh scripts/dev-session.ps1 -Snapshot
git -C "$env:TEMP\finguard-ref" pull --ff-only
docker version --format '{{.Server.Version}}'; dotnet --version
git grep -n "hashFiles('tests/" .github/workflows/ci.yml   # the guard to remove
```

## Tasks

### 1. Branch
`git switch -c test/test-stack`; commit this brief (`docs: add Brief #4`).

### 2. Test projects (`tests/`, added to `VestAlign.slnx` under `/tests/`)
| Project | References | Purpose |
| --- | --- | --- |
| `VestAlign.Domain.UnitTests` | Domain | Domain rules (empty today: one smoke test on `AssemblyMarker`) |
| `VestAlign.Application.UnitTests` | Application, Domain | Use cases with fakes (smoke test today) |
| `VestAlign.Api.IntegrationTests` | Api | HTTP through `WebApplicationFactory<Program>` + PostgreSQL in Testcontainers |
| `VestAlign.ArchitectureTests` | Domain, Application, Infrastructure, Api | ArchUnitNET rules |
| `VestAlign.AppHost.Tests` | AppHost | The Aspire model, built without starting anything |

`tests/Directory.Build.props` copied from FinGuard (imports the parent props, `IsTestProject`, `OutputType Exe`,
global `using Xunit`). xUnit v3 built-in `Assert`; no FluentAssertions, no mocking library.

### 3. Integration test fixture
- One PostgreSQL container per test assembly (`IAsyncLifetime` collection fixture), image
  `pgvector/pgvector:pg18-trixie` with **the same digest as the AppHost**; read it from one place (a constant in a
  shared file or an MSBuild property) so the two cannot drift.
- `VestAlignApiFactory : WebApplicationFactory<Program>` sets `ConnectionStrings:vestalign` to the container and
  `Api:Docs:Enabled` per test. `Program` exposed with `public partial class Program;`.
- Tests:
  - `Health_DatabaseUp_Returns200`, `Alive_Returns200`, `Health_DatabaseDown_Returns503` (factory pointed at a closed
    port), `Health_IsAnonymousAndNotCached` (no auth header; `Cache-Control` no-store or absent caching).
  - `OpenApi_DocsDisabled_Returns404`, `Scalar_DocsDisabled_Returns404`, `OpenApi_DocsEnabled_ReturnsV1Document`
    (title "VestAlign API").

### 4. Architecture tests (ArchUnitNET)
Rules from `AGENTS.md` that can be checked today, each its own test:
1. `Domain` depends on no other VestAlign assembly and on no package namespace (`Microsoft.EntityFrameworkCore`,
   `Npgsql`, `Microsoft.AspNetCore`, `Microsoft.Extensions`, `System.Text.Json` serialization attributes).
2. `Application` does not depend on `Infrastructure`, `Api`, `Microsoft.EntityFrameworkCore*`, `Npgsql*` or
   `Microsoft.AspNetCore*`.
3. `Infrastructure` does not depend on `Api`.
4. Only `Infrastructure` depends on `Microsoft.EntityFrameworkCore*`.
Rules that need types not written yet (endpoints must not use repositories or the DbContext; handlers return
`Result<T>`) are added by Brief #5. Rules over empty sets must pass, not fail (ArchUnitNET:
`WithoutRequiringPositiveResults()` or equivalent; report what you used). Add one deliberate violation locally to
prove each rule fails, then remove it (record the failure messages in the PR body).

### 5. AppHost tests (`Aspire.Hosting.Testing`, publish-mode model, nothing started)
- Resources `postgres`, `vestalign` (database), `api`, `web` exist.
- `postgres` image is `pgvector/pgvector` with the pinned digest (same constant as task 3).
- `web` has an HTTP endpoint on port 4200 and references `api`.

### 6. CI
- Remove the temporary guard from the `dotnet test` step in `.github/workflows/ci.yml` (and its comment). From now on
  a missing test project fails the `backend` job.
- Integration tests need Docker on the runner: confirm `ubuntu-latest` provides it, as for FinGuard.

### 7. Rules and docs
- `.claude/rules/testing.md` (paths `tests/**`, `**/*.spec.ts`, `**/*.e2e.ts`) adapted from FinGuard: pyramid; naming
  `Method_Scenario_ExpectedResult`; every slice gets an integration test through HTTP **including an
  ownership-isolation case** (user A cannot read or change user B's data); never mock the DbContext; shared container
  fixture; no real model in tests; suitability boundary tables and golden personas are mandatory
  (`suitability-domain.md`); frontend tests on logic, no snapshots; a bug fix starts with a failing test. Merge with
  the frontend part added in Brief #3 if present.
- `AGENTS.md` Commands: filter examples for one project (`dotnet test --project tests/VestAlign.Domain.UnitTests`).
- `docs/ci-cd.md`: tests in CI, Docker requirement.

## Acceptance criteria
- [ ] `dotnet test --solution VestAlign.slnx -c Release` green locally with Docker; counts per project reported.
- [ ] Each architecture rule shown failing with a temporary violation, then green.
- [ ] The guard is gone; reasoning in the PR that `dotnet test` with no test project now fails the job.
- [ ] The digest exists in one place and both AppHost and fixture use it.
- [ ] CI: `backend` (with integration tests) and `frontend` green, `ci-gate` green after push.
- [ ] `-Stop` → "Still running: none"; Testcontainers leaves no running containers (`docker ps`).

## Out of scope
Result, mediator, ProblemDetails, migrations (#5); auth and ownership tests on real endpoints (#6 onward); E2E (#10);
code coverage gates.

## Commit plan (no push)
1. `docs: add Brief #4`
2. `test: add the test projects and shared build settings`
3. `test: add integration tests for health and API docs with Testcontainers`
4. `test: add architecture tests for the layer rules`
5. `test: add AppHost model tests`
6. `ci: run tests without the temporary guard`
7. `docs: add testing rules and update commands`
8. `docs: add Brief #4 decisions delta` (last; the PR must carry it)

## Pull request
Body in `.git/vestalign-pr-body.md` following the template; include test counts and the architecture-rule failure
messages. Title exactly as in the header.

## Report back
Plan versus result, deviations, test counts, Close-out block with the owner's commands (push, `gh pr create` with the
exact title and body file, then `git switch main; git pull --ff-only; git branch -D test/test-stack`), and the
Decisions delta already committed.

# Brief #2 — Solution skeleton: Clean Architecture projects, Aspire AppHost, PostgreSQL, health endpoints

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`; Docker Desktop running):
1. `git switch main; git pull --ff-only`. This file is in `docs/briefs/` (untracked is fine: it is committed on the branch).
2. Start Claude Code: `claude`
3. Prompt: `Read docs/briefs/brief-02-solution-skeleton.md and execute it. Present your plan first and wait for my approval.`

| Item | Value |
| --- | --- |
| Branch | `feat/solution-skeleton` |
| PR title (exact, becomes the squash commit) | `feat: add the Clean Architecture solution skeleton with Aspire and PostgreSQL` |
| Phase | 0 Foundations |

---

## Goal
A buildable .NET 10 solution with the four Clean Architecture layers, ServiceDefaults and an Aspire AppHost that runs
PostgreSQL 18 (pgvector image) and the API. The API answers `/health` (checks the database) and `/alive`, and serves
OpenAPI + Scalar in Development. No business code. The first `*.slnx` turns on the `backend` CI job.

## Context
- Binding: `AGENTS.md`, `CLAUDE.md`, `docs/planning-baseline.md` (section 2 layout), ADR-0001, ADR-0004, ADR-0005,
  `docs/decisions.md` (newest delta first; VA-D-032/033 for package versions), `docs/vps-joint-deploy-contract.md`
  rows 1, 4, 6, 8.
- Reference: FinGuard in `$env:TEMP\finguard-ref` (copy and adapt, never reference). Most relevant FinGuard files:
  `FinGuard.slnx`, `src/backend/Directory.Build.props`, `src/backend/BannedSymbols.txt`,
  `src/backend/FinGuard.ServiceDefaults/`, `src/backend/FinGuard.AppHost/` (plain `Microsoft.NET.Sdk` with explicit
  `Aspire.Hosting.AppHost`, FinGuard D-222), the health and API-docs wiring in `src/backend/FinGuard.Api/` (D-303).
- FinGuard's AppHost has Azure and Compose paths; VestAlign takes neither now: only the local run mode. Compose comes in
  Brief #7, Azure never.

## Environment rules
Same as Brief #1: no npm/yarn/npx, never push, versions only from `Directory.Packages.props` (add a missing package
with `scripts/Get-LatestNuGetVersion.ps1`, same line rules as VA-D-032, and comment it). Start with
`pwsh scripts/dev-session.ps1 -Snapshot`; start Aspire only with `-StartAspire`; finish with `-Stop`.

## Preflight (report, stop if something fails)
```powershell
pwsh scripts/dev-session.ps1 -Snapshot
git -C "$env:TEMP\finguard-ref" pull --ff-only   # or clone --depth 1 if the folder is missing
dotnet --version; aspire --version; docker version --format '{{.Server.Version}}'
git status   # clean main, except this brief and the Brief #1 delta file if the owner placed it (task 1)
```
Resolve the digest of `pgvector/pgvector:pg18-trixie` (`docker buildx imagetools inspect`) and report it with the
pgvector version it contains.

## Tasks

### 1. Branch and pending delta
`git switch -c feat/solution-skeleton`. If `docs/decisions.md` on `main` lacks the block
"Delta 2026-12-05 (Brief #1 execution: repo hygiene)", the owner gives you the saved file: replace
`docs/decisions.md` with it, check that `git diff` shows **only added lines**, and commit it first as
`docs: add Brief #1 decisions delta`. Commit this brief file too.

### 2. Solution and projects
`VestAlign.slnx` at the root with solution folders `src` and `tests` (tests come in Brief #4). Projects under
`src/backend/`, all `net10.0` from `Directory.Build.props`:

| Project | SDK | References | Packages (no versions; CPM) |
| --- | --- | --- | --- |
| `VestAlign.Domain` | `Microsoft.NET.Sdk` | none | none |
| `VestAlign.Application` | `Microsoft.NET.Sdk` | Domain | none yet |
| `VestAlign.Infrastructure` | `Microsoft.NET.Sdk` | Application, Domain | `Aspire.Npgsql.EntityFrameworkCore.PostgreSQL`, `Npgsql.EntityFrameworkCore.PostgreSQL`, `EFCore.NamingConventions`, `Microsoft.EntityFrameworkCore.Design` (private assets) |
| `VestAlign.ServiceDefaults` | `Microsoft.NET.Sdk` (`IsAspireSharedProject`) | none | as FinGuard's, without Azure Monitor |
| `VestAlign.Api` | `Microsoft.NET.Sdk.Web` | Application, Infrastructure, ServiceDefaults | `Microsoft.AspNetCore.OpenApi`, `Scalar.AspNetCore` |
| `VestAlign.AppHost` | `Microsoft.NET.Sdk` + `Aspire.Hosting.AppHost` | Api (project reference for `AddProject`) | `Aspire.Hosting.AppHost`, `Aspire.Hosting.Dotnet` (if FinGuard needs it with this SDK style), `Aspire.Hosting.PostgreSQL` |

Each class library gets one `AssemblyMarker` class (used by the architecture tests in Brief #4). Copy
`src/backend/Directory.Build.props` and `BannedSymbols.txt` from FinGuard (banned `DateTime.Now`/`UtcNow` and
friends; keep only entries that apply to VestAlign).

### 3. Infrastructure: database wiring (no entities, no migrations)
- `VestAlignDbContext` with no entity sets yet, default schema `vestalign`, snake_case naming convention.
- `DependencyInjection.AddInfrastructure(this IHostApplicationBuilder builder)` registers it with the Aspire client
  integration and connection name `vestalign` (contract row 6). Keep the integration's database health check.
- Migrations, the advisory lock and the design-time factory are Brief #5.

### 4. Api
- `Program.cs`: `AddServiceDefaults()`, `AddInfrastructure()`, `MapDefaultEndpoints()`.
- `/health` = readiness (includes the database check), `/alive` = liveness (self only); both anonymous, mapped in
  **every** environment (contract row 4), no model, never cached. Copy FinGuard's ServiceDefaults wiring that does this.
- OpenAPI + Scalar mapped only when `Api:Docs:Enabled` is true (true in `appsettings.Development.json`, absent
  elsewhere), as FinGuard D-303. Document title "VestAlign API", version `v1`.
- An empty `/api/v1` route group class (`ApiRoutes.V1`) ready for Brief #5+; no endpoints in it yet.
- Logs: console to stdout with message templates; OTLP exporter only when `OTEL_EXPORTER_OTLP_ENDPOINT` is set
  (contract row 8). Kestrel `HTTP_PORTS` stays default locally (8080 is Brief #7).

### 5. AppHost
- PostgreSQL resource `postgres` from `pgvector/pgvector:pg18-trixie` pinned by the digest found in the preflight
  (use Aspire's image SHA API if it exists in 17.0.0; otherwise tag + digest in the tag and report it), a named data
  volume `vestalign-postgres-data`, database `vestalign`.
- `api` project referencing the database with `WaitFor(database)`.
- No `web` resource (Brief #3), no Ollama, no Azure, no Compose publish (Brief #7).
- `aspire.config.json` / launch settings as FinGuard's, renamed.

### 6. Docs
- `README.md`: Phase 0 row updated; quick start with `pwsh scripts/dev-session.ps1 -StartAspire`.
- `AGENTS.md` Commands section: confirm the run command; add the health URLs.
- `docs/vps-joint-deploy-contract.md`, "VestAlign status": rows 4 and 6 → `Met (local)`, row 8 → `Partly`
  (stdout + OTLP by env; JSON console in Brief #21), with "Where". Do not touch the contract above the line.

## Acceptance criteria
- [ ] `dotnet build -c Release` 0 warnings, 0 errors; `dotnet format --verify-no-changes` clean.
- [ ] Project references follow ADR-0001 exactly (check with `dotnet list reference`; list them in the report).
- [ ] `-StartAspire`: dashboard shows `postgres` and `api` healthy; `GET /health` → 200 and `GET /alive` → 200
      (record the commands and responses). With the `postgres` resource stopped from the dashboard: `/health` → 503,
      `/alive` → 200.
- [ ] In Development `/scalar` renders and `/openapi/v1.json` exists; with `Api:Docs:Enabled` unset both return 404.
- [ ] `docker inspect` of the running database container shows the pinned pgvector image digest; `SELECT version();`
      reports PostgreSQL 18.
- [ ] CI on the PR: `backend` runs (no longer skipped) and `ci-gate` is green.
- [ ] `-Stop` leaves "Still running: none"; the data volume is kept.

## Tests
No test projects yet (Brief #4). The acceptance checks above are manual and recorded in the PR body. `dotnet test`
in CI must pass with zero test projects (report how it behaves).

## Rules to respect
`AGENTS.md`, `.claude/rules/backend.md`, ADR-0001, ADR-0004, ADR-0005. English everywhere.

## Out of scope
Angular app (#3), test projects and architecture tests (#4), Result/mediator/ProblemDetails/migrations/advisory lock/
rate limiting/forwarded headers (#5), authentication and `/api/v1/me` (#6), Compose publish, entry container and
images (#7), `CREATE EXTENSION vector` (Phase 3b).

## Commit plan (no push)
1. `docs: add Brief #1 decisions delta` (only if task 1 applies)
2. `feat: add the Clean Architecture projects and solution`
3. `feat: add service defaults, database wiring and health endpoints`
4. `feat: add the Aspire AppHost with PostgreSQL`
5. `docs: update README, AGENTS commands and contract status`

## Pull request
Body in `.git/vestalign-pr-body.md` following `.github/pull_request_template.md`, with the manual checks and their
outputs under "How it was tested". Title exactly as in the header.

## Report back (final message)
- Plan versus result and deviations with reasons; packages added to CPM with versions.
- The pgvector image tag, digest and pgvector version.
- Close-out block (AGENTS.md).
- Decisions delta (from VA-D-037 / VA-R-009 / VA-Q-005), **also appended to `docs/decisions.md` in this branch as its
  last commit** (`docs: add Brief #2 decisions delta`), so the PR carries it.

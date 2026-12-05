# Brief #1 — Repo hygiene, Central Package Management, session script, base CI

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`):
1. `docs/github-setup.md` steps 1–5 are done: the planning commit is on `main` and pushed.
2. `git switch main; git pull --ff-only`
3. Start Claude Code: `claude`
4. Prompt: `Read docs/briefs/brief-01-repo-hygiene.md and execute it. Present your plan first and wait for my approval.`
5. After the merge: `docs/github-setup.md` step 6 (ruleset requiring `ci-gate`).

| Item | Value |
| --- | --- |
| Branch | `chore/repo-hygiene` |
| PR title (exact, becomes the squash commit) | `chore: add repository hygiene, central package management and base CI` |
| Phase | 0 Foundations |

---

## Goal
Turn the planning repository into a clean, reproducible .NET + Angular repository: line endings and editor rules,
shared build settings, Central Package Management with versions resolved today, the session script, and a CI that is
green with no code yet. No application code in this PR.

## Context
- Read first and treat as binding: `AGENTS.md`, `CLAUDE.md`, `docs/planning-baseline.md`, `docs/adr/`,
  `docs/decisions.md`, `docs/vps-joint-deploy-contract.md`.
- VestAlign copies FinGuard's proven conventions. FinGuard is public: clone it **read-only outside this repo**:
  `git clone --depth 1 https://github.com/marco-soria/finguard "$env:TEMP\finguard-ref"`. Copy files from there and
  adapt names (`FinGuard` → `VestAlign`, `finguard` → `vestalign`). Never add a reference, submodule or path to it.
- FinGuard state used as reference: SDK 10.0.403, Aspire 17.0.0, packages resolved 2026-11-24 with compatibility
  notes in its `Directory.Packages.props` (several 11.x lines pull .NET 11 abstractions into `net10.0`).
- Windows, PowerShell 7 syntax. Repo files use LF.

## Environment rules
- Never run `npm`, `yarn` or `npx`. Never push, never create GitHub resources, never open PRs.
- Never invent versions; resolve each from NuGet or the official source at execution time; stable only.

## Preflight (run first, report, stop if something is missing)
```powershell
git --version; dotnet --list-sdks; node --version; pnpm --version; pwsh --version
docker version --format '{{.Server.Version}}'; aspire --version; gh --version
git status; git log --oneline -3
```
Expect a 10.0.x SDK, Node 24.x, Docker running, a clean tree on `main` with the planning commit.

## Tasks

### 1. Branch
`git switch -c chore/repo-hygiene`.

### 2. Copy and adapt from FinGuard
| File | Adaptation |
| --- | --- |
| `.gitattributes`, `.editorconfig`, `.node-version` | As is |
| `.gitignore` | As is, plus `samples/**/*.pdf` and `.prospectus-cache/` |
| `global.json` | Pin the installed SDK reported by `dotnet --version` (10.0.x), `rollForward: latestFeature`, Microsoft.Testing.Platform runner |
| `Directory.Build.props` | As is |
| `scripts/Get-LatestNuGetVersion.ps1` | As is |
| `scripts/dev-session.ps1` (+ `dev-session.test.ps1`) | Rename markers, agent file names and repo detection to VestAlign; keep `-Snapshot`, `-StartAspire`, `-Report`, `-Stop`, `-WhatIf`; keep `-DevAuth` (it becomes useful in Brief #6) |
| `.github/pull_request_template.md` | VestAlign wording; checklist items: ownership-isolation test where relevant, no answers or personal data in logs, migrations reviewed, decisions delta written |
| `.github/dependabot.yml` | `nuget` and `github-actions` only (the web folder does not exist yet) |
| `.vscode/extensions.json` | As is |

### 3. `Directory.Packages.props`
CPM with `CentralPackageTransitivePinningEnabled`. Start from FinGuard's versions, check each package for a newer
stable on the **same line** with `scripts/Get-LatestNuGetVersion.ps1`, and keep FinGuard's compatibility rules
(no 11.x lines that pull .NET 11 abstractions; one `$(AspireVersion)` for `Aspire.Hosting.*`). Record the date and
every deviation from FinGuard in a comment. Declare `PackageVersion` entries only (no `PackageReference` yet):
- Aspire: `Aspire.Hosting.AppHost`, `Aspire.Hosting.Dotnet`, `Aspire.Hosting.PostgreSQL`, `Aspire.Hosting.JavaScript`,
  `Aspire.Hosting.Docker`, `Aspire.Hosting.Testing`, `Aspire.Npgsql.EntityFrameworkCore.PostgreSQL`.
- Data: `Microsoft.EntityFrameworkCore`, `.Design`, `.Relational` (transitive pin), `Npgsql.EntityFrameworkCore.PostgreSQL`,
  `EFCore.NamingConventions`.
- Service defaults: `Microsoft.Extensions.Http.Resilience`, `Microsoft.Extensions.ServiceDiscovery`,
  `Microsoft.Extensions.Caching.Hybrid`.
- API: `Microsoft.AspNetCore.OpenApi`, `Scalar.AspNetCore`, `Microsoft.AspNetCore.Authentication.JwtBearer`.
- Observability: the five `OpenTelemetry.*` packages FinGuard uses (no Azure Monitor exporter).
- Documents: `UglyToad.PdfPig` (latest stable; report its license).
- Analyzers: `Microsoft.CodeAnalysis.BannedApiAnalyzers`.
- Tests: `xunit.v3`, `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.Extensions.TimeProvider.Testing`,
  `Testcontainers.PostgreSql`, `TngTech.ArchUnitNET`.
Not now: AI packages (Phase 4), `Pgvector.EntityFrameworkCore` (optional phase), Azure packages (never).

### 4. `.config/dotnet-tools.json`
Local tool `dotnet-ef` on the same version as the EF Core packages, `rollForward: false`.

### 5. CI (`.github/workflows/ci.yml`)
Copy FinGuard's structure and pin actions by SHA as FinGuard does:
- `hygiene`: `docs/decisions.md` is append-only (fails if an existing line is changed or removed, as FinGuard D-137);
  only `pnpm-lock.yaml` is allowed as a lockfile.
- `detect`: `dotnet` = a `*.slnx` exists; `frontend` = `src/frontend/vestalign-web/package.json` exists.
- `backend` (if dotnet): setup-dotnet from `global.json`, restore, `dotnet format --verify-no-changes`, build Release,
  test.
- `frontend` (if frontend): pnpm from `packageManager`, Node from `.node-version`, install frozen, lint, test, build.
- `ci-gate` (`if: always()`): fails when any needed job failed or was cancelled; skipped is fine.
No `compose-smoke`, `infra` or `images.yml` yet (Brief #7). Top-level `permissions: contents: read`; `concurrency`
cancels superseded runs.

### 6. Docs
- `README.md`: one-paragraph summary, status table by phase (Phase 0 in progress), prerequisites for Windows, links to
  the baseline, ADRs, decisions, contract; the educational disclaimer.
- `docs/ci-cd.md`: what CI does today; the plan for `compose-smoke` and `images.yml` (Brief #7).
- `docs/dev-environment.md`: machine setup and the session script, adapted from FinGuard (no Azure sections).

### 7. Probe, then remove it
Create a throwaway `src/backend/_probe/_probe.csproj` referencing `Microsoft.Extensions.Caching.Hybrid` (no
version), run `dotnet restore` and `dotnet build -c Release` with zero warnings, delete it. Do not commit it.

## Acceptance criteria
- [ ] Files above exist and match their sources with VestAlign names; no reference to the FinGuard clone remains.
- [ ] `Directory.Packages.props`: CPM on, versions resolved today, stable only, deviations from FinGuard commented.
- [ ] The probe built with zero warnings.
- [ ] `ci.yml` passes `actionlint` (pinned Docker image, as FinGuard); with no solution and no frontend the logic gives
      `hygiene` green, `backend`/`frontend` skipped, `ci-gate` green (explain how you checked).
- [ ] `pwsh scripts/dev-session.test.ps1` passes; `scripts/dev-session.ps1 -Snapshot -WhatIf` runs.
- [ ] No npm/yarn/npx used; no `package-lock.json` or `yarn.lock`; `git grep -n -i -E "password|secret"` shows only docs.

## Rules to respect
`AGENTS.md`, `CLAUDE.md`, `.claude/rules/*`, ADR-0001 to ADR-0007. English everywhere. Small commits.

## Out of scope
.NET projects and solution (#2), Angular app (#3), tests (#4), building blocks (#5), identity (#6), Compose and
images (#7), any GitHub setting.

## Commit plan (no push)
1. `chore: add editor, line-ending and build settings`
2. `chore: add central package management and local tools`
3. `chore: add the dev session script`
4. `ci: add base CI workflow with ci-gate`
5. `docs: add README, CI/CD and dev environment notes`

## Pull request
Write the body to `.git/vestalign-pr-body.md` following `.github/pull_request_template.md`. Title exactly as in the
header table.

## Report back (final message)
- Plan versus result and every deviation with its reason.
- Table of resolved versions (package, version, FinGuard version, note) and tool versions from the preflight.
- Close-out block (AGENTS.md).
- A Decisions delta (VA-D-0xx from the next free number, risks, open questions, next step).

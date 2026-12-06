# AGENTS.md — VestAlign

Shared instructions for every AI coding agent working in this repo (Claude Code).
Keep this file short. Path-specific rules live in `.claude/rules/`.
Anything that can be enforced is enforced by tests, analyzers or CI, not by this file.

## What VestAlign is
An educational investment suitability engine. A signed-in user answers a fixed questionnaire; VestAlign computes a
risk profile deterministically, matches it against a curated universe of Vanguard funds and ETFs, and returns a
primary pick, a ranked shortlist, reasons, prospectus citations and a narrative. Every profile and recommendation
carries the educational disclaimer (`docs/planning-baseline.md` section 1). Not a regulated service.

## Stack (versions resolved by Brief #1; pinned in `Directory.Packages.props`, stable only)
- .NET 10 (C# 14), ASP.NET Core Minimal APIs, EF Core 10 + Npgsql, PostgreSQL 18 (`pgvector/pgvector:pg18-*` image).
- Aspire AppHost orchestrates PostgreSQL, `api` and `web` locally; `Aspire.Hosting.Docker` publishes Compose.
- Angular 22 SPA (standalone, signals, strict TypeScript), Node 24 LTS, **pnpm only**.
- OpenAPI (built-in) + Scalar. Entra External ID (JWT bearer, MSAL + PKCE). HybridCache in memory.
- Tests: xUnit v3, Testcontainers (PostgreSQL), ArchUnitNET, Vitest, Playwright.

## Repository layout
```
src/backend/
  VestAlign.AppHost/           Aspire orchestration and Compose publish
  VestAlign.ServiceDefaults/   OpenTelemetry, health checks, resilience
  VestAlign.Domain/            entities, value objects, domain services, Result/Error; no dependencies
  VestAlign.Application/       Features/<Area>/<UseCase>/, ports, mediator, behaviors
  VestAlign.Infrastructure/    EF Core, migrations, repositories, read services, PDF, narrators
  VestAlign.Api/               composition root, endpoints under /api/v1
src/frontend/vestalign-web/    Angular app + nginx entry container
tests/                         unit, integration, architecture, AppHost tests
samples/instruments/           dated instrument manifest (seed)
docs/                          baseline, decisions, ADRs, briefs, runbooks, contract
```

## Architecture rules (checked by `tests/VestAlign.ArchitectureTests`)
1. Dependencies point inward: `Api`/`Infrastructure` → `Application` → `Domain`. `Domain` references nothing.
2. `Application` references no EF Core, Npgsql or ASP.NET Core types.
3. Use cases go through the custom mediator; endpoints contain no logic and never touch repositories or the DbContext.
4. Expected failures return `Result<T>` with an `Error`; exceptions only for unexpected faults. No MediatR, no Wolverine.
5. Writes: one repository per aggregate root + `IUnitOfWork`. Reads: read services with `AsNoTracking`. No generic
   repositories, no Dapper.
6. Every user-owned row has `owner_id`; repositories and read services filter by `ICurrentUser.Id`, never by a value
   from the request.
7. Suitability, eligibility, ranking and citations are deterministic. A model never decides, ranks or writes figures
   (ADR-0002).

## Domain rules (source of truth: `docs/planning-baseline.md`, changes via `docs/decisions.md`)
- Questionnaire v1: capacity C1–C5, tolerance T1–T5, single choice, 0–4 points. Score = sum × 5 (0–100).
- Levels: 0–24 Conservative, 25–49 Moderate, 50–74 Balanced, 75–100 AggressiveGrowth.
- Capacity caps: horizon <1y → Conservative; 1–2y → Moderate; 3–5y → Balanced; no emergency fund → Moderate;
  liquidity need > half → Conservative. Final = min(capped capacity, tolerance). Notice when tolerance ≥ capacity + 2.
- Max Vanguard risk level 2/3/4/5; target equity share 20/40/60/80 %. Policies are versioned and stored per result.
- Eligibility: active; risk ≤ max; min horizon of the horizon class ≤ horizon lower bound; target-date window.
- Ranking: primary pick by closest equity share (cost, ticker); shortlist ≤ 5: diversified before concentrated, then
  risk distance, cost, ticker, one per category. Recommendations are immutable snapshots.

## Commands
- Run locally: `pwsh scripts/dev-session.ps1 -StartAspire` (Docker must be running). Never plain `aspire run`.
  Health: `http://localhost:5217/health` (readiness, database) and `/alive` (liveness); docs at `/scalar` in Development.
- Development sign-in: `pwsh scripts/dev-session.ps1 -StartAspire -DevAuth`, the only way agents run dev auth (ADR-0006).
  Token for Scalar: `POST /dev/token` with `{"user":"investor"}` or `{"user":"admin"}`, paste `accessToken` as Bearer.
- Backend: `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes`. Integration tests need Docker.
  One project: `dotnet test --project tests/VestAlign.Domain.UnitTests`; one test:
  `dotnet test --project tests/VestAlign.Api.IntegrationTests -- --filter-method "*Health_DatabaseUp_Returns200"`.
- Migrations (applied at startup under an advisory lock, never by hand): `dotnet tool run dotnet-ef migrations add
  <Name> --project src/backend/VestAlign.Infrastructure --startup-project src/backend/VestAlign.Infrastructure
  --output-dir Persistence/Migrations`.
- Frontend (from `src/frontend/vestalign-web`): `pnpm install --frozen-lockfile`, `pnpm lint`, `pnpm test`, `pnpm build`.
- E2E (Playwright, local only): start `-StartAspire -DevAuth`, then from `src/frontend/vestalign-web`
  `$env:E2E_BASE_URL = 'http://localhost:4200'; pnpm e2e`. README screenshots: also `$env:E2E_SCREENSHOTS = '1'`,
  `pnpm e2e --grep '@screenshots'`.
- Never use `npm`, `yarn` or `npx`. Use `pnpm`, `pnpm exec`, `pnpm dlx`.

## Closing a work session
Same protocol as FinGuard: `scripts/dev-session.ps1 -Snapshot` first, `-StartAspire` to start, `-Stop` before the
final message, then the Close-out block (stopped processes, `git log --oneline main..HEAD`,
`git diff --stat main...HEAD`, PR body path `.git/vestalign-pr-body.md`, the owner's push and `gh pr create` commands,
and the owner's after-merge commands `git switch main; git pull --ff-only; git branch -D <branch>`).

## Conventions
- Everything in the repo is English: code, comments, docs, commits, UI text, errors.
- Conventional Commits. One brief = one branch = one PR, squash merge, PR title from the brief. Never commit to `main`,
  never push.
- Never create a `git worktree` whose `node_modules` or other folders are links to the main checkout; measure and test
  in the normal checkout.
- `docs/decisions.md` is append-only (CI-enforced). IDs `VA-D-###`, `VA-R-###`, `VA-Q-###`.
- If a brief deviates from an ADR's decision, the same PR adds an entry to that ADR's `## Amendments` section; a
  change of substance needs a new ADR. Never rewrite an accepted ADR's sections.
- Error codes are stable `Area.Reason` strings (`Assessment.NotFound`, `Validation.Failed`, `RateLimit.Exceeded`);
  messages are fixed text, never input values. The Api returns them as the ProblemDetails `code` extension.
- Nullable on, warnings as errors, `TimeProvider` instead of `DateTime.UtcNow`.
- Structured logging with message templates. Never log questionnaire answers, scores of a named user, tokens,
  file contents or prospectus text.
- No secrets in the repo: user-secrets locally, environment variables in Compose.
- FinGuard files are copied and adapted (renamed to VestAlign), never referenced.

## Definition of done
Slice implemented; tests written (unit + integration through HTTP incl. an ownership-isolation case); architecture
tests green; no analyzer warnings; ADR added or updated if a decision changed; decisions delta written; README status
updated when a phase or a visible feature changes.

## When unsure
Read `docs/adr/` and `docs/planning-baseline.md` first. If a task contradicts an ADR, the baseline or the contract
(`docs/vps-joint-deploy-contract.md`), stop and ask.

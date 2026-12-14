# VestAlign

An educational investment suitability engine. A signed-in user answers a fixed questionnaire; VestAlign computes a
risk profile deterministically and matches it against a curated universe of Vanguard funds and ETFs, returning a
primary pick, a ranked shortlist, the reasons, citations from the summary prospectus and a short narrative.

> **Educational disclaimer.** VestAlign is an educational demonstration. It does not provide investment, legal or tax
> advice and is not affiliated with or endorsed by The Vanguard Group. Fund data is a snapshot of public information
> and may be out of date.

Live demo: https://vestalign.marcosoria.dev (VPS, deployed from main by CI)

Videos: [Product demo (90 s)](https://youtu.be/OB9nx-ZX1_0) · [Technical deep dive (4 min)](https://youtu.be/dGdyZHDIb6I)

## Status

| Phase | State | Scope |
| --- | --- | --- |
| 0 Foundations | ✓ Done | Repo hygiene and CI, Clean Architecture skeleton, Aspire with PostgreSQL 18 + pgvector, Angular 22 SPA with runtime config, theme and disclaimer, test stack, building blocks (Result, mediator, ProblemDetails, startup migrations, rate limits), Entra External ID and development sign-in, Docker Compose with one nginx entry container (Briefs #1–#7; [ADR-0001](docs/adr/0001-layered-monolith-clean-architecture.md), [ADR-0003](docs/adr/0003-custom-mediator-result-pattern.md), [ADR-0004](docs/adr/0004-persistence-ef-core-repositories-read-services.md), [ADR-0006](docs/adr/0006-identity-entra-external-id-user-owned-data.md), [ADR-0008](docs/adr/0008-compose-deployment-shape.md)) |
| 1 Risk profile | ✓ Done | Suitability policy v1 and the deterministic scorer, assessments API with history, questionnaire, result, history and methodology pages, Playwright with axe checks (Briefs #8–#10; [ADR-0002](docs/adr/0002-deterministic-suitability-ai-explains.md)) |
| 2 Instruments | ✓ Done | Catalog of 37 Vanguard funds and ETFs imported at startup, summary prospectus ingestion (guarded fetch or admin upload) split into Form N-1A sections, catalog pages and admin activate / deactivate with `ETag` and `If-Match` (Briefs #11–#13; [ADR-0007](docs/adr/0007-instrument-universe-and-citations.md)) |
| 3 Recommendation | ✓ Done | Eligibility and ranking stored as an immutable snapshot, prospectus citations, recommendation page with the "why not other funds?" view (Briefs #14–#16) |
| 3b Semantic exploration | ✓ Done | Offline embeddings shipped as a seed and imported into pgvector; similar funds and risk topics among the eligible funds (Briefs #17–#18; [ADR-0009](docs/adr/0009-semantic-exploration-pgvector-offline-embeddings.md)) |
| 4 Narrative | ✓ Done | Template narrative on every recommendation and one reviewed context paragraph per kind of primary fund, written offline (Briefs #19–#20; [ADR-0010](docs/adr/0010-precomputed-context-paragraph.md)) |
| 5 Readiness | ✓ Done | JSON console logs, "Your data" deletion, public-surface and Production-surface tests, dependency audits, memory measured under load (Brief #21); this README, the architecture overview and the manual smoke checklist (Brief #22) |
| 6 Joint VPS | ✓ Done | Live beside FinGuard on one VPS behind the shared proxy; CI deploy through Tailscale and Dokploy with live-SHA verification, backups and monitoring, by FinGuard's V1–V3 briefs; VPS smoke V1–V8 passed (Brief #23; [VPS deploy runbook](docs/runbooks/vps-deploy.md), [ADR-0005](docs/adr/0005-local-first-joint-vps-deployment.md), [contract](docs/vps-joint-deploy-contract.md)) |

## Screenshots

From the development database with the development `investor` user; no real names or emails.

The questionnaire and a result (golden persona P03: Moderate, capped by a 1 to 2 year horizon):

| Light | Dark |
| --- | --- |
| ![The questionnaire: capacity and tolerance questions with single-choice options, in the light theme](docs/images/questionnaire-light.png) | ![The same questionnaire in the dark theme](docs/images/questionnaire-dark.png) |
| ![Risk profile result: Moderate, the capacity and tolerance scores, the horizon cap that applied and the notice, light theme](docs/images/result-light.png) | ![The same risk profile result in the dark theme](docs/images/result-dark.png) |

The catalog and an instrument with its prospectus status:

| Light | Dark |
| --- | --- |
| ![Catalog table of Vanguard funds and ETFs with vehicle, asset class, risk level and expense ratio, light theme](docs/images/catalog-light.png) | ![The same catalog table in the dark theme](docs/images/catalog-dark.png) |
| ![Details of VBIAX with its facts, the link to Vanguard and the ingested prospectus sections, light theme](docs/images/instrument-light.png) | ![The same instrument details in the dark theme](docs/images/instrument-dark.png) |

The recommendation for a Balanced profile with a 6 to 10 year horizon (golden case: primary pick VBIAX), then its
Summary with the reviewed context paragraph and "Explore further" with the interest rate risk topic open:

| Light | Dark |
| --- | --- |
| ![Full recommendation page: profile facts, Summary, the VBIAX primary pick with reasons and citations, the numbered shortlist, the why-not view and Explore further, light theme](docs/images/recommendation-light.png) | ![The same recommendation page in the dark theme](docs/images/recommendation-dark.png) |
| ![The Summary: two template paragraphs about the profile and the match, then the context paragraph and its label saying it was written offline by an AI model and reviewed by the author, light theme](docs/images/summary-light.png) | ![The same Summary in the dark theme](docs/images/summary-dark.png) |
| ![Explore further with the Interest rate risk chip selected: five eligible funds ranked by how closely their prospectus discusses the topic, each with an excerpt, light theme](docs/images/explore-light.png) | ![The same Explore further section in the dark theme](docs/images/explore-dark.png) |

## How it works

1. **Questionnaire.** Ten single-choice questions: capacity C1–C5 (horizon, emergency fund, share of savings, income
   stability, liquidity need) and tolerance T1–T5. Each answer scores 0–4 points; each axis scores sum × 5 (0–100).
   The rules live in [the planning baseline](docs/planning-baseline.md) (section 3) and on the public methodology page.
2. **Risk profile.** Each score maps to a level: 0–24 Conservative, 25–49 Moderate, 50–74 Balanced, 75–100
   AggressiveGrowth. Capacity caps the level: horizon under 1 year → Conservative, 1–2 years → Moderate, 3–5 years →
   Balanced, no emergency fund → Moderate, liquidity need over half → Conservative. The final profile is the lower of
   capped capacity and tolerance; a notice appears when tolerance is two or more levels above capacity.
3. **Eligibility and ranking.** Each profile has a maximum Vanguard risk level (2/3/4/5) and a target share in stocks
   (20/40/60/80 %). A fund is eligible when it is active, within the risk limit, its minimum horizon fits the user's
   horizon and, for target-date funds, its year falls in the window. The primary pick is the allocation fund closest
   to the target share (then cost, then ticker); the shortlist has up to five funds, diversified first, then by risk
   distance, cost and ticker, one per category. The result is stored as an immutable snapshot with its policy
   versions.
4. **Citations.** The "Investment Objective" and "Principal Risks" sections of each recommended fund's summary
   prospectus are stored with the recommendation as plain-text excerpts with their source link
   ([ADR-0007](docs/adr/0007-instrument-universe-and-citations.md)).
5. **Narrative.** A versioned template writes the Summary from the stored facts on every read. Below it, one context
   paragraph per kind of primary fund (five keys: the asset class or none), written offline by a local model, checked
   by a validator, reviewed and where needed edited by the author, and shipped inside the Api with its label. No model
   runs in the deployed Api ([ADR-0002](docs/adr/0002-deterministic-suitability-ai-explains.md),
   [ADR-0010](docs/adr/0010-precomputed-context-paragraph.md)).
6. **Exploration.** "Similar funds" (top 3 by prospectus similarity) and eight risk topics (top 5 funds) rank only the
   funds eligible in that recommendation, from exact pgvector queries over embeddings computed offline. They never
   change the profile, eligibility or ranking ([ADR-0009](docs/adr/0009-semantic-exploration-pgvector-offline-embeddings.md)).

Every decision is recorded in the [decisions log](docs/decisions.md) (append-only).

## Architecture at a glance

```mermaid
flowchart LR
  Browser(["Browser"])
  Entra["Entra External ID<br/>(MSAL, PKCE)"]
  Proxy["Shared Traefik proxy, TLS<br/>(VPS only)"]
  Vanguard["Vanguard summary<br/>prospectus host"]

  subgraph App["VestAlign (Docker Compose, network 10.90.0.0/24)"]
    Web["web: nginx<br/>SPA, /api forwarding,<br/>runtime-config.json, /version.json"]
    Api["api: .NET 10 Minimal APIs<br/>Api → Application → Domain<br/>Infrastructure"]
  end

  DB[("PostgreSQL 18 + pgvector<br/>schema vestalign")]

  subgraph Dev["Developer machine (offline)"]
    Ollama["Ollama"]
    EmbTool["EmbeddingTool"]
    CtxTool["ContextCatalogTool"]
    Seeds[/"embeddings seed +<br/>reviewed context catalog<br/>(committed)"/]
  end

  Browser --> Proxy --> Web --> Api --> DB
  Browser -. "sign-in" .-> Entra
  Api -. "validates JWTs" .-> Entra
  Api -. "admin-triggered fetch,<br/>SSRF guard" .-> Vanguard
  Ollama --- EmbTool --> Seeds
  Ollama --- CtxTool --> Seeds
  Seeds -. "imported or embedded<br/>at startup" .-> Api
```

- **Layered monolith, dependencies point inward**: `Api` / `Infrastructure` → `Application` → `Domain`, checked by
  architecture tests ([ADR-0001](docs/adr/0001-layered-monolith-clean-architecture.md)).
- **Custom mediator and `Result<T>`**: endpoints only send commands and queries; expected failures are `Error`s with
  stable `Area.Reason` codes ([ADR-0003](docs/adr/0003-custom-mediator-result-pattern.md)).
- **EF Core repositories and read services**: one repository per aggregate plus `IUnitOfWork` for writes,
  `AsNoTracking` read services for queries, every user-owned row filtered by `owner_id`
  ([ADR-0004](docs/adr/0004-persistence-ef-core-repositories-read-services.md)).
- **Deterministic engine, AI only as reviewed offline data**: profile, eligibility, ranking and citations are pure
  code; a model never decides, ranks or writes figures ([ADR-0002](docs/adr/0002-deterministic-suitability-ai-explains.md),
  [ADR-0010](docs/adr/0010-precomputed-context-paragraph.md)).
- **pgvector with offline embeddings**: vectors are computed on the developer machine and imported at startup
  ([ADR-0009](docs/adr/0009-semantic-exploration-pgvector-offline-embeddings.md)).
- **Local first, joint VPS**: Aspire locally, Compose on one VPS beside FinGuard, no cloud hosting
  ([ADR-0005](docs/adr/0005-local-first-joint-vps-deployment.md), [ADR-0008](docs/adr/0008-compose-deployment-shape.md)).
- **Entra External ID**: the SPA signs in with MSAL and PKCE, the Api validates JWTs; data belongs to the user, with a
  `Catalog.Admin` app role ([ADR-0006](docs/adr/0006-identity-entra-external-id-user-owned-data.md)).

More diagrams (layers, the recommendation flow, the VPS deployment): [architecture overview](docs/architecture/overview.md).

## Try it

Prerequisites (Windows: PowerShell 7, Docker Desktop, .NET SDK from `global.json`, Node 24 LTS with pnpm through
Corepack, the Aspire CLI): [development environment](docs/dev-environment.md).

```powershell
pwsh scripts/dev-session.ps1 -StartAspire -DevAuth   # PostgreSQL + api + web; prints the Aspire dashboard URL
pwsh scripts/dev-session.ps1 -Stop                   # stops everything; the data volume is kept
```

1. Open the Aspire dashboard URL printed on start; `web` is at `http://localhost:4200`, `api` at
   `http://localhost:5217` (`/health` readiness with the database, `/alive` liveness).
2. Sign in as **investor**, answer the questionnaire and open "Funds that match your profile". The answers in
   [`e2e/support.ts`](src/frontend/vestalign-web/e2e/support.ts) (`P10`) give the Balanced golden case with VBIAX.
3. Open "Explore further", a fund's "Similar funds" and a risk topic.
4. Sign in as **admin** for the catalog admin actions: activate / deactivate, fetch or upload a prospectus.
5. In Development the API reference is at `http://localhost:5217/scalar`.

## Sign-in and privacy

The web app reads `runtime-config.json` before it starts ([ADR-0006](docs/adr/0006-identity-entra-external-id-user-owned-data.md)):
- `"mode": "dev"` (the committed file, and `-DevAuth`): a development sign-in page with `investor` and `admin`. The Api
  issues the tokens itself, in Development only.
- `"mode": "entra"` (Compose and the VPS): one **Sign in** button through Microsoft Entra External ID; owner steps in
  [`docs/runbooks/entra-setup.md`](docs/runbooks/entra-setup.md).

VestAlign stores the identity's issuer and subject (opaque ids), the user's answers, profiles and recommendations; no
name and no email address. Answers, scores, narrative and prospectus text never appear in logs (a test checks the
Production log levels). The **Your data** page deletes every answer, profile and recommendation of the signed-in user
(`DELETE /api/v1/me`); the next sign-in starts with an empty history.

## API

Every endpoint lives under `/api/v1`. In Development the Api serves its OpenAPI document at `/openapi/v1.json` and the
reference at **`/scalar`**; Production serves neither. Get a token with `POST /dev/token` and `{"user":"investor"}`
(or `admin`), then paste `accessToken` into Scalar's Bearer field.

| Group | Endpoints |
| --- | --- |
| Me | `POST`, `GET`, `DELETE /me` |
| Assessments | `GET /questionnaire`, `POST /assessments`, `GET /assessments`, `/assessments/current`, `/assessments/{id}` |
| Recommendations | `POST`, `GET /assessments/{id}/recommendation`; `…/similar/{ticker}`, `…/topics/{code}`, `GET /risk-topics` |
| Catalog | `GET /instruments`, `/instruments/{ticker}`, `/instruments/{ticker}/prospectus` |
| Admin (`Catalog.Admin`) | `POST /admin/instruments/{ticker}/activate`, `/deactivate` (`If-Match`), `…/prospectus/fetch`, `POST …/prospectus` (PDF up to about 10 MB, 413 above) |
| Anonymous | `GET /meta`, `/methodology`, `/version`; `/health` and `/alive` outside `/api/v1` |

Errors are RFC 9457 ProblemDetails with a stable `code` extension in `Area.Reason` form (`Assessment.NotFound`,
`Validation.Failed`, `Instrument.VersionMismatch`, `RateLimit.Exceeded`); messages are fixed text and never repeat
input values. Another user's data answers 404.

### Rate limits

Requests are counted per signed-in user and, without a user, per client IP. Over a limit the Api answers `429` with
code `RateLimit.Exceeded` and a `Retry-After` header in seconds. `/health` and `/alive` are not limited.

| Limit | Applies to | Production | Development |
| --- | --- | --- | --- |
| `ReadsPerMinute` | every request of a signed-in user (fixed window) | 120 | 1200 |
| `AnonymousPerMinute` | every request without a user, and `/meta`, `/methodology`, `/version`, `/dev/token`, per IP (fixed window) | 20 | 300 |
| `AssessmentsPerMinute` | `POST /assessments`, `POST …/recommendation`, `DELETE /me`, per user (fixed window) | 10 | 120 |
| `UploadsPerMinute` | prospectus fetch and upload, per user (token bucket) | 10 | 120 |

The values live in the `RateLimiting` configuration section. Counters are in memory per replica (one replica today).

## Docker Compose and CI/CD

Aspire publishes [`deploy/compose/docker-compose.yaml`](deploy/compose/README.md): `web` (nginx-unprivileged, the only
entry) and `api` (chiseled .NET) on a private network `10.90.0.0/24`, no host port and no database service; on the VPS
the api uses the shared PostgreSQL server ([ADR-0008](docs/adr/0008-compose-deployment-shape.md)).

```powershell
pwsh scripts/compose-smoke.ps1      # builds both images, starts them with a local PostgreSQL, checks them, compose down
pwsh scripts/compose-publish.ps1    # regenerates docker-compose.yaml after an AppHost change
```

CI runs format, build, all backend tests, dependency audits, lint, Vitest, the frontend build and the Compose smoke
on every pull request. After CI passes on `main`, `images.yml` builds both images once with the commit SHA, smoke-tests
those exact images and only then pushes them to GHCR by full SHA and `main`. `/version.json` (web) and
`GET /api/v1/version` (api) return the SHA, so a deploy can prove which commit is live. Details: [CI/CD](docs/ci-cd.md).

## Deployment

VestAlign runs on one VPS beside FinGuard, behind the shared Traefik proxy (Dokploy) with its own `vestalign` database
on the shared PostgreSQL 18 + pgvector server. Each image is built once, smoke-tested and only then published to GHCR;
the `deploy` job in `images.yml` then reaches Dokploy through Tailscale, redeploys the Compose app (`IMAGE_TAG=main`)
and verifies the release on the public URL (redirect, certificate, both version endpoints equal the SHA, health,
alive, anonymous 401, CSP). Rollback is by full SHA in Dokploy. The `vestalign` database is dumped daily to off-site
storage with a 7-day lock and a freshness check, and an uptime monitor checks `/health` every 5 minutes. Procedure:
[VPS deploy runbook](docs/runbooks/vps-deploy.md); the shared server, backup, restore and monitoring runbooks live in
[`marcosoria-infra`](https://github.com/marco-soria/marcosoria-infra).

## Quality

| Suite | Command | Tests |
| --- | --- | --- |
| Backend unit (Domain, Application, Infrastructure) | `dotnet test --project tests/VestAlign.Domain.UnitTests` (and the other two) | 761 (392 + 243 + 126) |
| Backend integration (Testcontainers PostgreSQL, Docker required) | `dotnet test --project tests/VestAlign.Api.IntegrationTests` | 222 |
| Architecture | `dotnet test --project tests/VestAlign.ArchitectureTests` | 14 |
| AppHost (publish model, nothing starts) | `dotnet test --project tests/VestAlign.AppHost.Tests` | 17 |
| Frontend (Vitest) | `pnpm test` in `src/frontend/vestalign-web` | 263 |
| End to end (Playwright, against `-StartAspire -DevAuth`) | `$env:E2E_BASE_URL = 'http://localhost:4200'; pnpm e2e` | 29 |

Counts as of Brief #22 (2026-12-08); the E2E count excludes the README screenshot spec (`@screenshots`). Guards:
architecture tests for the layer rules, banned APIs (`DateTime.UtcNow` and others) through
`src/backend/BannedSymbols.txt`, a public-surface test over every endpoint, a Production-surface test (no API docs,
no `/dev/token`), a log-privacy test, NuGet and pnpm audits in CI, and the Compose smoke on every pull request.
Before a release: the [manual smoke checklist](docs/testing/manual-smoke.md).

## Repository map

```
src/backend/          Api, Application, Domain, Infrastructure, AppHost, ServiceDefaults
src/frontend/         Angular app (vestalign-web), Playwright E2E in e2e/, nginx entry container in docker/
tools/                offline development tools: EmbeddingTool, ContextCatalogTool (never in the deployed Api)
tests/                unit, integration, architecture and AppHost tests
samples/              dated instrument manifest and embeddings seed
deploy/compose/       generated Compose file and the local overlays
docs/                 ADRs, architecture, decisions log, baseline, contract, briefs, runbooks, testing
scripts/              dev-session.ps1, compose smoke / load / publish, prospectus ingestion
.claude/              path-scoped rules for AI coding agents
```

## Working with AI agents

- [`AGENTS.md`](AGENTS.md): shared rules for every agent. [`CLAUDE.md`](CLAUDE.md): Claude Code specifics.
- `.claude/rules/`: path-scoped rules (backend, frontend, testing, suitability domain, …).
- `docs/briefs/`: one brief per pull request. The agent presents a plan, waits for approval, works on its own branch
  and stops after local commits; the owner reviews, pushes and merges.
- Every session closes what it opened: `scripts/dev-session.ps1 -Snapshot` first, Aspire only via `-StartAspire`,
  `-Stop` before the final message, and a close-out block ("Still running: none").

## Documentation

- [Architecture decision records](docs/adr/README.md) (binding)
- [Architecture overview](docs/architecture/overview.md)
- [Decisions log](docs/decisions.md) (append-only)
- [Planning baseline](docs/planning-baseline.md): product, domain rules, roadmap, risks
- [Joint VPS deployment contract](docs/vps-joint-deploy-contract.md) with VestAlign's status
- [CI/CD](docs/ci-cd.md) and [Docker Compose deployment](deploy/compose/README.md)
- Runbooks: [Entra setup](docs/runbooks/entra-setup.md), [context catalog](docs/runbooks/context-catalog.md)
- [Manual smoke checklist](docs/testing/manual-smoke.md): local, Compose and VPS
- [Development environment](docs/dev-environment.md): prerequisites, session script, ingestion, E2E
- [GitHub setup and Git workflow](docs/github-setup.md)

## License

[MIT](LICENSE).

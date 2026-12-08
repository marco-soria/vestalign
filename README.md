# VestAlign

An educational investment suitability engine. A signed-in user answers a fixed questionnaire. VestAlign computes a
risk profile deterministically and matches it against a curated universe of Vanguard funds and ETFs. It returns a
primary pick, a ranked shortlist, the reasons for each, citations from the summary prospectus and a short narrative.
Suitability, eligibility, ranking and citations are pure, deterministic code; a model may only add context
([ADR-0002](docs/adr/0002-deterministic-suitability-ai-explains.md)). It is a portfolio project, built local first and
later deployed beside FinGuard on one VPS.

> **Educational disclaimer.** VestAlign is an educational demonstration. It does not provide investment, legal or tax
> advice and is not affiliated with or endorsed by The Vanguard Group. Fund data is a snapshot of public information
> and may be out of date.

## Status

| Phase | State | Scope |
| --- | --- | --- |
| 0 Foundations | Done | repo hygiene, central package management, base CI (Brief #1); Clean Architecture solution skeleton, Aspire AppHost with PostgreSQL 18 + pgvector, `/health` and `/alive` (Brief #2); Angular 22 web app with runtime config, light/dark theme toggle (follows the OS until chosen) and the educational disclaimer, run by Aspire (Briefs #3, #3a); backend test stack: unit, integration (Testcontainers), architecture and AppHost tests, run in CI (Brief #4); building blocks: results, mediator, ProblemDetails, startup migrations, request protection (Brief #5); identity: Entra External ID sign-in, development sign-in, `/api/v1/me` and the Catalog admin badge (Brief #6); Docker Compose deployment with one nginx entry container, compose-smoke in CI and images on GHCR (Brief #7) |
| 1 Risk profile | Done | suitability policy v1 and the deterministic risk profile scorer (Brief #8); questionnaire and assessment API with current profile and paged history (Brief #9); questionnaire, profile result, history and public methodology pages, `GET /api/v1/methodology`, Playwright end-to-end tests with axe checks (Brief #10) |
| 2 Instruments | Done | instrument catalog with catalog policy v1, the Vanguard sample imported at startup, `GET /api/v1/instruments` and `GET /api/v1/instruments/{ticker}` (Brief #11); summary prospectus ingestion by guarded fetch or admin upload (PDF up to about 10 MB), split into the Form N-1A sections, `GET /api/v1/instruments/{ticker}/prospectus` (Brief #12); catalog list and detail pages, admin activate / deactivate with `ETag` and `If-Match`, prospectus fetch and upload from the UI, initial bundle back under budget (Brief #13) |
| 3 Recommendation | Done | deterministic eligibility and ranking against the active catalog, stored as an immutable recommendation snapshot per assessment, `POST` and `GET /api/v1/assessments/{id}/recommendation` (Brief #14); `Investment Objective` and `Principal Risks` citations from the summary prospectus stored with each recommended instrument (Brief #15); recommendation page with the primary pick, the numbered shortlist, reasons, plain-text prospectus excerpts and a "why not other funds?" view, the matching rules on the methodology page from `GET /api/v1/methodology`, catalog filters, sort and page kept in the URL (Brief #16) |
| 3b Semantic exploration | Done | chunking policy v1, eight risk topics, a development-only embedding tool with a local model (`-WithAi`) and a committed vector seed imported into pgvector at startup; no model in the deployed Api (Brief #17); "Explore further" on the recommendation page: similar funds of the primary pick or a shortlisted fund and funds by risk topic, among the funds eligible in that recommendation, by rank with a prospectus excerpt, from exact pgvector queries over the current vectors, `GET /api/v1/risk-topics` and `GET /api/v1/assessments/{id}/recommendation/similar/{ticker}` and `…/topics/{code}` (Brief #18) |
| 4 Narrative | Done | deterministic template narrative on every recommendation: a plain-English summary of the profile, its binding axis, caps and notices, and what the match produced, rendered on read from the stored facts with a versioned template and shown as "Summary" on the recommendation page (Brief #19); one context paragraph per kind of primary fund, written offline by a local model (`qwen2.5:7b`), checked by a validator, reviewed and edited by the author, embedded in the Api and shown under the Summary with its label; no model in the deployed Api (Brief #20, ADR-0010) |
| 5 Readiness | In progress | JSON console logs outside Development, a "Your data" page that deletes a user's answers, profiles and recommendations (`DELETE /api/v1/me`), tests that guard the public surface and the Production endpoints, dependency audits in CI and the api's memory measured under a load mix (Brief #21); README and documentation close-out: Brief #22 |

## Screenshots
Questionnaire and a result (golden persona P03: Moderate, capped by a 1 to 2 year horizon), light and dark:

| Light | Dark |
| --- | --- |
| ![Questionnaire, light theme](docs/images/questionnaire-light.png) | ![Questionnaire, dark theme](docs/images/questionnaire-dark.png) |
| ![Risk profile result, light theme](docs/images/result-light.png) | ![Risk profile result, dark theme](docs/images/result-dark.png) |

The catalog and an instrument's details with its prospectus status, light and dark:

| Light | Dark |
| --- | --- |
| ![Catalog list, light theme](docs/images/catalog-light.png) | ![Catalog list, dark theme](docs/images/catalog-dark.png) |
| ![Instrument details, light theme](docs/images/instrument-light.png) | ![Instrument details, dark theme](docs/images/instrument-dark.png) |

The recommendation for a Balanced profile with a 6 to 10 year horizon (golden case: primary pick VBIAX), light, dark and
at 320 px:

| Light | Dark | 320 px |
| --- | --- | --- |
| ![Recommendation, light theme](docs/images/recommendation-light.png) | ![Recommendation, dark theme](docs/images/recommendation-dark.png) | ![Recommendation at 320 px](docs/images/recommendation-320.png) |

## Stack
.NET 10 (Minimal APIs, EF Core 10 + Npgsql), PostgreSQL 18, Aspire 17, Angular 22, Entra External ID. Versions are
pinned in [`Directory.Packages.props`](Directory.Packages.props) (central package management) and
[`global.json`](global.json).

## Prerequisites (Windows)
- PowerShell 7, Git, GitHub CLI.
- Docker Desktop, running.
- .NET SDK from `global.json` (10.0.403, `rollForward: latestFeature`).
- Node.js 24 LTS (`.node-version`) and pnpm through Corepack (`corepack enable`). Never npm, yarn or npx.
- Aspire CLI as a .NET global tool, at the AppHost's Aspire version.

Details, the session script and the shells: [docs/dev-environment.md](docs/dev-environment.md).

## Quick start
```powershell
pwsh scripts/dev-session.ps1 -StartAspire   # PostgreSQL + api + web; prints the dashboard URL
# http://localhost:4200            (web app; proxies /api, /health and /alive to the Api)
# GET http://localhost:5217/health  (readiness, checks the database)
# GET http://localhost:5217/alive   (liveness)
# http://localhost:5217/scalar      (API docs, Development only)
pwsh scripts/dev-session.ps1 -Stop          # stops everything; the data volume is kept
```

## Docker Compose (the VPS shape, ADR-0008)
```powershell
pwsh scripts/compose-smoke.ps1      # builds both images, starts api + web + local PostgreSQL, checks it, compose down
pwsh scripts/compose-publish.ps1    # regenerates deploy/compose/docker-compose.yaml after an AppHost change
```
To run the stack yourself with real Entra values, see [deploy/compose/README.md](deploy/compose/README.md).

## Documentation
- [Planning baseline](docs/planning-baseline.md): product, domain rules, roadmap, risks.
- [Architecture decision records](docs/adr/README.md) (binding).
- [Decisions log](docs/decisions.md) (append-only).
- [Joint VPS deployment contract](docs/vps-joint-deploy-contract.md).
- [CI/CD](docs/ci-cd.md).
- [Docker Compose deployment](deploy/compose/README.md).
- [GitHub setup and Git workflow](docs/github-setup.md).

## License
[MIT](LICENSE).

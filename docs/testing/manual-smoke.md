# Manual smoke checklist

A short pass over the whole product, run before a release and after each deployment: locally under Aspire, in Docker
Compose with the release images, and on the VPS. Automated tests cover the rules; this checklist covers what only a
running environment shows.

- **[auto]**: an agent can run it (API calls with a development token, Compose, logs).
- **[owner]**: needs a person and a browser, or access to the VPS.

Before you start, note the environment, the branch or image SHA and the date. Locally, start with
`pwsh scripts/dev-session.ps1 -StartAspire -DevAuth` and get a token with
`Invoke-RestMethod -Method Post -Uri http://localhost:5217/dev/token -Body '{"user":"investor"}' -ContentType 'application/json'`
(`admin` for the catalog admin). The golden answers are in `tests/VestAlign.Api.IntegrationTests/RecommendationTests.cs`
(`GoldenCases`) and `AssessmentApi.cs` (`Balanced`).

Leave the development database as you found it: every instrument you touch ends active with its real prospectus
(re-fetch with `pwsh scripts/ingest-prospectuses.ps1 -Tickers <ticker>`, VA-R-025), and the smoke users' data is
deleted through "Your data" (`DELETE /api/v1/me`). Never upload a real prospectus by hand; use a synthetic PDF.

## Last run

**2026-12-08, Windows.** The owner ran Local L1–L13 and Compose C1–C6 against `main` at
`318717f253122ccd8661c25e5b9332331ef7b192`.

- **Findings:** two UI issues, both fixed by the PR "fix: readable dark-mode select options and aligned methodology
  tables".
  - `/catalog` (L6): in dark mode the native options of the *Asset class* and *Maximum risk* filters showed dark
    text on a dark popup.
  - `/methodology` (L10): the *Points* column of the per-question *Answer* | *Points* tables did not line up
    across questions.
- **After the fix, `[auto]` steps re-run on the PR branch:**
  - Local API L2–L5 and L7–L11: 16 of 16 pass.
  - L12: no answer codes, narrative, excerpt text or synthetic PDF text in the api logs, and SQL parameters show as
    `?`.
  - `compose-smoke.ps1` with the branch SHA: 22 of 22 PASS, then "compose stack down: yes" (C1, C2, C4).
  - `/health` and `/alive` through `web` answer 200 (C3). Only `web` publishes a host port, and only through
    `compose.local.yml` (C5).
- **After the fix, owner re-check:** L6 and L10 passed by hand in light and dark themes.
- **VPS V1–V8, 2026-12-09: all passed, owner-run** on `https://vestalign.marcosoria.dev` with `main` at
  `9e022e0c99dec877bbf2b415140ebe81691b5877` deployed by CI.
  - Machine evidence: `images.yml` run 48426010621, `deploy` job, `verify-release.ps1` **PASS (8/8)**: HTTP 301 to
    HTTPS, valid certificate, `/version.json` and `/api/v1/version` equal the SHA, `/health` and `/alive` 200,
    anonymous API call 401, CSP header present (V1, V5).
  - V1: also checked by the owner in the browser (certificate, redirect, security headers and CSP).
  - V2: Entra External ID sign-in on the real URL returns to the app without an AADSTS error.
  - V3: two machines got separate rate-limit partitions behind both proxies (Traefik, then `web`).
  - V4: an 11 MB upload as `admin` returns 413 ProblemDetails from the api. FinGuard R-74: a 9.0 MB prospectus
    upload went through Traefik in 1.96 s (VA-AR-002).
  - V5: see the 8/8 receipt above.
  - V6: daily dump of the `vestalign` database to off-site storage with a 7-day lock, freshness check 3/3; restore
    proven into `vestalign_verify` (tables present). **Still open:** the row-count comparison of the restore drill
    (FinGuard D-510..D-513, INF delta in `marcosoria-infra`).
  - V7: UptimeRobot checks `/health` through the public hostname every 5 minutes; green.
  - V8: api logs on the VPS are JSON lines only, with no answers, scores, narrative or excerpt text.

## Local (Aspire)

| # | Step | Expected result | Who |
| --- | --- | --- | --- |
| L1 | Sign in as `investor`, sign out, sign in as `admin`. Toggle the theme and reload; narrow the window to 320 px. | Each user lands on the home page; `admin` sees the Catalog admin badge. The theme survives a reload. The disclaimer banner is visible on every view, in both themes and at 320 px; nothing overlaps. | owner |
| L2 | Submit the five golden personas, then create each recommendation. | Profiles and rankings as in [baseline section 5](../planning-baseline.md): Conservative 1–2 y no primary pick, shortlist BSV, VTIP, VUSXX; Conservative 6–10 y VASIX + BND, VGIT, VTINX, BSV, VTIP; Moderate 3–5 y VSCGX + VTHRX, VWINX, BND, VGIT, VTINX; Balanced 6–10 y VBIAX + VOO, VTV, VUG, VT, VASGX; AggressiveGrowth >20 y VASGX + VEA, VOO, VTV, VUG, VT. | auto (API) + owner (UI) |
| L3 | Open the Balanced recommendation. | Summary (template paragraphs), the context paragraph with its label "Context written offline by an AI model (…) and reviewed, and where needed edited, by the author.", Investment Objective and Principal Risks excerpts with source links, and "Why not other funds?" with `Ineligible.*` reasons. | auto (API) + owner (UI) |
| L4 | "Similar funds" on the primary pick; one risk topic in "Explore further". | Up to 3 similar funds and up to 5 funds for the topic, each with an excerpt, only funds eligible in this recommendation. | auto (API) + owner (UI) |
| L5 | As `admin`, request the `investor`'s assessment, recommendation, similar funds and topic URLs. | 404 for all four. | auto |
| L6 | Catalog: filter by asset class and risk, sort, go to page 2, open an instrument, then "Back to the catalog". | Filters, sort and page are in the URL; the back link returns to the same filtered list. | owner (E2E covers it) |
| L7 | As `admin`, deactivate and activate an instrument through the API: without `If-Match`, with a stale `If-Match`, with the current `ETag`. As `investor`, try the same. | 428 `Instrument.VersionRequired`, 412 `Instrument.VersionMismatch`, then 204 and 204; the instrument ends active. `investor` gets 403. | auto |
| L8 | As `admin`, upload a synthetic PDF (the E2E helper `e2e/synthetic-pdf.ts`), then a file over 10 MB. | 201 `Created` (200 `Unchanged` for the same bytes again); the 11 MB file gets 413. Re-fetch the instrument's real prospectus afterwards. | auto |
| L9 | "Your data": delete as `investor`, then sign in again. | `DELETE /api/v1/me` 204; the old assessment URL is 404; `POST /api/v1/me` provisions a fresh user with an empty history. | auto (API) + owner (UI) |
| L10 | Signed out, open `/methodology`. | The questionnaire, scoring, caps and matching rules load without sign-in (`GET /api/v1/methodology` 200 anonymous). | auto (API) + owner (UI) |
| L11 | Call `GET /api/v1/meta` anonymously until it is refused (Development limit 300 per minute). | 429 ProblemDetails with code `RateLimit.Exceeded` and `Retry-After` in seconds. | auto |
| L12 | Search the api logs (`aspire logs api`, or the dashboard) for answer codes (`Y6_10`, `GROWTH_AND_INCOME`), narrative sentences ("Your risk profile is"), excerpt text ("seeks to track") and the synthetic PDF's title. | Nothing found. SQL commands show column names only; parameter values are masked as `?`. | auto |
| L13 | The footer and the attribution lines on the catalog, an instrument and a recommendation. | Vanguard attribution and the snapshot date are shown; "MIT License" and "Source on GitHub" open in a new tab. | owner |

## Compose (local images by SHA)

Build both images with the commit SHA and smoke-test them: `pwsh scripts/compose-smoke.ps1 -Sha (git rev-parse HEAD)`.
The stack uses placeholder Entra ids, so sign-in is not part of this section.

| # | Step | Expected result | Who |
| --- | --- | --- | --- |
| C1 | `compose-smoke.ps1 -Sha <sha>` | Every line PASS, then "compose stack down: yes". | auto |
| C2 | Release verification in the C1 output. | `/version.json` and `/api/v1/version` both return the SHA with `no-store`; both images carry it as `org.opencontainers.image.revision`. | auto |
| C3 | `/health` and `/alive` through `web`. | 200 each (C1 checks `/health`; `/alive` by hand). | auto |
| C4 | The api logs. | Every line is one JSON object; the startup lines for migrations, catalog import, embeddings import and the context catalog (5 entries, none dropped) are present. | auto |
| C5 | `docker compose ps` with `docker-compose.yaml` + `compose.local.yml`. | Only `web` publishes a host port, and only through `compose.local.yml`; `docker-compose.yaml` publishes none and has no Traefik labels and no `dokploy-network`. | auto |
| C6 | With real Entra values in `deploy/compose/.env` ([README](../../deploy/compose/README.md)), open `http://localhost:8080` and sign in. | Entra sign-in works; the questionnaire and a recommendation work end to end; every Api call goes to the same origin. | owner |

## VPS (after FinGuard's V3)

| # | Step | Expected result | Who |
| --- | --- | --- | --- |
| V1 | Open `https://vestalign.marcosoria.dev`. | Valid certificate, HTTP redirects to HTTPS, the security headers and CSP are present. | owner |
| V2 | Sign in with Entra External ID. | The real redirect URI `https://vestalign.marcosoria.dev` is registered; sign-in returns to the app without an AADSTS error. | owner |
| V3 | Call the Api from two machines and check the rate-limit partition (contract row 7). | The api sees each client's real IP behind the two proxies (Traefik, then `web`): limits are per client, not shared. | owner |
| V4 | Upload an 11 MB file as `admin` from Lima (FinGuard R-74). | 413 from the api with ProblemDetails, not a proxy error page; a synthetic PDF under 10 MB is accepted. | owner |
| V5 | `GET /version.json` and `GET /api/v1/version`. | Both equal the deployed full SHA. | owner |
| V6 | Backups of the shared PostgreSQL. | A recent backup of the `vestalign` database exists and the restore procedure is documented. | owner |
| V7 | The uptime monitor. | Green for `/health` through the public hostname. | owner |
| V8 | The api logs on the VPS. | JSON lines only; no answers, scores, narrative or excerpt text. | owner |

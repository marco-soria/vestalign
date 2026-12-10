# VestAlign — planning baseline

Source of truth for product scope, domain rules and the roadmap. `docs/decisions.md` records every change to it
(newest delta wins). Written 2026-12-05 (planning session 1).

## 1. Product

VestAlign is an educational investment suitability engine. A signed-in user answers a fixed questionnaire; VestAlign
computes a **risk profile** deterministically; it then matches the profile against a curated **instrument universe**
(a sample of Vanguard funds and ETFs with their summary prospectuses) and returns a **recommendation**: one primary
pick, a short ranked list, the reasons for each, citations from the prospectus, and a short narrative.

Inspired by, not compliant with: FINRA Rule 2111 / SEC Regulation Best Interest (customer investment profile:
age, financial situation, objectives, experience, time horizon, liquidity needs, risk tolerance) and MiFID II
Art. 25(2) with the ESMA suitability guidelines (knowledge and experience, financial situation including the ability
to bear losses, objectives including risk tolerance).

**Educational disclaimer (mandatory).** Every profile and recommendation response carries a `disclaimer` field and
every UI view shows a persistent banner:

> VestAlign is an educational demonstration. It does not provide investment, legal or tax advice and is not
> affiliated with or endorsed by The Vanguard Group. Fund data is a snapshot of public information and may be out
> of date.

Language: everything in the repo and the UI is English. The owner talks to the planner in Spanish.

## 2. Architecture (summary; ADRs are binding)

| Topic | Decision | ADR |
| --- | --- | --- |
| Style | Layered monolith, Clean Architecture: `Domain` ← `Application` ← `Infrastructure` / `Api` | 0001 |
| Core rule | Profile, eligibility, ranking and citations are deterministic; the model only adds one validated context paragraph | 0002 |
| Use cases | Custom mediator (commands, queries, pipeline behaviors), `Result<T>` for expected failures; no MediatR, no Wolverine | 0003 |
| Persistence | EF Core 10 + Npgsql; aggregate repositories for writes, read services with `AsNoTracking` for queries; `Application` has no EF Core reference | 0004 |
| Delivery | Local with Aspire, then the joint VPS deployment with FinGuard (contract v5, rows 1–16); no Azure hosting | 0005 |
| Identity | Entra External ID, own tenant `vestalignid`; data owned by the user (no tenants); `Catalog.Admin` app role | 0006 |
| Instruments | Curated manifest + summary prospectus ingestion from an allow-listed host; citations by prospectus section, no retrieval model | 0007 |
| Deployment shape | Aspire publishes Compose; nginx entry container `web` and api image on GHCR; no host ports, fixed subnet `10.90.0.0/24` | 0008 |
| Semantic exploration | pgvector with embeddings computed offline and shipped as a seed; similar instruments (top 3 by centroid cosine distance) and risk topics (top 5 by closest chunk), scoped to the funds eligible in a recommendation and active now, exact queries, rank only, computed on request and never stored; never changes the profile, eligibility or ranking | 0009 |
| Context paragraph | One paragraph per kind of primary fund (asset class or none), written offline by a local model, validated, reviewed and where needed edited by the author, embedded in the Api; no model at runtime | 0010 |

Documentation rules: an accepted ADR's sections are never rewritten. When a brief deviates from an ADR's decision,
the same PR adds a dated entry (`YYYY-MM-DD — VA-D-xxx: what is now true (Brief #n)`) to the ADR's `## Amendments`
section and sets its status to `Accepted, amended`. A change of substance gets a new ADR; the old one becomes
`Superseded by ADR-00xx` (whole) or gets an amendment pointing to it (part). ADRs stay at decision level: HTTP verbs,
mechanisms and file layouts belong in briefs and deltas. The last brief of each phase reconciles the ADRs and this
baseline.

Solution layout:
```
src/backend/
  VestAlign.AppHost/            Aspire orchestration (PostgreSQL with pgvector image, api, web)
  VestAlign.ServiceDefaults/    OpenTelemetry, health checks, resilience
  VestAlign.Domain/             entities, value objects, domain services, domain events, Result/Error; no dependencies
  VestAlign.Application/        use cases (Features/<Area>/<UseCase>), ports, mediator, behaviors
  VestAlign.Infrastructure/     EF Core DbContext, migrations, repositories, read services, PDF extraction, narrators, cache
  VestAlign.Api/                Minimal API endpoints (/api/v1), auth, ProblemDetails, rate limiting, OpenAPI + Scalar
src/frontend/vestalign-web/     Angular 22 SPA (pnpm), served by the nginx entry container
tests/
  VestAlign.Domain.UnitTests/  VestAlign.Application.UnitTests/  VestAlign.Infrastructure.UnitTests/
  VestAlign.Api.IntegrationTests/  VestAlign.ArchitectureTests/  VestAlign.AppHost.Tests/
```

## 3. Risk profile (Phase 1)

### 3.1 Questionnaire v1
Single choice only, stored as option codes. Every question has a stable code; options carry points 0–4. The
questionnaire and its scoring table are one versioned **Suitability Policy** (`policy_version`, starting at `1`);
every assessment stores the version it used and a snapshot of its answers. No free text, no amounts, no birth date:
data minimization.

**Capacity (objective)**

| Code | Question | Options (points) |
| --- | --- | --- |
| `C1_HORIZON` | When do you expect to withdraw most of this money? | `LT1` <1 year (0), `Y1_2` 1–2 (1), `Y3_5` 3–5 (2), `Y6_10` 6–10 (3), `Y11_20` 11–20 (4), `GT20` >20 (4) |
| `C2_EMERGENCY_FUND` | Months of essential expenses covered by cash savings outside this investment? | `NONE` (0), `LT3` (1), `M3_6` (3), `GT6` (4) |
| `C3_SHARE_OF_ASSETS` | Share of your investable assets (excluding your home) that this investment represents? | `GT75` (0), `P50_75` (1), `P25_50` (3), `LT25` (4) |
| `C4_INCOME_STABILITY` | How stable is your income over the next years? | `NONE_OR_UNCERTAIN` (0), `VARIABLE` (1), `STABLE` (3), `VERY_STABLE` (4) |
| `C5_LIQUIDITY_NEED` | Will you need part of this money for a known expense before your horizon? | `MORE_THAN_HALF` (0), `LESS_THAN_HALF` (2), `NO` (4) |

**Tolerance (subjective, closed choices)**

| Code | Question | Options (points) |
| --- | --- | --- |
| `T1_DRAWDOWN_REACTION` | If this investment lost 20% in one year, you would… | `SELL_ALL` (0), `SELL_SOME` (1), `HOLD` (3), `BUY_MORE` (4) |
| `T2_PRIMARY_GOAL` | Your main goal for this money? | `PRESERVE` (0), `INCOME` (1), `GROWTH_AND_INCOME` (3), `LONG_TERM_GROWTH` (4) |
| `T3_RANGE_CHOICE` | Which one-year range of outcomes (hypothetical, illustrative) would you accept? | `A` best +6% / worst −2% (0), `B` +12% / −8% (1), `C` +20% / −16% (3), `D` +30% / −28% (4) |
| `T4_LOSS_EXPERIENCE` | Have you held investments through a fall of 15% or more? | `NEVER_INVESTED` (0), `NO_SUCH_FALL` (1), `YES_SOLD` (1), `YES_HELD` (4) |
| `T5_KNOWLEDGE` | Which statement best describes your investing knowledge? | `NONE` (0), `BASIC` stocks vs bonds (1), `GOOD` diversification and fees (3), `ADVANCED` (4) |

### 3.2 Scoring (deterministic, pure domain code)
1. `CapacityScore` = sum of C1..C5 points × 100 / 20; `ToleranceScore` = sum of T1..T5 × 100 / 20. Integers 0–100
   (`RiskScore` value object; integer arithmetic, no rounding ambiguity).
2. Score → level: 0–24 `Conservative`, 25–49 `Moderate`, 50–74 `Balanced`, 75–100 `AggressiveGrowth`.
3. **Capacity caps** (applied to the capacity level, each recorded as a reason code):
   - `C1_HORIZON = LT1` → at most `Conservative` (`Cap.HorizonUnderOneYear`)
   - `C1_HORIZON = Y1_2` → at most `Moderate` (`Cap.HorizonUnderThreeYears`)
   - `C1_HORIZON = Y3_5` → at most `Balanced` (`Cap.HorizonUnderSixYears`)
   - `C2_EMERGENCY_FUND = NONE` → at most `Moderate` (`Cap.NoEmergencyFund`)
   - `C5_LIQUIDITY_NEED = MORE_THAN_HALF` → at most `Conservative` (`Cap.HighLiquidityNeed`)
4. **Final profile = min(capacity level, tolerance level).** Capacity always caps tolerance (ESMA: risk tolerance
   does not replace the ability to bear losses).
5. **Consistency notice:** when the tolerance level is two or more levels above the capped capacity level, the
   result carries `Notice.ToleranceExceedsCapacity` (educational text, no effect on the profile).
6. The result stores: both scores, both levels, applied caps, the binding axis (`Capacity`, `Tolerance` or `Both`),
   notices, `policy_version`, and the horizon band (needed by eligibility).

Profile parameters (part of the policy):

| Profile | Max instrument risk (Vanguard 1–5) | Target equity share |
| --- | --- | --- |
| Conservative | 2 | 20% |
| Moderate | 3 | 40% |
| Balanced | 4 | 60% |
| AggressiveGrowth | 5 | 80% |

**Tests that prove it:** unit tests per question table and per cap; boundary tables at every score edge (24/25,
49/50, 74/75; all-minimum = 0, all-maximum = 100); property test "final ≤ capacity level"; a golden set of ~12
personas with expected profile, caps and notices; integration test through HTTP: submit → 201 with the profile,
another user gets 404 on that assessment (ownership isolation); architecture test: `Domain` has no dependencies.

### 3.3 Assessments
- An assessment is submitted in one request (all answers), validated (every question answered once, known codes,
  current policy version), scored, and stored **immutable**. A user can take it again; the latest completed one is
  the current profile. History is paged.
- Answers are personal financial data: never logged, never sent to a model, never exported in telemetry.
- A user can delete all their assessments, profiles and recommendations (`DELETE /api/v1/me`, VA-D-369, Phase 5).

## 4. Instrument universe (Phase 2)

- Seed: `samples/instruments/vanguard-sample-2026-12-05.json`, 37 Vanguard funds and ETFs (5 at risk 1, 6 at 2, 7
  at 3, 13 at 4, 6 at 5) covering money market, short and core bonds, long Treasuries, allocation funds
  (LifeStrategy, Wellesley, Wellington, Balanced Index), Target Retirement, broad US and international equity,
  factor and dividend ETFs, real estate, sectors and emerging markets. See `samples/instruments/README.md`.
- The manifest is imported at startup (after migrations, under the advisory lock): the newest snapshot shipped with
  the Api, upsert by ticker; an admin's `IsActive` is kept; instruments missing from a newer snapshot are
  deactivated, never deleted (VA-D-155, VA-D-156).
- Attributes from Vanguard: ticker, fund id, name, vehicle, style/type/category, expense ratio (+ as-of date), risk
  level 1–5, minimum initial investment, inception date, URLs.
- Attributes from VestAlign (versioned **catalog policy**): `horizonClass` → minimum horizon in years:
  `Cash` 0, `ShortTermBond` 1, `CoreBond` 3, `ConservativeAllocation` 3, `LongTermBond` 5, `ModerateAllocation` 5,
  `BroadEquity` 5, `TargetDate` (special rule, 3.2 below), `ConcentratedEquity` 7. `equitySharePercent` only for fixed
  policy allocation funds.
- Signed-in users browse the catalog (list with asset-class and maximum-risk filters, sort, paging) and each
  instrument's details and prospectus status. There is no public catalog page in this version (VA-D-159).
- Admin (`Catalog.Admin` role) can activate or deactivate an instrument with explicit actions, not a generic update.
  Optimistic concurrency with `xmin`: the instrument's `ETag` is its version; an action without `If-Match` is `428`,
  with a stale one `412`. Already in the target state is a success without a write. A change invalidates the cached
  active catalog (Brief #13).
- Admin can **ingest an instrument's summary prospectus** from the detail page:
  - fetched only from the instrument's manifest URL (a request never names a URL) and only from
    `personal1.vanguard.com` (SSRF guard: https, no redirects, every resolved address public, 30 s, 10 MB,
    `application/pdf` and a PDF signature), or uploaded as a PDF of up to about 10 MB (VA-D-181, VA-D-182, VA-D-187);
  - text extracted with a PDF library; split into the standard Form N-1A summary sections (Investment Objective, Fees
    and Expenses, Portfolio Turnover, Principal Investment Strategies, Principal Risks, Annual Total Returns,
    Investment Advisor, Portfolio Managers, Purchase and Sale of Fund Shares, Tax Information, Payments to Financial
    Intermediaries); missing sections are reported, never a failure;
  - the PDF itself is not stored: a document keeps its SHA-256, page count, source, ingestion time and sections
    (VA-D-179). One current document per instrument: a new hash becomes current, older documents are kept for
    citations, the same hash is `Unchanged`, an older hash is `Reinstated` (VA-D-180, VA-D-192);
  - section text is admin-only; outside the admin endpoint, excerpts are public only through the owner's
    recommendation (citations, Brief #15).
- PDFs and prospectus text are never committed to the repo. Tests use a synthetic prospectus written for the tests.

## 5. Recommendation (Phase 3)

Input: the current assessment (profile, horizon band, policy version) and the active catalog. Output stored as an
immutable **recommendation snapshot** (instrument attributes copied, catalog policy version, suitability policy
version), so history stays reproducible after the catalog changes.

1. **Eligibility** (every rule recorded per instrument as pass/fail reason codes):
   - `Active` and not closed;
   - `vanguardRiskLevel ≤ profile.MaxRiskLevel`;
   - `minHorizonYears(horizonClass) ≤ horizonBand.LowerBoundYears` (`LT1` = 0, `Y1_2` = 1, `Y3_5` = 3, `Y6_10` = 6,
     `Y11_20` = 11, `GT20` = 21);
   - `TargetDate`: eligible only when `targetYear − currentYear` falls inside the user's horizon band (band `GT20` has
     no upper bound); the current year comes from `TimeProvider`.
2. **Primary pick**: among eligible instruments with `equitySharePercent`, the one closest to the profile's target
   equity share; ties: lower expense ratio, then ticker. None eligible → no primary pick (stated, not an error).
3. **Shortlist** (up to 5, excluding the primary pick): sort eligible instruments by diversification (instruments of
   horizon class `ConcentratedEquity` — sectors, small cap, emerging markets, real estate — after all others), then
   risk distance (`MaxRiskLevel − riskLevel`, ascending), then expense ratio, then ticker; keep at most one instrument
   per `vanguardCategory`.
4. **Reasons**: fixed reason codes with parameters (e.g. `Eligible.RiskWithinProfile(3, 3)`,
   `Eligible.HorizonCovered(5, 6)`, `Ranked.LowCost(0.03)`), rendered by the template.
5. **Citations** (citation policy v1, version stored per recommendation): for the primary pick and each shortlisted
   instrument, the `Investment Objective` and `Principal Risks` sections, in that order, of the prospectus document
   that was current when the recommendation was created. Built at creation and stored in the snapshot; a prospectus
   ingested later never changes it. Each citation carries the section, a status code, the excerpt, `truncated`, the
   document (id, hash prefix, ingestion time, page count, source: fetched URL or `Uploaded`) and the summary
   prospectus link. No search and no model are involved.
   - **Excerpt rule** (limit 500 characters): collapse whitespace runs and join a word hyphenated across a line break
     (only when the hyphen ends a line); keep the text whole when it fits; otherwise cut at the last sentence end
     (`. `, `? `, `! `) at or before the limit when that keeps at least 200 characters, else at the last space before
     the limit, and append `…` (at most 501 characters) with `truncated: true`. Never cut inside a word, except a
     single token longer than the limit, cut at the limit without splitting a surrogate pair.
   - **Statuses**: `Citation.Included`; `Citation.ProspectusNotIngested` (no document captured: the link only);
     `Citation.SectionMissing` (the document lacks that section).
   - Recommendations created before citations have `citations: null` and `Notice.CitationsUnavailable`.
6. **Reason codes** (final for Phase 3; parameters are named invariant-culture strings in ordinal key order):
   `Eligible.RiskWithinProfile` / `Ineligible.RiskAboveProfile` (`risk`, `max`); `Eligible.HorizonCovered` /
   `Ineligible.HorizonTooShort` (`minYears`, `bandLowerBound`); `Eligible.TargetDateInWindow` /
   `Ineligible.TargetDateOutsideWindow` (`yearsToTarget`, `band`); `Ranked.EquityShareMatch` (`share`, `target`);
   `Ranked.LowCost` (`expenseRatio`); `Ranked.RiskDistance` (`distance`); `Ranked.Diversified`; `Ranked.Concentrated`;
   `Ranked.CategoryAlreadyRepresented`; `Ranked.ShortlistFull`; notices `Notice.NoPrimaryPick` and
   `Notice.CitationsUnavailable`. Every eligible instrument that is not recommended ends its outcome with
   `Ranked.CategoryAlreadyRepresented` or `Ranked.ShortlistFull`. The primary pick's category does not count against
   the one-per-category rule. `409 Catalog.NotImported` before the first catalog import.
7. **Published rules**: `GET /api/v1/methodology` carries `matching`: the catalog policy version, every horizon class
   with its minimum years (null for target-date funds), the target-date rule (`yearsToTargetWithinBand`), the ranking
   order as criterion codes (primary: `EquityShareDistance`, `ExpenseRatio`, `Ticker`; shortlist: `DiversifiedFirst`,
   `RiskDistance`, `ExpenseRatio`, `Ticker`; size 5), the citation policy (version, sections, excerpt limit, statuses)
   and every reason code with its parameter names. The SPA's text catalog is checked against it.
8. **UI flow**: the result page offers "See matching funds" (`POST`, then `/assessments/{id}/recommendation`); opening
   that URL calls `GET` and offers the same button on 404. The page shows the profile header, notices first, the
   primary pick and the numbered shortlist with reasons and citations (excerpts as plain text in a `blockquote`,
   "(shortened)" when truncated, source line and PDF link), a closed "Why not other funds?" panel with every other
   evaluated instrument and the counts, then the attribution and the disclaimer. Reason texts and number formatting
   (percentages with two decimals, years as integers) live in the SPA; an unknown code or a missing parameter renders a
   neutral fallback.

**Tests:** eligibility table per rule; ranking golden cases per profile, computed from the 2026-12-05 seed with
current year 2026 (dry run in planning session 1):

| Profile, horizon | Primary pick | Shortlist |
| --- | --- | --- |
| Conservative, 1–2 y | none (no allocation fund covers 1 year) | BSV, VTIP, VUSXX |
| Conservative, 6–10 y | VASIX | BND, VGIT, VTINX, BSV, VTIP |
| Moderate, 3–5 y | VSCGX | VTHRX, VWINX, BND, VGIT, VTINX |
| Balanced, 6–10 y | VBIAX (beats VSMGX on cost) | VOO, VTV, VUG, VT, VASGX |
| AggressiveGrowth, >20 y | VASGX | VEA, VOO, VTV, VUG, VT |

Also: target-date window cases with a fake clock; integration test with the seed loaded in
Testcontainers; snapshot unchanged after the catalog changes.

## 6. Narrative (Phase 4)

Same lesson as FinGuard ADR-0015 (a small local model stated wrong statuses while passing number checks):
- `TemplateNarrator` (Application, pure, invariant culture) writes the whole narrative from the stored assessment
  profile and recommendation snapshot: a profile paragraph (profile and horizon, binding axis, applied caps,
  `Notice.ToleranceExceedsCapacity`) and a match paragraph (eligible of evaluated funds and the snapshot date, the
  primary pick and its stock share against the target, `Notice.NoPrimaryPick`, the shortlist size). Per-fund reasons
  stay in the SPA's lists. Rendered on read with the template version stored on the recommendation; templates are
  versioned in code and never edited once shipped. `RecommendationResponse.narrative` is
  `{ templateVersion, paragraphs, context }`; the response's `disclaimer` is shown with it (Brief #19, ADR-0002
  amendment).
- One optional context paragraph, **precomputed offline** (ADR-0010, Brief #20; supersedes the runtime
  `IContextNarrator` and its background worker planned here). Keyed by the asset class of the primary pick or `None`
  (5 keys); the profile never reaches the model. A development-only tool (`-WithAi`, `qwen2.5:7b` pinned by digest)
  writes a draft from prompt v4 (a fixed description per kind of fund), the validator rejects digits, tickers, fund
  names, the brand, profile words by stem, markup, advice words and `investor(s)`, and the author reviews and may edit
  every paragraph. The Api embeds the reviewed catalog and returns `narrative.context` as
  `{ text, model, catalogVersion, reviewedOn }` or `null`; no model, key or extra memory in any deployment.
  Runbook: `docs/runbooks/context-catalog.md`.

## 7. Roadmap

A brief is one PR. Briefs are numbered in VestAlign's own sequence. Target: ready for the joint deployment in about
four to five weeks.

| Phase | Briefs | Status |
| --- | --- | --- |
| 0 Foundations | #1 hygiene · #2 skeleton · #3 SPA · #3a theme toggle · #4 test stack · #5 building blocks · #6 identity · #7 Compose readiness | Done |
| 1 Risk profile | #8 suitability domain · #9 assessments API · #10 questionnaire, result, history, methodology + E2E | Done |
| 2 Instruments | #11 catalog model + import · #11a docs reconciliation · #12 prospectus ingestion · #13 catalog UI, admin actions, bundle-size investigation | Done |
| 3 Recommendation | #14 eligibility + ranking + snapshot · #15 citations · #16 recommendation UI | Done |
| 3b Semantic exploration | #17 offline chunk-embedding tool + seed import · #18 similar instruments + risk topics | Done (ADR-0009) |
| 4 Narrative | #19 template narrator · #20 precomputed context paragraph | Done (ADR-0010) |
| 5 Readiness | #21 hardening, data deletion, JSON logs, memory, status table rows 1–16 · #22 README, architecture overview, manual smoke, close-out | Done |
| 6 Joint VPS | FinGuard's V1–V3 briefs (shared proxy, database bootstrap, deployment); VestAlign's part is configuration only · V3 Part A3 CI deploy · #23 close-out | Done (live, VPS smoke V1–V8 passed 2026-12-09) |

Cut order if time runs short: nothing left to cut (the context paragraph shipped with #20, the risk-topic explorer with
#18).

## 8. Verified facts (2026-12-05, rechecked against the repository 2026-12-09)

| Area | Finding | Source |
| --- | --- | --- |
| Angular | v22 released June 2026; Angular moved to a 12-month major cycle, v23 targeted for June 2027. Stay on 22 | angular.love, ecorpit.com |
| PostgreSQL + pgvector | Official image tags `pgvector/pgvector:pg18-trixie` / `pg18-bookworm`; pin by digest at scaffold time | pgvector Docker docs (via pgedge mirror) |
| EF Core vector | `Pgvector.EntityFrameworkCore` 0.3.0 supports EF Core 9 and 10 (needed from Phase 3b, ADR-0009) | nuget.org |
| Architecture tests | `NetArchTest.Rules` last release 1.3.2 (2021); use `TngTech.ArchUnitNET` (same as FinGuard) | nuget.org |
| GitHub | Rulesets and branch protection are available for public repositories on GitHub Free | docs.github.com |
| Vanguard data | Public fund list exposes risk level 1–5, expense ratio + date, minimum, category; summary prospectus at `personal1.vanguard.com/pub/Pdf/sp<fundId>.pdf` | Read in the browser, 2026-12-05 |
| FinGuard stack | .NET SDK 10.0.403, Aspire 17.0.0 (`Aspire.Hosting.Docker` 17.0.0), Npgsql EF 10.0.4, Scalar 3.3.0, xUnit v3, Testcontainers 4.17.0 | FinGuard `Directory.Packages.props`, `global.json` |

Versions are re-resolved by Brief #1 with `scripts/Get-LatestNuGetVersion.ps1`; stable only.

## 9. Risks

- **VA-R-001** Superseded by VA-R-005. Shared PostgreSQL image: VestAlign needs pgvector only for the optional
  phase. The joint server should run `pgvector/pgvector:pg18-*` (a superset of `postgres:18`). Raise as a contract
  amendment in the FinGuard project.
- **VA-R-002** Vanguard data and URLs change (fund renames already happened, e.g. "Morningstar" index names).
  The seed is a dated snapshot; ingestion fails gracefully on 404.
- **VA-R-003** PDF section splitting depends on headings; tolerate missing sections and test with two layouts.
- **VA-R-004** Superseded by VA-D-031. Schedule: about a month to readiness; the optional pgvector phase and the
  context narrator are first to cut.
- **VA-R-005** The shared VPS PostgreSQL **must** run `pgvector/pgvector:pg18-*` (pinned by digest); amendment request
  VA-AR-001 is required, not conditional (ADR-0009).
- **VA-R-008** (open) The Aspire version is held at 17.0.0. Move VestAlign, FinGuard and the shared Aspire CLI to
  17.0.1 or later together, before the joint V1 brief.
- **VA-R-019** (closed by Brief #13) The initial bundle was over the 500 kB warning budget (507 kB raw). The shell's
  tooltip pulled the CDK overlay, and every piece the lazy pages share with it, into the initial chunk; without it
  the initial bundle is 454 kB raw with the catalog pages added. Budget unchanged.
- **VA-R-024** (closed by Brief #16) Coming back from a catalog detail page reset the list. Filters, sort and page now
  live in the URL (`/catalog?assetClass=&maxRisk=&sort=&page=&inactiveOnly=`), so the browser's back restores them.
- **VA-R-027** (open, accepted) The evaluation year is the UTC year: in the hours around New Year a user west of UTC
  gets next year's target-date window.

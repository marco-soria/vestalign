# Brief #14 — Recommendation engine: eligibility, ranking and immutable snapshots

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`; Docker Desktop running):
1. `git switch main; git pull --ff-only`. This file is in `docs/briefs/` (committed on the branch).
2. `claude` → `Read docs/briefs/brief-14-eligibility-ranking.md and execute it. Present your plan first and wait for my approval.`

| Item | Value |
| --- | --- |
| Branch | `feat/recommendation-engine` |
| PR title (exact, becomes the squash commit) | `feat: add deterministic eligibility, ranking and recommendation snapshots` |
| Phase | 3 Recommendation (first brief) |

---

## Goal
For a completed assessment, VestAlign evaluates every active instrument against the profile (eligibility with reason
codes), picks a primary instrument and a shortlist of up to five (ranking with reason codes), and stores the result as
an immutable recommendation snapshot. Pure domain rules, persisted and exposed through the API. No citations (#15) and
no UI (#16).

## Context
- Binding: `planning-baseline.md` section 5 (rules and golden cases), ADR-0002, ADR-0003 (with amendments), ADR-0004,
  `AGENTS.md`, `.claude/rules/*` (suitability-domain rules apply to the recommendation domain too), `decisions.md`
  (VA-D-013; Brief #8: reason codes, no sentences in the domain; Brief #11: `CatalogPolicies.V1`, `ICatalogCache`).
- Inputs already in place: `Assessment` with `ProfileSnapshot` (profile, horizon band, parameters, policy version);
  `Instrument` + `CatalogPolicies.V1`; current prospectus document per instrument (#12).
- Planning decisions for this brief (record them in the delta):
  - **Created on request, not by the domain event.** `POST /api/v1/assessments/{id}/recommendation` creates it once
    (201) and returns the existing one afterwards (200); `GET` only reads. Same pattern as `POST /me`. Rationale: a
    failure after the assessment commit cannot leave a half state; `AssessmentCompleted` stays available for later use.
  - **One recommendation per assessment.** It is never recomputed; a user who wants a new one takes the questionnaire
    again. The snapshot records the catalog snapshot date, both policy versions and the evaluation year.
  - **Every active instrument's outcome is stored** (pass/fail reason codes), so the UI can answer "why not X?".
    Inactive instruments are not evaluated; their count is stored.
  - **The snapshot copies instrument attributes** (ticker, name, vehicle, asset class, category, risk level, expense
    ratio and its date, horizon class, minimum horizon, equity share, target year) **and the current prospectus
    document id** (nullable), which #15 uses for citations.
  - **The evaluation year comes from `TimeProvider`** at creation and is stored; the domain receives it as a value.

## Environment rules
Never push; no new packages expected; `-Snapshot` first, `-Stop` last.

## Tasks

### 1. Branch
`git switch -c feat/recommendation-engine`; commit this brief (`docs: add Brief #14`) unless it is already on `main`.

### 2. Domain (`VestAlign.Domain/Recommendations/`)
- `EligibilityEvaluator` (pure): inputs = profile parameters, horizon band, catalog policy, evaluation year, active
  instruments; output per instrument = eligible yes/no + reason codes with parameters:
  - risk: `Eligible.RiskWithinProfile(risk, max)` / `Ineligible.RiskAboveProfile(risk, max)`;
  - horizon: `Eligible.HorizonCovered(minYears, bandLowerBound)` / `Ineligible.HorizonTooShort(minYears, bandLowerBound)`;
  - target date: `Eligible.TargetDateInWindow(yearsToTarget, band)` / `Ineligible.TargetDateOutsideWindow(yearsToTarget, band)`
    (replaces the horizon rule for `TargetDate`; `GT20` has no upper bound).
  An instrument is eligible only when every rule passes; all rule outcomes are recorded either way.
- `Ranker` (pure): primary pick among eligible instruments with an equity share, closest to the target share, then
  lower expense ratio, then ticker → reasons `Ranked.EquityShareMatch(share, target)`, `Ranked.LowCost(expenseRatio)`.
  Shortlist (≤ 5, primary excluded): non-concentrated before `ConcentratedEquity`, then risk distance, expense ratio,
  ticker; one per `vanguardCategory` → reasons `Ranked.Diversified` or `Ranked.Concentrated`,
  `Ranked.RiskDistance(distance)`, `Ranked.LowCost(expenseRatio)`; skipped because of the category rule →
  `Ranked.CategoryAlreadyRepresented` on that instrument's outcome. No primary → `Notice.NoPrimaryPick`.
- `Recommendation` aggregate: id, owner id, assessment id, created at, evaluation year, suitability policy version,
  catalog policy version, catalog snapshot date, profile, primary pick (instrument snapshot + reasons, nullable),
  shortlist (ordered instrument snapshots + reasons), outcomes (all evaluated instruments), counts (evaluated,
  eligible, inactive skipped), notices. No mutators.

### 3. Application (`Features/Recommendations/`)
- Ports: `IRecommendationRepository`, `IRecommendationReadService`; reuse `ICatalogCache` (active catalog) and the
  prospectus read port for the current document id per instrument.
- `CreateRecommendation` (command): load the assessment of the current user (404 `Assessment.NotFound` otherwise);
  existing recommendation → return it with `Existing`; else evaluate, rank, store → `Created`.
- `GetRecommendation` (query): by assessment id and owner; 404 `Recommendation.NotFound`.

### 4. Infrastructure
Migration `AddRecommendations`: `vestalign.recommendations` (`id`, `owner_id`, `assessment_id` unique FK, `created_at`,
`evaluation_year`, policy versions, `catalog_snapshot_date`, `profile`, `primary_ticker` nullable, `details` jsonb with
primary, shortlist, outcomes, counts and notices). Unique `assessment_id` enforces one per assessment (a concurrent
second create reads the existing row). Repository and read service filter by `owner_id`.

### 5. Api (`Endpoints/RecommendationEndpoints.cs`)
| Method and route | Policy | Result |
| --- | --- | --- |
| `POST /api/v1/assessments/{id}/recommendation` | signed in, rate `assessments` | 201 + `Location` (created) / 200 (existing); 404 for a missing or foreign assessment |
| `GET /api/v1/assessments/{id}/recommendation` | signed in, `reads` | 200; 404 `Recommendation.NotFound` |

Response: `id`, `assessmentId`, `createdAt`, `profile`, `evaluationYear`, `policyVersions`, `catalogSnapshotDate`,
`primary` (instrument snapshot + reason codes, or null), `shortlist`, `notices`, `counts`, `outcomes` (ticker, eligible,
reason codes), `attribution`, `disclaimer`. Codes only, no sentences (ADR-0002, Brief #9 rule).

## Acceptance criteria
- [ ] The five golden cases in baseline section 5 pass with evaluation year 2026 (data-driven, the table referenced
      in a comment): primary and shortlist in order.
- [ ] Target-date window with a fake clock: `VTHRX` eligible for band `Y3_5` in 2026 and 2027, not in 2029 (1 year to
      target); `VFORX` (2040) eligible for `Y11_20` in 2026; `VFIFX`/`VTTSX` for `GT20`.
- [ ] A deactivated instrument is not evaluated, and existing snapshots are unchanged after the catalog changes
      (deactivate a recommended instrument, read the old recommendation: same content).
- [ ] Second `POST` returns 200 with the same id; two concurrent first `POST`s create one row.
- [ ] Ownership: user B gets 404 for user A's assessment recommendation (POST and GET).
- [ ] Build 0 warnings; all tests green locally and in CI; `-Stop` → "Still running: none".

## Tests
- **Unit (Domain):** eligibility table per rule (risk at, below and above the maximum; horizon at the boundary;
  target-date window edges including `GT20`); ranker (equity-share ties broken by cost then ticker, concentrated last,
  category rule, fewer than five eligible, none eligible, no allocation fund eligible → no primary); golden cases;
  property: every recommended instrument is eligible, the primary is never in the shortlist, shortlist categories are
  distinct, results are deterministic.
- **Unit (Application):** create (created, existing, foreign assessment, empty catalog), prospectus document id copied
  when present and null when not.
- **Integration (HTTP, Testcontainers, seed loaded):** golden cases through HTTP using personas whose profile and band
  match each case (choose them from Brief #8 or build new answer sets; list them in the test); idempotency and
  concurrency; ownership; snapshot immutability after a catalog change; attribution and disclaimer present.
- **Architecture:** the recommendation domain depends on nothing outside Domain.

## Rules to respect
`AGENTS.md`, `.claude/rules/*`, ADR-0002, ADR-0003, ADR-0004. English everywhere. Answers never logged; log only ids,
counts and the primary ticker.

## Out of scope
Citations and excerpts (#15), UI (#16), narrative (Phase 4), similar instruments (Phase 3b), recomputing a
recommendation, model involvement of any kind.

## Commit plan (no push)
1. `docs: add Brief #14` (if not on `main`)
2. `feat: add the eligibility evaluator with reason codes`
3. `feat: add the ranker for the primary pick and shortlist`
4. `feat: add the recommendation aggregate, persistence and migration`
5. `feat: add recommendation create and read endpoints`
6. `test: add golden ranking cases, target-date windows and snapshot immutability tests`
7. `docs: add Brief #14 decisions delta` (last; include the planning decisions above; amend an ADR only if a decision
   in it changes)

## Pull request
Body in `.git/vestalign-pr-body.md` following the template; test counts and the golden-case table with results. Title
exactly as in the header.

## Report back
Plan versus result, deviations, test counts, Close-out block with the owner's commands (push, `gh pr create` with the
exact title and body file, then `git switch main; git pull --ff-only; git branch -D feat/recommendation-engine`), and
the Decisions delta already committed.

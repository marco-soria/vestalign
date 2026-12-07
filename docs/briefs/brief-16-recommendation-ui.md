# Brief #16 — Recommendation UI, matching rules on the methodology page, catalog list state in the URL, Phase 3 close-out

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`; Docker Desktop running):
1. `git switch main; git pull --ff-only`. This file is in `docs/briefs/` (committed on the branch).
2. `claude` → `Read docs/briefs/brief-16-recommendation-ui.md and execute it. Present your plan first and wait for my approval.`

| Item | Value |
| --- | --- |
| Branch | `feat/recommendation-ui` |
| PR title (exact, becomes the squash commit) | `feat: add the recommendation page with reasons, citations and the why-not view` |
| Phase | 3 Recommendation (last brief: includes the phase close-out) |

---

## Goal
After an assessment, the user asks for recommendations and sees the primary pick, the shortlist, why each instrument
was chosen, prospectus citations, and why other funds were not chosen. The methodology page explains the matching
rules from the API. The catalog list keeps its filters, sort and page in the URL (VA-R-024). Phase 3 closes with the
documentation reconciliation (VA-D-175).

## Context
- Binding: `AGENTS.md`, `.claude/rules/frontend.md`, `.claude/rules/testing.md`, `docs/planning-baseline.md` section 5,
  ADR-0002, `docs/decisions.md` (Brief #14: reason codes incl. `Ranked.ShortlistFull` and
  `Ranked.CategoryAlreadyRepresented`, parameters as strings in ordinal key order, `Catalog.NotImported`; Brief #15:
  citation statuses, `Notice.CitationsUnavailable`, excerpt limit; Brief #13: VA-R-024, VA-R-025).
- API: `POST`/`GET /api/v1/assessments/{id}/recommendation`, `GET /api/v1/methodology`, catalog endpoints.
- Planning decisions for this brief (record them in the delta):
  - **The methodology endpoint publishes the matching rules too**: profile parameters (already there), the catalog
    policy (horizon class → minimum years, the target-date window rule), the ranking order, the citation policy
    (sections, limit) and the list of recommendation reason codes with their parameter names. The SPA's text catalog is
    checked against this list (same pattern as Brief #10).
  - **Reason texts with parameters live in the SPA** (`core/recommendations/reason-text.ts`), e.g.
    `Eligible.RiskWithinProfile` → "Risk level {risk} of 5 is within your maximum of {max}." Numbers are formatted in the
    SPA (percentages with two decimals, years as integers). An unknown code or a missing parameter renders a neutral
    fallback, never a crash.
  - **Excerpts are rendered as plain text** inside `<blockquote>` with a visible source line and link; never as HTML.
  - **The recommendation is requested explicitly** by a button on the result page ("See matching funds"), which calls
    `POST` and then shows `/assessments/:id/recommendation`. Opening that URL directly calls `GET`; on 404 it offers the
    same button.

## UI texts (exact, add to the catalog)
| Code | Text |
| --- | --- |
| `Eligible.RiskWithinProfile` | Risk level {risk} of 5 is within your maximum of {max}. |
| `Ineligible.RiskAboveProfile` | Risk level {risk} of 5 is above your maximum of {max}. |
| `Eligible.HorizonCovered` | Suited to horizons of {minYears} years or more; yours starts at {bandLowerBound}. |
| `Ineligible.HorizonTooShort` | Needs a horizon of at least {minYears} years; yours starts at {bandLowerBound}. |
| `Eligible.TargetDateInWindow` | Its target date is {yearsToTarget} years away, inside your horizon. |
| `Ineligible.TargetDateOutsideWindow` | Its target date is {yearsToTarget} years away, outside your horizon. |
| `Ranked.EquityShareMatch` | About {share}% in stocks, closest to your target of {target}%. |
| `Ranked.LowCost` | Expense ratio {expenseRatio}%. |
| `Ranked.RiskDistance` | {distance} level(s) below your maximum risk. |
| `Ranked.Diversified` | Broadly diversified. |
| `Ranked.Concentrated` | Concentrated in one area, so it ranks after diversified funds. |
| `Ranked.CategoryAlreadyRepresented` | Another fund of the same category is already listed. |
| `Ranked.ShortlistFull` | Eligible, but the shortlist already has five funds. |
| `Notice.NoPrimaryPick` | No single all-in-one fund fits your horizon and risk level. The shortlist shows the funds that do. |
| `Notice.CitationsUnavailable` | Prospectus excerpts are not available for this older recommendation. |
| `Citation.ProspectusNotIngested` | The prospectus has not been loaded yet. Read it at the source. |
| `Citation.SectionMissing` | This section was not found in the prospectus. |

Parameter names must match what the API sends (check against the methodology list; adjust the placeholders, not the
API, and report any difference).

## Environment rules
Never push; pnpm only; `-Snapshot` first; E2E with `-StartAspire -DevAuth` (twice); `-Stop` last. No Vanguard text in
fixtures. Remember VA-R-025: E2E mutates the development database.

## Tasks

### 1. Branch
`git switch -c feat/recommendation-ui`; commit this brief (`docs: add Brief #16`) unless it is already on `main`.

### 2. Backend: methodology matching section
Extend `GetMethodology` with `matching`: `catalogPolicyVersion`, horizon classes with minimum years, target-date rule
(text-free: `windowRule: "yearsToTargetWithinBand"`), `rankingOrder` (ordered criterion codes), `citationPolicy`
(version, sections, limit), `reasonCodes` (code + parameter names). Integration test: equals the policies in code and
the reason code constants (no hand-written list).

### 3. SPA: recommendation page `/assessments/:id/recommendation`
- Header: profile name, horizon band, "Highest fund risk level", "Target share in stocks", evaluation year, catalog
  snapshot date, policy versions (small print).
- Notices first (`Notice.*`).
- **Primary pick** card: name, ticker, vehicle, asset class, category, risk "x of 5", expense ratio, equity share and
  target year when present, reasons as a list, then citations (one block per section: heading "Investment objective" /
  "Principal risks", the excerpt in a `blockquote`, "(shortened)" when truncated, source line "Summary prospectus,
  loaded {date}" with an external link to the PDF), link to the catalog detail page.
- **Shortlist**: same layout, compact, numbered 1–5.
- **Why not other funds?** (expansion panel, closed by default): table of every other evaluated instrument with
  "Eligible, not listed" or "Not eligible" and its reason texts; sortable by ticker; counts line ("37 evaluated, N
  eligible, M inactive not evaluated").
- Attribution and disclaimer from the response at the bottom.
- Result page (`/assessments/:id`): replace the placeholder card with "See matching funds" (POST, `aria-disabled` while
  sending, then navigate). History rows link to the recommendation when one exists (from the list response if the API
  provides it; otherwise only the result page — do not add N+1 calls).

### 4. Methodology page
New section "How funds are matched": eligibility rules (risk, horizon with the minimum-years table, target-date window),
how the primary pick and the shortlist are ordered, the one-per-category rule, citations (sections and length).
Everything rendered from `/api/v1/methodology`.

### 5. Catalog list state in the URL (VA-R-024)
`/catalog?assetClass=&maxRisk=&sort=&page=&inactiveOnly=` read on load and written on change (`replaceUrl` for filter
typing, push for page changes); back from a detail page restores the list. Invalid values fall back to defaults.

### 6. E2E (Playwright, local, twice)
`recommendation.e2e.ts`: persona P10 (Balanced, 6–10) → "See matching funds" → primary `VBIAX`, shortlist in order
`VOO, VTV, VUG, VT, VASGX`; reasons visible; each card has two citation blocks in a valid state (`Included` or
`ProspectusNotIngested`, depending on the dev database); "Why not other funds?" shows `VXUS` as not eligible with the
risk reason. Persona with `Notice.NoPrimaryPick` (Conservative, 1–2 years) shows the notice. Ownership: `admin` opening
the investor's recommendation URL sees "not found". `catalog.e2e.ts` extended: filter, open a detail, back → filter
kept. `a11y.e2e.ts` extended to the recommendation page (panel open and closed) and the methodology section.

### 7. Phase 3 close-out (VA-D-175)
- Audit Briefs #14–#16 deltas against the ADRs; amendments only where a decision changed; audit table in the PR body.
- `planning-baseline.md`: section 5 reflects the final codes, the citation rule and the UI flow; section 7 Phase 3 →
  `Done`; section 9 risk updates (VA-R-024 closed; VA-R-027 open).
- `README.md`: Phase 3 done; screenshots of the recommendation page (light, dark, 320 px) via `@screenshots`.

## Acceptance criteria
- [ ] E2E green twice; axe no serious/critical violations; Vitest, lint, build, backend tests green; CI green after push.
- [ ] Every reason code from `/api/v1/methodology` has a text and its placeholders match the parameter names (spec).
- [ ] Excerpts never rendered as HTML (spec with an excerpt containing `<b>` shows the literal text).
- [ ] Keyboard-only: the button, cards, citations links and the why-not panel are reachable and announced.
- [ ] Initial bundle still under 500 kB raw (report the number).
- [ ] Back navigation restores the catalog list state.
- [ ] Phase 3 close-out done; `-Stop` → "Still running: none".

## Tests
- **Integration (backend):** methodology matching section equals the code (policies and reason-code constants).
- **Vitest:** reason text rendering with parameters and formatting, fallback for unknown codes and missing parameters,
  coverage against a methodology fixture; recommendation page states (loading, 404 → button, notices, no primary,
  citations in the three statuses, truncated marker, plain-text excerpt); why-not table grouping and counts; result
  page button flow; catalog URL state (read, write, invalid values, back navigation); methodology matching section.
- **E2E:** task 6.

## Rules to respect
`AGENTS.md`, `.claude/rules/frontend.md` (no business rules in the SPA: eligibility and ranking are shown as the API
returns them), ADR-0002. English everywhere.

## Out of scope
Narrative text (Phase 4), similar instruments and risk topics (Phase 3b), printing or exporting, recomputing a
recommendation, comparing two recommendations.

## Commit plan (no push)
1. `docs: add Brief #16` (if not on `main`)
2. `feat: publish the matching rules in the methodology endpoint`
3. `feat: add recommendation reason texts and API client`
4. `feat: add the recommendation page with citations and the why-not view`
5. `feat: link recommendations from results and history and explain matching on the methodology page`
6. `feat: keep the catalog list state in the URL`
7. `test: add recommendation end-to-end tests`
8. `docs: close Phase 3 (ADR audit, baseline, README)`
9. `docs: add Brief #16 decisions delta` (last; include the planning decisions above)

## Pull request
Body in `.git/vestalign-pr-body.md` following the template; test counts, both E2E runs, bundle size, screenshots, the
audit table. Title exactly as in the header.

## Report back
Plan versus result, deviations (including any placeholder/parameter mismatch), Close-out block with the owner's
commands (push, `gh pr create` with the exact title and body file, then `git switch main; git pull --ff-only; git branch
-D feat/recommendation-ui`), and the Decisions delta already committed.

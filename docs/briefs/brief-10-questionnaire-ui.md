# Brief #10 — Questionnaire, profile result, history and methodology pages, with E2E

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`; Docker Desktop running):
1. `git switch main; git pull --ff-only`. This file is in `docs/briefs/` (committed on the branch).
2. `claude` → `Read docs/briefs/brief-10-questionnaire-ui.md and execute it. Present your plan first and wait for my approval.`

| Item | Value |
| --- | --- |
| Branch | `feat/questionnaire-ui` |
| PR title (exact, becomes the squash commit) | `feat: add the questionnaire, profile result, history and methodology pages` |
| Phase | 1 Risk profile (last brief) |

---

## Goal
Phase 1 becomes visible: a signed-in user answers questionnaire v1, sees an explained risk profile, can review past
assessments, and anyone can read the published rules on a methodology page. A small anonymous `GET /api/v1/methodology`
makes the API the single source of the rules. Playwright E2E proves the flow end to end against Aspire in dev auth.

## Context
- Binding: `AGENTS.md`, `.claude/rules/frontend.md`, `.claude/rules/testing.md`, `docs/planning-baseline.md` sections 1
  and 3, `docs/decisions.md` (Brief #9 delta: codes not sentences, no points in the questionnaire, 409
  `Assessment.PolicyOutdated`, sort values, non-provisioned reads return no data).
- API from Brief #9: `/api/v1/questionnaire`, `/api/v1/assessments` (+ `current`, `{id}`, paged list).
- Reference (copy and adapt, never reference), in `$env:TEMP\finguard-ref` (refresh with `git pull --ff-only`):
  `src/frontend/finguard-web/playwright.config.ts` (no `webServer`, `E2E_BASE_URL`, FinGuard D-99), `e2e/*.e2e.ts`
  (dev sign-in helpers), the history table and paginator pattern, `provisionedGuard` usage on protected routes.
- Planning decisions for this brief (record them in the delta):
  - **Methodology from the API.** `GET /api/v1/methodology` (anonymous, policy `anonymous`) returns the current policy:
    questions with option codes and points, level bands, caps (reason code, question, option, maximum level), profile
    parameters. The SPA renders it with the wording from the questionnaire endpoint. No rule is duplicated in the SPA.
  - **Reason-code texts live in the SPA** (`core/suitability/reason-text.ts`): one English sentence per cap, notice,
    binding axis and profile description (table below). A spec fails if a code returned by the methodology endpoint
    has no text. An unknown code renders a neutral fallback and never breaks the page.
  - **One page, two sections** for the questionnaire (no multi-step wizard): ten questions are short, and one page is
    simpler to make accessible.
  - **E2E runs locally, not in CI**, like FinGuard (Aspire + dev auth). CI keeps Vitest.

## UI texts (exact)
| Code | Text |
| --- | --- |
| `Conservative` | Conservative: protecting what you have matters more than growth. |
| `Moderate` | Moderate: some growth, with limited ups and downs. |
| `Balanced` | Balanced: growth and stability in similar measure. |
| `AggressiveGrowth` | Aggressive growth: long-term growth, accepting large ups and downs. |
| `Cap.HorizonUnderOneYear` | You need this money within a year, so your capacity is limited to Conservative. |
| `Cap.HorizonUnderThreeYears` | You need this money within 3 years, so your capacity is limited to Moderate. |
| `Cap.HorizonUnderSixYears` | You need this money within 6 years, so your capacity is limited to Balanced. |
| `Cap.NoEmergencyFund` | You have no emergency savings, so your capacity is limited to Moderate. |
| `Cap.HighLiquidityNeed` | You need more than half of this money for a known expense, so your capacity is limited to Conservative. |
| `Notice.ToleranceExceedsCapacity` | Your attitude to risk is well above what your situation can support. Your profile follows your situation. |
| Binding `Capacity` | Your financial situation set your profile. |
| Binding `Tolerance` | Your attitude to risk set your profile. |
| Binding `Both` | Your situation and your attitude to risk point to the same profile. |

## Environment rules
Never push; pnpm only; versions resolved at execution time (`@playwright/test`, `@axe-core/playwright`), stable;
`-Snapshot` first; E2E only with `-StartAspire -DevAuth`; `-Stop` last.

## Tasks

### 1. Branch
`git switch -c feat/questionnaire-ui`; commit this brief (`docs: add Brief #10`) unless it is already on `main`.

### 2. Backend: methodology endpoint
`Features/Methodology/GetMethodology` + `Endpoints/MethodologyEndpoints.cs` (`GET /api/v1/methodology`, anonymous,
`anonymous` rate policy, cacheable for 1 hour with `Cache-Control: public`). Add it to the anonymous list in
`.claude/rules/backend.md`. Integration test: response matches `SuitabilityPolicies.Current` (all points, bands, caps,
parameters).

### 3. SPA: API clients and texts
`core/api/questionnaire-api.ts`, `assessments-api.ts`, `methodology-api.ts` (typed, through `api-base`), and
`core/suitability/reason-text.ts` with the table above.

### 4. SPA: routes and pages
| Route | Guard | Page |
| --- | --- | --- |
| `/assessment` | `authGuard` + `provisionedGuard` | Questionnaire: two `fieldset`s ("Your financial situation", "Your attitude to risk") with a radio group per question (`legend` = question). Typed reactive form, all required; error summary on submit with links to unanswered questions; submit uses `aria-disabled` while sending. On 201 → `/assessments/:id`. On 409 `Assessment.PolicyOutdated` → reload the questionnaire, keep answers whose codes still exist, show "The questionnaire was updated. Please review your answers." |
| `/assessments/:id` | same | Result: profile name + description; capacity and tolerance scores as labelled meters (value text "65 of 100", level name; never colour alone); binding-axis sentence; applied caps and notice sentences; parameters ("Highest fund risk level: 3 of 5", "Target share in stocks: 40%"); collapsible "Your answers" with wording; disclaimer from the response; "Recommendations arrive in a later version" placeholder card; "Take the questionnaire again" link. 404 → not-found message. |
| `/assessments` | same | History: Material table (date, profile, policy version) with paginator (page size 20) and sort by date; empty state with a link to `/assessment`. |
| `/methodology` | public | The rules: how scores are computed, points per option (wording + points), level bands, caps, profile parameters, and the disclaimer. Linked from the footer and the result page. |

- Home: "Start assessment" becomes a real link (to `/assessment`; signed-out users go through sign-in with
  `returnUrl`). When `GET /assessments/current` returns one, show "Your current profile: Balanced · View" above it.
- Header: "My assessments" link when signed in.

### 5. E2E (Playwright)
- Copy and adapt FinGuard's `playwright.config.ts` and the dev sign-in helper; `pnpm e2e` script; `e2e/` excluded
  from the Vitest run.
- Specs: `questionnaire.e2e.ts` (persona P03 from Brief #8 → result shows "Moderate", the
  `Cap.HorizonUnderThreeYears` sentence and the notice; submitting with one unanswered question shows the error
  summary), `history.e2e.ts` (two submissions → two rows, newest first; opening a row shows its result),
  `ownership.e2e.ts` (as `admin`, open the `investor`'s assessment URL → not-found message), `methodology.e2e.ts`
  (public, signed out; shows the caps table), `a11y.e2e.ts` (`@axe-core/playwright` on home, `/assessment`, a result
  and `/methodology`: no serious or critical violations).
- Run the suite twice in a row; both green.

### 6. Docs
`README.md` (Phase 1 done, screenshots light/dark of the questionnaire and a result), `AGENTS.md` Commands (`pnpm e2e`
with `E2E_BASE_URL`), `docs/dev-environment.md` (how to run E2E).

## Acceptance criteria
- [ ] Full flow in the browser with dev auth: sign in → questionnaire → result → history → methodology.
- [ ] Keyboard only: every question answerable, error summary links move focus, result page readable by headings.
- [ ] Every reason code from `/api/v1/methodology` has a text (spec); unknown codes fall back without errors.
- [ ] E2E green twice; axe with no serious/critical violations; Vitest, lint, build green; CI green after push.
- [ ] Light and dark screenshots attached; 320 px width works for the questionnaire and the result.
- [ ] `-Stop` → "Still running: none".

## Tests
- **Integration (backend):** methodology content equals the policy; anonymous access; `Cache-Control`.
- **Vitest:** questionnaire form (required, error summary, 409 reload keeps valid answers), result view (meters text,
  caps and notice rendering, unknown code fallback), history (paging params `page`/`pageSize`/`sort=-completedAt`,
  empty state), methodology rendering, reason-text coverage, home current-profile line, guards on new routes.
- **E2E:** section 5.

## Rules to respect
`AGENTS.md`, `.claude/rules/frontend.md` (no business rules in the SPA: profile, caps and parameters come from the API
as-is), `.claude/rules/testing.md`, ADR-0002. English everywhere. Answers never logged (also not in the browser
console).

## Out of scope
Recommendations and instruments (Phases 2–3), narrative (Phase 4), data deletion (#21), new policy versions, a wizard.

## Commit plan (no push)
1. `docs: add Brief #10` (if not on `main`)
2. `feat: add the methodology endpoint`
3. `feat: add questionnaire, assessments and methodology API clients and reason texts`
4. `feat: add the questionnaire page`
5. `feat: add the result and history pages`
6. `feat: add the methodology page and home profile link`
7. `test: add Playwright end-to-end tests with accessibility checks`
8. `docs: add Brief #10 decisions delta` (last; include the planning decisions above)

## Pull request
Body in `.git/vestalign-pr-body.md` following the template; test counts, both E2E runs, axe results, screenshots.
Title exactly as in the header.

## Report back
Plan versus result, deviations, resolved versions, test counts, Close-out block with the owner's commands (push,
`gh pr create` with the exact title and body file, then `git switch main; git pull --ff-only; git branch -D
feat/questionnaire-ui`), and the Decisions delta already committed.

# Brief #9 — Assessments API: questionnaire, submit, current profile and history

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`; Docker Desktop running):
1. `git switch main; git pull --ff-only`. This file is in `docs/briefs/` (committed on the branch).
2. `claude` → `Read docs/briefs/brief-09-assessments-api.md and execute it. Present your plan first and wait for my approval.`

| Item | Value |
| --- | --- |
| Branch | `feat/assessments-api` |
| PR title (exact, becomes the squash commit) | `feat: add the questionnaire and assessment endpoints with history` |
| Phase | 1 Risk profile |

---

## Goal
A signed-in user can read questionnaire v1 (English wording, no points), submit all answers once, and get an
immutable assessment with the deterministic profile from Brief #8. The latest assessment is the current profile;
earlier ones form a paged history. Only the owner can see an assessment. Answers are never logged. The first aggregate
that raises a domain event lands here, with the deferred event-hook test (VA-D-071).

## Context
- Binding: `docs/planning-baseline.md` sections 1 (disclaimer) and 3.3 (assessments), `AGENTS.md`,
  `.claude/rules/backend.md`, `.claude/rules/testing.md`, ADR-0002, ADR-0003, ADR-0004, ADR-0006 (as amended:
  `POST /me` provisions), `docs/decisions.md` (Brief #8 delta: policies in code, codes-only domain, applied caps,
  binding axis; duplicate detection belongs here).
- Domain from Brief #8: `SuitabilityPolicies`, `AnswerSet`, `SuitabilityScorer`, `SuitabilityResult`.
- Planning decisions for this brief (record them in the delta):
  - **Wording lives in Application** (`Features/Questionnaire/QuestionnaireText.V1`), keyed by policy version and codes;
    a test fails if any code in the policy has no text or a text has no code.
  - **The questionnaire endpoint does not return points.** The rules are published on the methodology page (#10),
    not next to each option, so users answer what is true rather than what scores higher.
  - **Submission is one request** with all answers; there are no drafts and no edits. A new submission creates a new
    assessment.
  - **The request carries `policyVersion`.** A version other than the current one → 409 `Assessment.PolicyOutdated`
    (the client reloads the questionnaire).
  - **Responses carry codes**, not sentences (cap and notice reason codes, profile and axis names); the SPA renders
    them (#10). Every assessment response includes `disclaimer`.
  - **Another user's assessment is 404**, never 403 (no existence leak).
  - **A user who is not provisioned** → 403 `User.NotProvisioned` (the SPA always calls `POST /me` first).

## Questionnaire wording v1 (exact text)
| Code | Question | Options (code: label) |
| --- | --- | --- |
| `C1_HORIZON` | When do you expect to withdraw most of this money? | `LT1`: In less than 1 year · `Y1_2`: In 1 to 2 years · `Y3_5`: In 3 to 5 years · `Y6_10`: In 6 to 10 years · `Y11_20`: In 11 to 20 years · `GT20`: In more than 20 years |
| `C2_EMERGENCY_FUND` | How many months of essential expenses do your cash savings cover, outside this investment? | `NONE`: None · `LT3`: Less than 3 months · `M3_6`: 3 to 6 months · `GT6`: More than 6 months |
| `C3_SHARE_OF_ASSETS` | What share of your investable assets, excluding your home, is this investment? | `GT75`: More than 75% · `P50_75`: 50% to 75% · `P25_50`: 25% to 50% · `LT25`: Less than 25% |
| `C4_INCOME_STABILITY` | How stable do you expect your income to be over the next few years? | `NONE_OR_UNCERTAIN`: I have no regular income or it is uncertain · `VARIABLE`: It varies a lot · `STABLE`: It is stable · `VERY_STABLE`: It is very stable or guaranteed |
| `C5_LIQUIDITY_NEED` | Will you need part of this money for a known expense before your horizon? | `MORE_THAN_HALF`: Yes, more than half of it · `LESS_THAN_HALF`: Yes, less than half of it · `NO`: No |
| `T1_DRAWDOWN_REACTION` | If this investment lost 20% of its value in one year, what would you most likely do? | `SELL_ALL`: Sell everything · `SELL_SOME`: Sell some of it · `HOLD`: Keep it and wait · `BUY_MORE`: Invest more |
| `T2_PRIMARY_GOAL` | What is your main goal for this money? | `PRESERVE`: Keep its value safe · `INCOME`: Earn regular income · `GROWTH_AND_INCOME`: A mix of growth and income · `LONG_TERM_GROWTH`: Long-term growth |
| `T3_RANGE_CHOICE` | Which one-year range of results would you accept? These ranges are hypothetical illustrations, not forecasts. | `A`: Best +6%, worst −2% · `B`: Best +12%, worst −8% · `C`: Best +20%, worst −16% · `D`: Best +30%, worst −28% |
| `T4_LOSS_EXPERIENCE` | Have you ever held investments through a fall of 15% or more? | `NEVER_INVESTED`: I have never invested · `NO_SUCH_FALL`: I have invested, but never through such a fall · `YES_SOLD`: Yes, and I sold · `YES_HELD`: Yes, and I kept them |
| `T5_KNOWLEDGE` | Which statement best describes your investing knowledge? | `NONE`: I have no investing knowledge · `BASIC`: I know the difference between stocks and bonds · `GOOD`: I understand diversification and fees · `ADVANCED`: I am an experienced investor |

Section titles: Capacity = "Your financial situation", Tolerance = "Your attitude to risk".

## Environment rules
Never push; versions only from CPM; `-Snapshot` first, `-Stop` last.

## Tasks

### 1. Branch
`git switch -c feat/assessments-api`; commit this brief (`docs: add Brief #9`) unless it is already on `main`.

### 2. Domain: `Assessment` aggregate (`VestAlign.Domain/Assessments/`)
- `AssessmentId`, `OwnerId` (= `UserId`), `PolicyVersion`, `AnswerSnapshot` (question → option codes),
  `ProfileSnapshot` (every field of `SuitabilityResult`), `CompletedAt`.
- `Assessment.Complete(ownerId, policy, answerSet, completedAt)` evaluates with `SuitabilityScorer`, raises
  `AssessmentCompleted(AssessmentId, OwnerId)`. No mutators after creation.

### 3. Application
- `Common/Paging/`: `PagedRequest` (page ≥ 1, page size 1–50, default 20) and `PagedResponse<T>` (`items`, `page`,
  `pageSize`, `totalCount`); sort fields from a whitelist.
- Ports: `IAssessmentRepository` (add), `IAssessmentReadService` (by id and owner, current for owner, paged history for
  owner). Owner always from `ICurrentUser`.
- Use cases (`Features/Assessments/`): `SubmitAssessment` (command; validator: one answer per question
  → `Answers.Duplicate`, plus `AnswerSet` errors; policy version check), `GetAssessment`, `GetCurrentAssessment`
  (`Assessment.NoneCompleted` → 404), `ListAssessments`. `Features/Questionnaire/GetQuestionnaire` (current version,
  sections, questions and options with text, no points).
- `AssessmentCompleted` handler: none required by the product yet. Register a test-only handler in the integration
  factory to observe dispatch.

### 4. Infrastructure
- Migration `AddAssessments`: table `vestalign.assessments` (`id`, `owner_id` FK `users`, `policy_version`, `profile`,
  `capacity_score`, `tolerance_score`, `binding_axis`, `horizon_band`, `completed_at`, `answers` jsonb, `result_details`
  jsonb for caps, notices and parameters); index `(owner_id, completed_at desc)`.
- Repository and read service with `AsNoTracking`, explicit `owner_id` filter in every query.

### 5. Api (`Endpoints/QuestionnaireEndpoints.cs`, `AssessmentEndpoints.cs`)
| Method and route | Result | Policy |
| --- | --- | --- |
| `GET /api/v1/questionnaire` | 200 questionnaire v1 | `reads` |
| `POST /api/v1/assessments` | 201 + `Location`, body = assessment; 400 validation; 409 `Assessment.PolicyOutdated`; 403 `User.NotProvisioned` | `assessments` |
| `GET /api/v1/assessments/current` | 200 latest; 404 `Assessment.NoneCompleted` | `reads` |
| `GET /api/v1/assessments/{id}` | 200; 404 when missing or owned by someone else | `reads` |
| `GET /api/v1/assessments?page=&pageSize=&sort=completedAt` | 200 `PagedResponse<AssessmentSummary>` (`id`, `completedAt`, `profile`, `policyVersion`) | `reads` |

Request: `{ "policyVersion": 1, "answers": [ { "questionCode": "C1_HORIZON", "optionCode": "Y6_10" }, … ] }`.
Assessment response: `id`, `completedAt`, `policyVersion`, `profile`, `capacity` (`score`, `level`), `tolerance`
(`score`, `level`), `cappedCapacityLevel`, `appliedCaps`, `bindingAxis`, `notices`, `horizonBand`, `parameters`
(`maxInstrumentRisk`, `targetEquityShare`), `answers`, `disclaimer`. OpenAPI annotations per `.claude/rules/backend.md`.

## Acceptance criteria
- [ ] The 12 golden personas from Brief #8, submitted through HTTP, return the expected profile, caps, binding axis
      and notice.
- [ ] Ownership: user B gets 404 for user A's assessment and never sees it in history or `current`.
- [ ] No answer or option code appears in logs (log capture test over a full submission).
- [ ] Migration applies on startup; build 0 warnings; all tests green locally and in CI.
- [ ] `-StartAspire -DevAuth`: the flow works from Scalar with a dev token (record the calls in the PR body).

## Tests
- **Unit (Domain):** `Assessment.Complete` stores the snapshot and raises `AssessmentCompleted`.
- **Unit (Application):** validator (duplicate, missing, unknown question, unknown option, wrong policy version);
  wording catalog covers every code exactly; paging bounds and sort whitelist.
- **Integration (HTTP, Testcontainers):** questionnaire content (no `points` property anywhere); submit 201 +
  `Location`; personas; 400 codes; 409 outdated version; 403 not provisioned; current/detail/history including paging
  (25 assessments → pages of 20 and 5) and order; ownership isolation; rate limit `assessments` (11th in a minute →
  429); **event hook (VA-D-071):** the test handler receives `AssessmentCompleted` exactly once after the commit and
  never when the request fails validation.
- **Architecture:** existing rules still green.

## Rules to respect
`AGENTS.md`, `.claude/rules/*`, ADR-0002, ADR-0003, ADR-0004. English everywhere. Answers are personal financial data.

## Out of scope
UI (#10), recommendations (Phase 3), data deletion (#21), methodology page (#10), new policy versions.

## Commit plan (no push)
1. `docs: add Brief #9` (if not on `main`)
2. `feat: add the assessment aggregate`
3. `feat: add questionnaire wording and paging building blocks`
4. `feat: add assessment use cases, persistence and migration`
5. `feat: add the questionnaire and assessment endpoints`
6. `test: add assessment integration tests and the domain event hook test`
7. `docs: add Brief #9 decisions delta` (last; include the planning decisions above)

## Pull request
Body in `.git/vestalign-pr-body.md` following the template; test counts and the Scalar calls. Title exactly as in the
header.

## Report back
Plan versus result, deviations, test counts, Close-out block with the owner's commands (push, `gh pr create` with the
exact title and body file, then `git switch main; git pull --ff-only; git branch -D feat/assessments-api`), and the
Decisions delta already committed.

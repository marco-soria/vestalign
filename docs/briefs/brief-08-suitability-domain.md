# Brief #8 — Suitability domain: questionnaire policy v1, scoring, caps and golden personas

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`):
1. `git switch main; git pull --ff-only`. This file is in `docs/briefs/` (committed on the branch).
2. `claude` → `Read docs/briefs/brief-08-suitability-domain.md and execute it. Present your plan first and wait for my approval.`

| Item | Value |
| --- | --- |
| Branch | `feat/suitability-domain` |
| PR title (exact, becomes the squash commit) | `feat: add the suitability policy v1 and the deterministic risk profile scorer` |
| Phase | 1 Risk profile (first brief) |

---

## Goal
The heart of VestAlign as pure domain code: questionnaire policy v1 (questions, options, points, level bands, capacity
caps, profile parameters) and a scorer that turns a complete answer set into a risk profile with scores, applied caps,
binding axis, notices and reason codes. No persistence, no API, no UI in this brief. Proven by boundary tables and the
golden personas below, which the planner computed from the baseline and which are binding.

## Context
- Binding: `docs/planning-baseline.md` section 3 (questionnaire, scoring, caps, profile parameters), `AGENTS.md`
  domain rules, `.claude/rules/suitability-domain.md`, ADR-0001, ADR-0002, `docs/decisions.md` (VA-D-008, VA-D-009,
  VA-D-017 value objects, VA-D-066 `ValidationError`).
- Planning decisions for this brief (record them in the delta):
  - **Policies live in code**, not in the database: `SuitabilityPolicies.V1` is an immutable object; a policy is
    identified by its integer version; results store it. A new version is a new object added next to the old one,
    never an edit (old assessments must stay reproducible). Rationale: reviewable in PRs, testable, no admin UI needed.
  - **Domain holds codes and numbers only.** Question and option wording is UI copy and lives outside the domain
    (Brief #9 adds an English catalog in Application keyed by policy version and codes).
  - **Applied caps** = the caps whose maximum level is below the uncapped capacity level; a triggered cap that changes
    nothing is not listed. Order: the table order in the baseline.
  - **Binding axis**: `Capacity` when the capped capacity level is below tolerance, `Tolerance` when tolerance is below
    it, `Both` when equal.
- The event-hook integration test (VA-D-071) moves to Brief #9, which persists the first aggregate that raises an
  event (`Assessment` with `AssessmentCompleted`).

## Environment rules
Never push; no new packages expected (report if any); `-Snapshot` first, `-Stop` last (no Aspire needed).

## Tasks

### 1. Branch
`git switch -c feat/suitability-domain`; commit this brief (`docs: add Brief #8`) unless it is already on `main`.

### 2. Value objects and enums (`VestAlign.Domain/Suitability/`)
- `ProfileLevel` (`Conservative` = 1, `Moderate`, `Balanced`, `AggressiveGrowth` = 4), comparable.
- `Axis` (`Capacity`, `Tolerance`), `BindingAxis` (`Capacity`, `Tolerance`, `Both`).
- `RiskScore` (integer 0–100, `Create` → `Result`), `RiskLevel` (integer 1–5, Vanguard scale, used in Phase 3 but
  defined now), `EquityShare` (0–100 percent).
- `HorizonBand` (`LT1`, `Y1_2`, `Y3_5`, `Y6_10`, `Y11_20`, `GT20`) with `LowerBoundYears` (0, 1, 3, 6, 11, 21) and
  `UpperBoundYears` (0, 2, 5, 10, 20, none). Derived from the `C1_HORIZON` answer.
- `QuestionCode`, `OptionCode` (validated strings).

### 3. Policy model
- `QuestionDefinition(QuestionCode, Axis, IReadOnlyList<OptionDefinition>)`, `OptionDefinition(OptionCode, int Points)`
  with points 0–4.
- `CapDefinition(string ReasonCode, QuestionCode, OptionCode, ProfileLevel MaximumLevel)`.
- `ProfileParameters(ProfileLevel, RiskLevel MaxInstrumentRisk, EquityShare TargetEquityShare)`.
- `SuitabilityPolicy(int Version, questions, level bands, caps, profile parameters)` validated on construction:
  unique codes, five questions per axis, points within 0–4, the maximum sum per axis is 20, bands cover 0–100 without
  gaps, one parameter set per level.
- `SuitabilityPolicies.V1` exactly as baseline section 3.1 and 3.2 (codes, points, bands 0–24 / 25–49 / 50–74 /
  75–100, the five caps with codes `Cap.HorizonUnderOneYear`, `Cap.HorizonUnderThreeYears`, `Cap.HorizonUnderSixYears`,
  `Cap.NoEmergencyFund`, `Cap.HighLiquidityNeed`, parameters 2/20, 3/40, 4/60, 5/80).
  `SuitabilityPolicies.Current` = V1; `SuitabilityPolicies.Get(version)` → `Result`.

### 4. Answers and scoring
- `AnswerSet.Create(policy, IReadOnlyDictionary<QuestionCode, OptionCode>)` → `Result<AnswerSet>`: every question
  answered exactly once, known options only, no extra questions. Failures are one `ValidationError` with field errors
  (`Answers.Missing`, `Answers.UnknownQuestion`, `Answers.UnknownOption`).
- `SuitabilityScorer.Evaluate(policy, answers)` → `SuitabilityResult`:
  `CapacityScore`, `CapacityLevel` (uncapped), `ToleranceScore`, `ToleranceLevel`, `AppliedCaps` (reason codes),
  `CappedCapacityLevel`, `Profile` (= min), `BindingAxis`, `Notices` (`Notice.ToleranceExceedsCapacity` when tolerance
  ≥ capped capacity + 2), `HorizonBand`, `Parameters` (of the final profile), `PolicyVersion`.
- Score = points sum × 5 (integer arithmetic). Pure functions, no clock, no I/O.

## Golden personas (binding expected results, policy v1)
Encode each row as a test case (data-driven). Capacity and tolerance columns are score and uncapped level.

| Persona | Answers C1..C5 / T1..T5 | Capacity | Tolerance | Caps | Capped capacity | Final | Binding | Notice |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| P01 all minimum | `LT1 NONE GT75 NONE_OR_UNCERTAIN MORE_THAN_HALF / SELL_ALL PRESERVE A NEVER_INVESTED NONE` | 0 Conservative | 0 Conservative | - | Conservative | Conservative | Both | - |
| P02 all maximum | `GT20 GT6 LT25 VERY_STABLE NO / BUY_MORE LONG_TERM_GROWTH D YES_HELD ADVANCED` | 100 AggressiveGrowth | 100 AggressiveGrowth | - | AggressiveGrowth | AggressiveGrowth | Both | - |
| P03 bold saver, short horizon | `Y1_2 GT6 LT25 VERY_STABLE NO / BUY_MORE LONG_TERM_GROWTH D YES_HELD ADVANCED` | 85 AggressiveGrowth | 100 AggressiveGrowth | Cap.HorizonUnderThreeYears | Moderate | Moderate | Capacity | ToleranceExceedsCapacity |
| P04 no emergency fund | `GT20 NONE LT25 VERY_STABLE NO / BUY_MORE LONG_TERM_GROWTH D YES_HELD ADVANCED` | 80 AggressiveGrowth | 100 AggressiveGrowth | Cap.NoEmergencyFund | Moderate | Moderate | Capacity | ToleranceExceedsCapacity |
| P05 big liquidity need | `Y6_10 GT6 LT25 STABLE MORE_THAN_HALF / HOLD GROWTH_AND_INCOME C YES_HELD GOOD` | 70 Balanced | 80 AggressiveGrowth | Cap.HighLiquidityNeed | Conservative | Conservative | Capacity | ToleranceExceedsCapacity |
| P06 cautious, strong capacity | `GT20 GT6 LT25 VERY_STABLE NO / SELL_ALL PRESERVE A NEVER_INVESTED BASIC` | 100 AggressiveGrowth | 5 Conservative | - | AggressiveGrowth | Conservative | Tolerance | - |
| P07 balanced mid-career | `Y11_20 M3_6 P25_50 STABLE LESS_THAN_HALF / HOLD GROWTH_AND_INCOME C NO_SUCH_FALL GOOD` | 75 AggressiveGrowth | 65 Balanced | - | AggressiveGrowth | Balanced | Tolerance | - |
| P08 moderate, 3-5 years | `Y3_5 M3_6 P25_50 STABLE NO / SELL_SOME GROWTH_AND_INCOME B NO_SUCH_FALL BASIC` | 75 AggressiveGrowth | 35 Moderate | Cap.HorizonUnderSixYears | Balanced | Moderate | Tolerance | - |
| P09 tolerance at 25 | `Y6_10 LT3 GT75 NONE_OR_UNCERTAIN NO / SELL_SOME INCOME B NO_SUCH_FALL BASIC` | 40 Moderate | 25 Moderate | - | Moderate | Moderate | Both | - |
| P10 tolerance at 50 | `Y6_10 M3_6 P25_50 VARIABLE NO / HOLD GROWTH_AND_INCOME C NO_SUCH_FALL NONE` | 70 Balanced | 50 Balanced | - | Balanced | Balanced | Both | - |
| P11 tolerance at 75 | `Y6_10 M3_6 P25_50 STABLE NO / HOLD LONG_TERM_GROWTH D NO_SUCH_FALL GOOD` | 80 AggressiveGrowth | 75 AggressiveGrowth | - | AggressiveGrowth | AggressiveGrowth | Both | - |
| P12 young, under one year | `LT1 LT3 P50_75 VARIABLE NO / BUY_MORE LONG_TERM_GROWTH D NEVER_INVESTED BASIC` | 35 Moderate | 65 Balanced | Cap.HorizonUnderOneYear | Conservative | Conservative | Capacity | ToleranceExceedsCapacity |

## Acceptance criteria
- [ ] All golden personas pass; their table lives in the test project as data, with a comment pointing to this brief.
- [ ] Boundary tables: score → level at 0, 20, 25, 45, 50, 70, 75, 100 (scores are multiples of 5); each cap alone
      lowers an AggressiveGrowth capacity to its maximum; a cap at or above the current level is not listed.
- [ ] Property tests (a seeded random sample of at least 10 000 answer sets): final ≤ capped capacity, final ≤ tolerance, capped capacity ≤ capacity, scores in 0–100,
      score is a multiple of 5, evaluation is deterministic (same input → equal result).
- [ ] `AnswerSet` rejects missing, duplicate, unknown question and unknown option with the right codes.
- [ ] `SuitabilityPolicy` construction rejects an invalid policy (duplicate code, gap in bands, wrong point range).
- [ ] Architecture tests still green (Domain depends on nothing); build 0 warnings; CI green after push.

## Tests
Unit tests only (`VestAlign.Domain.UnitTests/Suitability/`): value objects, policy validation, V1 definition snapshot
(question codes, option codes and points listed explicitly so any change to V1 fails a test), `AnswerSet`, scorer
(golden personas, boundaries, caps, binding axis, notice), properties.

## Rules to respect
`.claude/rules/suitability-domain.md` (reason codes, no user-facing sentences in the domain, integer scores, version
stored), `AGENTS.md`, ADR-0002. English everywhere.

## Out of scope
Persistence, `Assessment` aggregate, API, question wording, UI (#9, #10); instruments and eligibility (Phases 2–3).

## Commit plan (no push)
1. `docs: add Brief #8` (if not on `main`)
2. `feat: add suitability value objects`
3. `feat: add the suitability policy model and policy v1`
4. `feat: add answer validation and the risk profile scorer`
5. `test: add golden personas, boundary tables and property tests`
6. `docs: add Brief #8 decisions delta` (last; include the four planning decisions above)

## Pull request
Body in `.git/vestalign-pr-body.md` following the template; include the test counts and the persona table result.
Title exactly as in the header.

## Report back
Plan versus result, deviations, test counts, Close-out block with the owner's commands (push, `gh pr create` with the
exact title and body file, then `git switch main; git pull --ff-only; git branch -D feat/suitability-domain`), and the
Decisions delta already committed.

# Brief #19 — Template narrator: a deterministic summary for every recommendation

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`; Docker Desktop running):
1. `git switch main; git pull --ff-only`. This file is in `docs/briefs/` (committed on the branch).
2. `claude` → `Read docs/briefs/brief-19-template-narrator.md and execute it. Present your plan first and wait for my approval.`

| Item | Value |
| --- | --- |
| Branch | `feat/template-narrator` |
| PR title (exact, becomes the squash commit) | `feat: add a deterministic template narrative to every recommendation` |
| Phase | 4 Narrative (first brief) |

---

## Goal
Every recommendation shows a short narrative that says, in plain English, what the profile is and why, which cap or
notice applied, and what the match produced. The `TemplateNarrator` writes all of it from the stored assessment and
recommendation: deterministic, versioned, no model (ADR-0002). It leaves an empty slot for the one optional context
paragraph of Brief #20.

## Context
- Binding: ADR-0002, baseline section 6, `AGENTS.md`, `.claude/rules/*` (domain never builds sentences),
  `docs/decisions.md` (newest delta up to VA-D-326 / VA-R-036).
- Inputs already stored: the assessment (`Profile`, capacity and tolerance levels, `CappedCapacityLevel`,
  `AppliedCaps`, `BindingAxis`, `Notices`, `HorizonBand`, parameters) and the recommendation snapshot (`Profile` with
  `TargetEquityShare`, `Primary`, `Shortlist`, `Counts`, `Notices`, `CatalogSnapshotDate`).
- The API so far returns codes and numbers and the SPA renders wording (`reason-text.ts`). The narrative is the one
  deliberate exception named in ADR-0002: server-written text, because Brief #20's context paragraph is validated and
  placed next to it on the server, and the narrative must be one auditable artifact.
- FinGuard keeps its AI context precomputed offline (FinGuard ADR-0023); VestAlign's #20 will do the same (VA-D-275).

### Planning decisions (record them in the delta)
| Topic | Decision | Rejected |
| --- | --- | --- |
| Where | `TemplateNarrator` in Application (`Features/Recommendations/Narrative/`), pure: (assessment facts, recommendation snapshot, template version) → narrative. No I/O, no clock, invariant culture | Domain (no sentences there); SPA composition (two narratives once #20 lands) |
| When | **Rendered on read**, never stored as text. The recommendation stores `narrative_template_version` (new column, not null; existing rows migrate to `1`). Templates are versioned in code like policies (`NarrativeTemplates.V1`) and old versions stay, so an old recommendation reads the same forever | Storing the text (duplication, migrations on wording fixes) |
| Content | Profile paragraph and match paragraph (wording below). The per-fund reasons stay in the SPA's lists; the narrative summarizes, it does not repeat every reason | A narrative restating all reasons |
| Response | `RecommendationResponse.narrative`: `{ templateVersion, paragraphs: string[], context: null }`. `context` stays null until Brief #20. The response's `disclaimer` is shown with the narrative; it is not repeated inside `paragraphs` | |
| Labels | Profile names and horizon band labels in the narrative are **identical** to the SPA's labels (copy them; list both in the report) | Different wording per layer |
| Numbers | Integers and percentages formatted with the invariant culture (`40%`, never `40,0 %`); dates `yyyy-MM-dd` | Culture-dependent formatting |

### Wording, `NarrativeTemplates.V1` (English, exact; `{…}` are placeholders)
**Profile paragraph** (sentences in this order, each only when it applies):
1. "Your risk profile is {Profile} for a horizon of {HorizonBandLabel}."
2. By `BindingAxis`:
   - capacity binds: "It follows your capacity to take risk ({CappedCapacityLevel}), which is lower than your
     tolerance for risk ({ToleranceLevel})."
   - tolerance binds: "It follows your tolerance for risk ({ToleranceLevel}), which is lower than your capacity to
     take risk ({CappedCapacityLevel})."
   - both equal: "Your capacity to take risk and your tolerance for risk point to the same level."
3. When `AppliedCaps` is not empty: "Your capacity was limited to {CappedCapacityLevel} because {caps}." where `{caps}`
   joins, in policy order, with ", " and a final " and ":
   - `Cap.HorizonUnderOneYear` → "your horizon is under one year"
   - `Cap.HorizonUnderThreeYears` → "your horizon is under three years"
   - `Cap.HorizonUnderSixYears` → "your horizon is under six years"
   - `Cap.NoEmergencyFund` → "you do not have an emergency fund"
   - `Cap.HighLiquidityNeed` → "you may need a large part of this money soon"
4. `Notice.ToleranceExceedsCapacity`: "Your tolerance for risk is well above your capacity, so the profile follows the
   lower of the two."

**Match paragraph:**
1. Always: "{Eligible} of {Evaluated} funds in the catalog snapshot of {CatalogSnapshotDate} are eligible for this
   profile."
2. With a primary pick: "The primary pick is {Name} ({Ticker}): among the eligible funds, its stock share of
   {EquityShare}% is the closest to your target of {TargetEquityShare}%."
3. `Notice.NoPrimaryPick`: "None of the eligible funds states a stock share to compare with your target, so there is
   no primary pick."
4. Shortlist not empty: "The shortlist adds {n} more fund(s) to compare; each one shows why it was listed." (use "fund"
   for 1, "funds" otherwise; implement as two strings, not "(s)").
5. No eligible fund at all: "No fund in the catalog snapshot is eligible for this profile and horizon." (replaces 2–4).

If the real `BindingAxis` values, cap order, or the "no primary" rule differ from these assumptions, keep the meaning,
adjust the sentence and report it before coding.

## Environment rules
Never push; `-Snapshot` first, `-Stop` last; pnpm only; no narrative text in logs (it contains a user's profile);
no model, no `-WithAi`.

## Tasks
1. **Branch** `feat/template-narrator`; commit this brief (`docs: add Brief #19`).
2. **Application:** `NarrativeTemplates.V1`, `TemplateNarrator`, the narrative DTO; `GetRecommendation` and
   `CreateRecommendation` responses carry it; the assessment facts are read with the recommendation (one round trip,
   ownership unchanged).
3. **Domain/Infrastructure:** `Recommendation.NarrativeTemplateVersion` set to the current version at creation;
   migration adding the column with `1` for existing rows.
4. **Api:** OpenAPI document (and snapshot) updated; the doc comment of `RecommendationResponse` names the exception.
5. **SPA:** a "Summary" block at the top of the recommendation page rendering `paragraphs` as plain text (no HTML
   binding), above the primary card; the disclaimer stays where it is; both themes; fixtures updated.
6. **Docs:** ADR-0002 amendment only if a decision above refines it (rendered on read, versioned templates, disclaimer
   as a response field); baseline section 6 updated.

## Acceptance criteria
- [ ] Golden narratives (exact text) for the five golden ranking cases of baseline section 5 and for: a capacity-bound
      profile with two caps, a tolerance-bound profile, equal axes, `ToleranceExceedsCapacity`, no primary pick, and no
      eligible fund.
- [ ] Exhaustiveness: every `ProfileLevel`, `HorizonBand`, `BindingAxis`, cap code and handled notice has a template
      phrase (test fails when a new code appears without one).
- [ ] Same output under `es-PE` and `en-US` current cultures.
- [ ] An existing recommendation (created before the migration) renders with template version 1 and its stored
      snapshot is unchanged.
- [ ] The SPA renders text only (an injected `<b>` in a fixture shows as text); `context` null renders nothing.
- [ ] Build 0 warnings; all suites green; E2E twice; `-Stop` → "Still running: none".

## Tests
- **Unit (Application):** golden narratives, exhaustiveness, pluralization, culture, version selection.
- **Integration:** GET and POST recommendation include the narrative; migration default for old rows; ownership
  isolation unchanged (another user → 404).
- **SPA (Vitest):** summary block, text-only rendering, null context.
- **E2E:** recommendation page shows the summary with the profile name of the persona used.

## Rules to respect
`AGENTS.md`, `.claude/rules/*`, ADR-0002. English everywhere.

## Out of scope
The context paragraph and its validator (Brief #20), exporting the narrative, translations.

## Commit plan (no push)
1. `docs: add Brief #19`
2. `feat: add versioned narrative templates and the template narrator`
3. `feat: return the narrative with every recommendation`
4. `feat: show the summary on the recommendation page`
5. `docs: add Brief #19 decisions delta` (last; include the planning decisions above, IDs after VA-D-326 / VA-R-036)

## Pull request
Body in `.git/vestalign-pr-body.md` following the template; test counts, two golden narratives pasted as examples,
E2E twice. Title exactly as in the header.

## Report back
Plan versus result, deviations (especially any wording change), the label lists (SPA vs narrative), Close-out block
with the owner's commands (push, `gh pr create` with the exact title and body file, then
`git switch main; git pull --ff-only; git branch -D feat/template-narrator`), and the Decisions delta already
committed.

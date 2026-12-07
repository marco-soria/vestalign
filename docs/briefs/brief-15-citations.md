# Brief #15 — Citations: deterministic prospectus excerpts in the recommendation snapshot

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`; Docker Desktop running):
1. `git switch main; git pull --ff-only`. This file is in `docs/briefs/` (committed on the branch).
2. `claude` → `Read docs/briefs/brief-15-citations.md and execute it. Present your plan first and wait for my approval.`

| Item | Value |
| --- | --- |
| Branch | `feat/citations` |
| PR title (exact, becomes the squash commit) | `feat: add deterministic prospectus citations to recommendations` |
| Phase | 3 Recommendation |

---

## Goal
Every recommended instrument (primary pick and shortlist) carries two citations from its summary prospectus,
`Investment Objective` and `Principal Risks`: a short excerpt, the section, the source document and a link. Citations are
chosen by rule (no search, no model), built when the recommendation is created and stored in the immutable snapshot.

## Context
- Binding: `planning-baseline.md` section 5 item 5, ADR-0002, ADR-0007 (with amendments: PDF not stored, one current
  document, older documents kept), `AGENTS.md`, `.claude/rules/*`, `decisions.md` (Brief #14 delta: the snapshot stores
  the prospectus document id that was current at creation; reason parameters as strings in ordinal key order; Brief #12:
  section text is admin-only until citations).
- Planning decisions for this brief (record them in the delta):
  - **Citations are built at creation and stored in the snapshot**, from the document id captured then. A prospectus
    ingested later never changes an existing recommendation (immutability). Recommendations created before this brief
    have no stored citations: the response says so with `Notice.CitationsUnavailable` (development data only).
  - **Citation policy v1 in code** (`CitationPolicies.V1`, same pattern as the other policies): sections
    `InvestmentObjective` then `PrincipalRisks`; excerpt limit 500 characters each; its version is stored in the snapshot.
  - **Excerpt rule (pure, deterministic):** normalize whitespace (collapse runs, join words hyphenated across line
    breaks only when the hyphen ends a line), keep the text whole when it fits; otherwise cut at the last sentence end
    (`. `, `? `, `! `) at or before the limit when that keeps at least 200 characters, else at the last space before the
    limit, and append `…`; mark `truncated`. Never cut inside a word, except a single token longer than the limit, which is
    cut at the limit without splitting a surrogate pair.
  - **Missing data is a reason code, not an error:** no document captured → `Citation.ProspectusNotIngested` (the
    citation carries only the summary prospectus link); section missing in the document → `Citation.SectionMissing`.
  - **Excerpts are public only through the owner's recommendation.** The admin-only section text endpoint stays
    admin-only.

## Environment rules
Never push; no new packages expected; `-Snapshot` first, `-Stop` last. No Vanguard text in tests or fixtures.

## Tasks

### 1. Branch
`git switch -c feat/citations`; commit this brief (`docs: add Brief #15`) unless it is already on `main`.

### 2. Domain
- `Citations/ExcerptBuilder` (pure) implementing the excerpt rule; `CitationPolicy` / `CitationPolicies.V1`.
- `Citation` value object: section kind, excerpt (nullable), `Truncated`, document id (nullable), document hash prefix,
  document ingested at, page count, source (fetched URL or `Uploaded`), summary prospectus URL, status code
  (`Citation.Included`, `Citation.ProspectusNotIngested`, `Citation.SectionMissing`).
- `Recommendation`: each instrument snapshot in the primary pick and shortlist gets its citations; the aggregate stores
  `CitationPolicyVersion`. Still no mutators.

### 3. Application
- Port: `IProspectusReadService.GetSectionsAsync(documentIds, kinds)` (one query for all recommended instruments).
- `CreateRecommendation` builds citations after ranking, for the primary pick and the shortlist only (not for every
  evaluated instrument).
- `GetRecommendation` returns stored citations; for a snapshot without them, `citations: null` per instrument and
  `Notice.CitationsUnavailable`.

### 4. Infrastructure
Store citations inside the existing `details` jsonb (no new table); add `citation_policy_version` (nullable for old
rows) with a migration `AddCitationPolicyVersion`. Keep the ordinal key order rule so read and create responses are
identical.

### 5. Api
`POST` and `GET /api/v1/assessments/{id}/recommendation` responses gain, per recommended instrument, `citations`:
`[{ section, status, excerpt, truncated, document: { id, hashPrefix, ingestedAt, pageCount, source }, summaryProspectusUrl }]`,
plus `citationPolicyVersion`. The response keeps `attribution` and `disclaimer`; add to `attribution`: "Excerpts from
Vanguard summary prospectuses, quoted for educational purposes; read the full document at the linked source."

### 6. Docs
`planning-baseline.md` section 5 item 5 updated with the excerpt rule and limits; contract status unchanged.

## Acceptance criteria
- [ ] With synthetic prospectuses ingested for the golden-case instruments, a Balanced 6–10 recommendation has two
      `Included` citations for `VBIAX` and for each shortlisted instrument, each ≤ 501 characters (500 + `…`).
- [ ] An instrument without an ingested document → two `Citation.ProspectusNotIngested` citations with the link.
- [ ] A document without `Principal Risks` → `Citation.SectionMissing` for that section only.
- [ ] Ingesting a new prospectus after a recommendation exists leaves that recommendation's citations byte-identical
      (`GET` before and after).
- [ ] `POST` (201) and later `GET` return identical JSON for citations.
- [ ] Ownership: user B gets 404 (no excerpt leaks through another user's assessment id).
- [ ] No excerpt text in logs (log capture test). Build 0 warnings; all tests green locally and in CI.

## Tests
- **Unit (Domain):** excerpt builder table: shorter than the limit, exactly at the limit, sentence end before the limit
  (≥ 200 kept), sentence end too early (falls back to a space), a single 600-character token with no space (cut at the
  limit without splitting a surrogate pair),
  whitespace and hyphen joins, Unicode text; citation statuses; policy table.
- **Unit (Application):** citations only for primary and shortlist; one sections query; missing document; missing
  section; old snapshot → `Notice.CitationsUnavailable`.
- **Integration (HTTP, Testcontainers):** acceptance items above using synthetic PDFs uploaded through the admin
  endpoint (generated with PdfPig's builder), ownership, log capture.
- **Architecture:** unchanged rules green.

## Rules to respect
`AGENTS.md`, `.claude/rules/*`, ADR-0002, ADR-0007. English everywhere. No model, no search, no Vanguard text in the repo.
Amend ADR-0007 only if a decision in it changes (expected: an amendment line saying citations are built at creation and
stored in the snapshot).

## Out of scope
UI (#16), narrative (Phase 4), semantic search (Phase 3b), recomputing old recommendations, citations for
non-recommended instruments, public section text outside recommendations.

## Commit plan (no push)
1. `docs: add Brief #15` (if not on `main`)
2. `feat: add the excerpt builder and citation policy v1`
3. `feat: build and store citations when a recommendation is created`
4. `feat: return citations in the recommendation responses`
5. `test: add citation integration tests with synthetic prospectuses`
6. `docs: update the baseline citation rule and ADR-0007 amendment`
7. `docs: add Brief #15 decisions delta` (last; include the planning decisions above)

## Pull request
Body in `.git/vestalign-pr-body.md` following the template; test counts and a sample citation JSON from a synthetic
document. Title exactly as in the header.

## Report back
Plan versus result, deviations, test counts, Close-out block with the owner's commands (push, `gh pr create` with the
exact title and body file, then `git switch main; git pull --ff-only; git branch -D feat/citations`), and the Decisions
delta already committed.

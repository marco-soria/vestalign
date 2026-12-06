# Brief #11a — Documentation reconciliation: ADR amendments, ADR-0009 and the baseline roadmap

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`):
1. `git switch main; git pull --ff-only`. This file is in `docs/briefs/` (committed on the branch).
2. `claude` → `Read docs/briefs/brief-11a-docs-reconciliation.md and execute it. Present your plan first and wait for my approval.`

| Item | Value |
| --- | --- |
| Branch | `docs/reconcile-adrs-and-baseline` |
| PR title (exact, becomes the squash commit) | `docs: reconcile ADRs and the planning baseline with what is implemented` |
| Phase | Between Phase 2 briefs (documentation only, no code) |

---

## Goal
ADRs and `docs/planning-baseline.md` describe what VestAlign actually is after Briefs #1–#11. Adopt one convention so
they stay true: ADR text is never rewritten; deviations become **Amendments** at the end of the ADR in the same PR;
a change of substance gets a new ADR that supersedes the old one. Write ADR-0009 (semantic exploration with pgvector),
which the session-2 decisions promised.

## Context
- Owner request (2026-12-06): ADRs drifted twice (ADR-0006 provisioning verb, ADR-0007 import mechanism) and ADR-0007
  and the baseline still call pgvector optional.
- Binding: `docs/decisions.md` (all deltas; session 2: VA-D-025..031, VA-R-005..007; the Brief #11 delta for the
  startup import), `docs/adr/`, `docs/planning-baseline.md`.
- ADR-0008 is "Compose deployment shape" (Brief #7), so the semantic ADR is **ADR-0009** (as recorded in Brief #7).
- Planning decisions for this brief (record them in the delta):
  - **ADR convention (option C):** never rewrite an accepted ADR's sections. Add an `## Amendments` section at the end
    with dated one-line entries (`YYYY-MM-DD — VA-D-xxx: what is now true (Brief #n)`) and set Status to
    `Accepted, amended`. A change of substance → new ADR; the old one gets Status `Superseded by ADR-00xx` (whole) or
    an amendment pointing to it (part).
  - **ADRs stay at decision level.** HTTP verbs, mechanisms and file layouts belong in briefs and deltas.
  - **Phase close-out:** the last brief of each phase reconciles ADRs and the baseline (roadmap status, sections that
    changed). Phase 1 is reconciled here.

## Tasks

### 1. Branch
`git switch -c docs/reconcile-adrs-and-baseline`; commit this brief (`docs: add Brief #11a`) unless already on `main`.

### 2. Audit (report it before editing)
Read every delta in `docs/decisions.md` and list each decision that contradicts or refines an ADR's **decision**
(not mere implementation detail). Expected at least: ADR-0006 (provisioning; already amended in #11), ADR-0007
(startup import; already amended in #11; pgvector optional → superseded in part by ADR-0009), ADR-0004 (pgvector
extension timing). Report other candidates with your reasoning; amend only those that change a decision, and leave
implementation details to the deltas. Do not invent decisions.

### 3. ADR amendments
- Every amended ADR: `## Amendments` at the end, Status `Accepted, amended`, entries dated and linked to the VA-D.
- ADR-0007: add `2026-12-06 — VA-D-025..031: semantic search over prospectus chunks is in scope with offline
  embeddings; superseded in part by ADR-0009.`
- ADR-0004: add the pgvector entry (extension created by the Phase 3b migration, not optional) referring to ADR-0009.
- `docs/adr/README.md`: Status column updated; add ADR-0009.

### 4. ADR-0009 "Semantic exploration with pgvector and offline embeddings" (write it as below)
- **Status:** Accepted. **Date:** 2026-12-06.
- **Context:** pgvector is part of the final scope (owner, VA-D-025). Constraints: no API keys or model in the VPS
  until the joint Phase 6 AI decision; the API runs within ~512 MB (contract row 12); profile, eligibility, ranking and
  citations are deterministic (ADR-0002). The universe is small (37 funds, a few hundred prospectus chunks).
- **Decision:**
  - Embeddings are computed **offline** by a development-only tool (Aspire + local Ollama, as FinGuard ADR-0015) and
    shipped as a seed file; the deployed API only stores vectors and runs pgvector queries. No embedding model,
    key or extra memory in production.
  - Chunk id `<ticker>:<document sha256 prefix>:<section>:<index>`; the seed stores id, model name, model digest,
    dimension and vector, never text. Vectors whose document hash differs from the ingested prospectus are skipped and
    reported stale; the UI hides semantic results for that fund.
  - v1 features need no runtime embedding: **Similar instruments** (nearest neighbours of a recommended fund, filtered
    by the user's eligibility) and **Explore by risk topic** (a curated topic list whose query vectors are precomputed
    with the same model). Free-text semantic search waits for the joint Phase 6 AI decision.
  - Semantic results never change the profile, eligibility or ranking; they are shown below the recommendation with
    the same citation format.
  - HNSW index, cosine distance; `vector` extension created by a migration in Phase 3b; `Pgvector.EntityFrameworkCore`
    only in Infrastructure. The model (license, dimension) is chosen and pinned in the brief that builds the tool.
  - The shared VPS PostgreSQL must run a pgvector image (amendment request VA-AR-001, required).
- **Consequences:** semantic features cost nothing at runtime and stay reproducible; content refreshes need an offline
  re-run; the seed is tied to one model version.
- **Alternatives considered:** runtime embeddings through a hosted API (needs keys; Phase 6 decision); a local
  embedding model container on the VPS (memory on a small shared VPS); an in-process ONNX model (breaks the memory
  budget and contract row 12); PostgreSQL full-text search only (kept for the deterministic citations; no semantic
  similarity).

### 5. Baseline (`docs/planning-baseline.md`)
- Section 2 table: add ADR-0008 and ADR-0009 rows.
- Section 4: the manifest is imported at startup (newest shipped snapshot, upsert by ticker, admin `IsActive` kept,
  missing instruments deactivated, never deleted).
- Section 7 roadmap, replaced by this table (status as of today):

  | Phase | Briefs | Status |
  | --- | --- | --- |
  | 0 Foundations | #1 hygiene · #2 skeleton · #3 SPA · #3a theme toggle · #4 test stack · #5 building blocks · #6 identity · #7 Compose readiness | Done |
  | 1 Risk profile | #8 suitability domain · #9 assessments API · #10 questionnaire, result, history, methodology + E2E | Done |
  | 2 Instruments | #11 catalog model + import · #11a docs reconciliation · #12 prospectus ingestion · #13 catalog UI, admin actions, bundle-size investigation | In progress |
  | 3 Recommendation | #14 eligibility + ranking + snapshot · #15 citations · #16 recommendation UI | Planned |
  | 3b Semantic exploration | #17 offline chunk-embedding tool + seed import · #18 similar instruments + risk topics | Planned (ADR-0009) |
  | 4 Narrative | #19 template narrator · #20 optional context narrator | Planned |
  | 5 Readiness | #21 hardening, data deletion, JSON logs, memory, status table rows 1–14 | Planned |

  Cut order if time runs short: the context narrator (#20) first, then the risk-topic explorer.
- Section 9 risks: mark VA-R-001 and VA-R-004 as superseded (by VA-R-005 and VA-D-031); add VA-R-008 (Aspire held at
  17.0.0) and VA-R-019 (bundle size) as open.
- Add a short "Documentation rules" paragraph under section 2 with the ADR convention.

### 6. Rules
- `AGENTS.md` (Conventions): "If a brief deviates from an ADR's decision, the same PR adds an entry to that ADR's
  `## Amendments` section; a change of substance needs a new ADR. Never rewrite an accepted ADR's sections."
- `.github/pull_request_template.md` checklist: "ADR amended or new ADR added if a decision changed".
- `CLAUDE.md` stays under 40 lines (no change needed unless you see one).

### 7. Decisions delta (last commit)
The three planning decisions above, the audit result, and next step: Brief #12 (prospectus ingestion).

## Acceptance criteria
- [ ] Audit table in the PR body (ADR, decision in conflict, VA-D, action taken / not taken and why).
- [ ] No accepted ADR section text changed (check with `git diff` that edits are only Status lines, `## Amendments`
      sections, the README index and the new ADR-0009).
- [ ] Baseline sections 2, 4, 7, 9 updated as above; nothing else in the baseline changed.
- [ ] CI green (hygiene: decisions append-only).

## Out of scope
Any code, test or configuration change; new decisions beyond the convention.

## Commit plan (no push)
1. `docs: add Brief #11a` (if not on `main`)
2. `docs: amend ADRs with implemented decisions`
3. `docs: add ADR-0009 for semantic exploration with offline embeddings`
4. `docs: update the planning baseline roadmap and catalog sections`
5. `docs: add the ADR amendment rule to agent rules and the PR template`
6. `docs: add Brief #11a decisions delta`

## Report back
The audit table, the list of files changed, Close-out block with the owner's commands (push, `gh pr create` with the
exact title and `.git/vestalign-pr-body.md`, then `git switch main; git pull --ff-only; git branch -D
docs/reconcile-adrs-and-baseline`), and the Decisions delta already committed. After the merge the owner re-uploads
`docs/planning-baseline.md`, the ADRs and `AGENTS.md` to the Claude project.

# Brief #21 — Readiness: JSON logs, delete my data, security checks, memory under load, status for FinGuard

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`; Docker Desktop running):
1. `git switch main; git pull --ff-only`; `git -C $env:TEMP\finguard-ref pull --ff-only` (read-only reference).
2. `claude` → `Read docs/briefs/brief-21-readiness-hardening.md and execute it. Present your plan first and wait for my approval.`

| Item | Value |
| --- | --- |
| Branch | `feat/readiness-hardening` |
| PR title (exact, becomes the squash commit) | `feat: add JSON console logs, data deletion, security checks and a memory measurement for the VPS` |
| Phase | 5 Readiness (first of two; #22 is the README and documentation close-out) |

---

## Goal
VestAlign meets every row of the joint contract v5 that it can meet before the VPS exists: structured JSON logs
(row 8, needed before FinGuard's V3), a user can delete all their data, the public surface is checked by tests, and the
api's memory is measured under a small load. The agent writes an untracked status file the owner sends to FinGuard.

## Context
- Binding: the contract v5 (`docs/vps-joint-deploy-contract.md`; rows 1–16 are acceptance criteria), ADR-0001 to
  ADR-0010, `AGENTS.md`, `.claude/rules/*`, `docs/decisions.md` (newest delta: Brief #20).
- FinGuard planning (D-491, 2026-12-08): VestAlign's status for v5 is accepted; V1 (VPS bootstrap) needs nothing from
  VestAlign. Before V2: confirm the first real `images.yml` run (full-SHA and `main` on the same digest). Before V3:
  JSON console logs. V2 will give VestAlign the `TRUSTED_PROXY_CIDR` value (the `dokploy-network` subnet); it is an
  environment value set in Dokploy, not a code change.
- Aspire: both repositories are still on 17.0.0 and FinGuard's V1 started on it. VA-R-008 ("move together before V1")
  is overtaken: close it as "both stay on 17.0.0; a later move is coordinated by FinGuard".
- Open risks to triage in the plan (propose close / keep / fix for each): VA-R-021, VA-R-025, VA-R-026, VA-R-027,
  VA-R-029, VA-R-032, VA-R-034 to VA-R-038, and any other open `VA-R` you find.

### Planning decisions (record them in the delta)
| Topic | Decision | Rejected |
| --- | --- | --- |
| JSON logs | Outside Development the api writes one JSON object per line to stdout (`AddJsonConsole`: UTC ISO-8601 timestamps, scopes on, no indentation), configured in ServiceDefaults, so Compose needs no extra variable. Development keeps the simple console. Message templates and the logging rules are unchanged (no answers, scores, tokens, narrative or prospectus text) | A logging library (Serilog): not needed |
| Web logs | nginx access logs stay as they are (no query strings carry personal data); JSON for nginx only if FinGuard asks in V3 | |
| Delete my data | `DELETE /api/v1/me`: deletes the user's recommendations, assessments and user row in one transaction; 204, idempotent (a second call 204); then the SPA signs out. The Entra account is not touched; the page says so and that signing in again starts fresh | Soft delete; deleting the Entra account from the api (needs Graph permissions) |
| Delete UX | A "Your data" page (or section under the account menu): what is stored, the delete button, a confirm dialog that requires typing `DELETE`, the result. English copy below | One-click delete |
| Public surface test | One test enumerates every mapped endpoint and fails unless it is in an explicit allowlist of anonymous endpoints (`/health`, `/alive`, `/api/v1/version`, `/api/v1/methodology` and any other already anonymous by decision) or requires authentication; admin endpoints require `Catalog.Admin`. A new endpoint without a decision fails the build | Reviewing by hand |
| Production surface | Tests in Production mode: no Scalar or OpenAPI document, no `/dev/token`, ProblemDetails without stack traces or exception text | |
| Dependency audit | CI step: `dotnet list package --vulnerable --include-transitive` fails on any finding; `pnpm audit --audit-level high` fails on high or critical. Findings today are fixed or listed in the report | |
| Memory | `scripts/compose-smoke.ps1 -Load` (or a sibling script) runs a fixed mix against the Compose stack with the dev sign-in unavailable: health, version, catalog reads, methodology; plus an authenticated mix in local Aspire through the dev token (create assessment, create recommendation, read it, exploration) for a few minutes. Report peak and settled `docker stats` memory for the api in Compose; no `mem_limit` change (V1/V2 decide) | A load-testing tool dependency |
| Status file | The agent writes `.git/vestalign-status-for-finguard.md` (untracked by construction): contract rows 1–16 with status and evidence, the `images.yml` digest confirmation (latest run on `main`: both tags, both digests, equal), JSON logs done, memory figures, and "waiting for V2: `TRUSTED_PROXY_CIDR`" | A committed file |

### UI copy for "Your data" (English, exact)
- Title: **Your data**
- Body: "VestAlign stores your sign-in identifier, your questionnaire answers, your risk profiles and your
  recommendations. It stores no name and no email address."
- Button: **Delete my data**
- Dialog: "This permanently deletes your answers, risk profiles and recommendations. It cannot be undone. Your sign-in
  account is not deleted; if you sign in again, you start with no data. Type DELETE to confirm."
- Dialog buttons: **Delete permanently**, **Cancel**
- After deletion: "Your data has been deleted." (then sign out)
If the stored data differs from the body text (check the user table), adjust the sentence and report it.

## Environment rules
Never push; `-Snapshot` first, `-Stop` last; pnpm only; no personal data in logs; no calls to Vanguard; no model.

## Tasks
1. **Branch** `feat/readiness-hardening`; commit this brief (`docs: add Brief #21`).
2. **Logs:** JSON console outside Development; compose-smoke asserts that every api log line it reads parses as JSON
   and that the startup lines (migrations, catalog, embeddings, context catalog) are present.
3. **Delete my data:** command, endpoint, transaction, tests; SPA page, dialog, sign-out; E2E.
4. **Surface tests:** endpoint enumeration with the anonymous allowlist and admin rule; Production-mode tests.
5. **CI:** dependency audit steps; fix or report findings.
6. **Memory:** load script, measurements, numbers in the contract's VestAlign status (row 12).
7. **Risk triage:** apply the plan's close / keep / fix list; small fixes only (for example VA-R-029, if cheap).
8. **Contract:** VestAlign status rows 8, 12, 13 and any changed row; nothing above the `---` line.
9. **Status file** `.git/vestalign-status-for-finguard.md` as described; show it in the report.

## Acceptance criteria
- [ ] In Compose every api log line is a JSON object; no line contains answers, scores, narrative or excerpt text
      (smoke check plus a test with a capturing logger over the create-assessment and create-recommendation paths).
- [ ] `DELETE /api/v1/me` removes exactly the caller's rows; another user's data is untouched; second call 204;
      after deletion `POST /api/v1/me` provisions a fresh user and the history is empty.
- [ ] The endpoint enumeration test fails when a temporary anonymous endpoint is added (shown in the report), and
      passes on the real set.
- [ ] Production mode: no `/scalar`, no `/openapi/v1.json`, no `/dev/token`, no stack traces.
- [ ] CI audit steps run in the PR; result reported.
- [ ] Memory: peak and settled api memory in Compose under the load mix, three runs.
- [ ] Build 0 warnings; all suites green; E2E twice; `-Stop` → "Still running: none"; compose stack down.

## Tests
- **Unit:** log formatting selection by environment; delete command handler.
- **Integration:** delete (isolation, idempotency, re-provision), surface enumeration, Production-mode checks, the
  capturing-logger privacy test.
- **SPA (Vitest):** "Your data" page, dialog requires `DELETE`, error state.
- **E2E:** dev user creates an assessment and a recommendation, deletes their data, signs in again, history empty.
- **Smoke:** JSON log lines; startup lines; load mix.

## Rules to respect
`AGENTS.md`, `.claude/rules/*`, the contract. English everywhere.

## Out of scope
README overhaul, architecture diagram, screenshots and the final docs reconciliation (Brief #22); data export;
deleting the Entra account; VPS work (FinGuard's V1–V3).

## Commit plan (no push)
1. `docs: add Brief #21`
2. `feat: write JSON console logs outside development`
3. `feat: let a user delete all their data`
4. `test: guard the public surface and the production endpoints`
5. `ci: audit .NET and pnpm dependencies`
6. `chore: measure api memory under a load mix and triage open risks`
7. `docs: update the contract status for rows 8, 12 and 13`
8. `docs: add Brief #21 decisions delta` (last)

## Pull request
Body in `.git/vestalign-pr-body.md` following the template; test counts, memory table, audit result, E2E twice.
Title exactly as in the header.

## Report back
Plan versus result, deviations, the risk triage table, the content of `.git/vestalign-status-for-finguard.md`,
Close-out block with the owner's commands (push, `gh pr create` with the exact title and body file, then
`git switch main; git pull --ff-only; git branch -D feat/readiness-hardening`), and the Decisions delta already
committed.

# Brief #13 — Catalog UI, admin actions with optimistic concurrency, bundle size, Phase 2 close-out

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`; Docker Desktop running):
1. `git switch main; git pull --ff-only`. This file is in `docs/briefs/` (committed on the branch).
2. `claude` → `Read docs/briefs/brief-13-catalog-ui.md and execute it. Present your plan first and wait for my approval.`

| Item | Value |
| --- | --- |
| Branch | `feat/catalog-ui` |
| PR title (exact, becomes the squash commit) | `feat: add the catalog pages and admin actions with optimistic concurrency` |
| Phase | 2 Instruments (last brief: includes the phase close-out) |

---

## Goal
Signed-in users browse the 37 instruments and see each one's details and prospectus status. A catalog admin can
activate or deactivate an instrument (protected by `xmin` → `ETag` / `If-Match`) and ingest its prospectus (fetch or
upload) from the UI. The initial bundle goes back under its 500 kB warning budget (VA-R-019). Phase 2 closes with the
documentation reconciliation required by VA-D-175.

## Context
- Binding: `AGENTS.md`, `.claude/rules/*`, ADR-0004 (concurrency: `412` stale, `428` missing), ADR-0006 (`CatalogAdmin`),
  ADR-0007 and ADR-0009 (with amendments), `planning-baseline.md` sections 4 and 7, `docs/decisions.md` (Brief #11 and
  #12 deltas; VA-R-019 bundle size; VA-D-173..175 documentation rules).
- API already there: `GET /api/v1/instruments` (+ `{ticker}`), `GET /api/v1/instruments/{ticker}/prospectus`, the two
  admin ingestion endpoints (#12). This brief adds the activate/deactivate endpoints.
- Planning decisions for this brief (record them in the delta):
  - **State changes are explicit actions**, not a generic PATCH: `POST …/activate` and `POST …/deactivate`.
  - **`ETag` is the `xmin` value** (quoted) on `GET /api/v1/instruments/{ticker}`; both actions require `If-Match`
    and return `204` with the new `ETag`.
  - **Labels for enums live in the SPA** (`Etf` → "ETF", `MutualFund` → "Mutual fund", asset and horizon classes),
    like the reason texts; a spec fails on a missing label.
  - **The catalog stays sign-in only** (decided in #11); no public catalog page in this version.

## Environment rules
Never push; pnpm only; versions resolved at execution time; `-Snapshot` first, E2E with `-StartAspire -DevAuth`,
`-Stop` last. No call to Vanguard (UI ingestion in E2E uses a synthetic PDF and the fetch path uses no real network).

## Tasks

### 1. Branch
`git switch -c feat/catalog-ui`; commit this brief (`docs: add Brief #13`) unless it is already on `main`.

### 2. Backend: activate / deactivate
- `Features/Catalog/ActivateInstrument`, `DeactivateInstrument` (commands with the expected version); repository
  update with the `xmin` concurrency token; `DbUpdateConcurrencyException` → `PreconditionFailed`
  (`Instrument.VersionMismatch`). Already in the target state → `204` without a write (idempotent).
- `POST /api/v1/admin/instruments/{ticker}/activate|deactivate`: `CatalogAdmin`, rate `reads`, `If-Match` required
  (`428 Instrument.VersionRequired` when missing, `412` when stale), `204` + `ETag`.
- `GET /api/v1/instruments/{ticker}` returns `ETag`.
- Both actions invalidate `ICatalogCache`.

### 3. SPA: pages
| Route | Guard | Content |
| --- | --- | --- |
| `/catalog` | `authGuard` + `provisionedGuard` | Material table: ticker, name, vehicle, asset class, category, risk ("3 of 5"), expense ratio (%), active (admins see inactive rows when the "Show inactive" toggle is on). Filters: asset class, maximum risk. Sort: ticker, expense ratio, risk. Paginator (20). Attribution and disclaimer under the table. |
| `/catalog/:ticker` | same | All attributes with labels, horizon class and minimum horizon, equity share and target year when present, external links (`rel="noopener noreferrer"`, opens in a new tab, marked as external), prospectus status (ingested date, pages, section list with lengths, or "Not ingested yet"), attribution and disclaimer. |
| Admin panel on the detail page | visible only when `isCatalogAdmin` | Activate / Deactivate with a confirm dialog (sends `If-Match`; on 412 reloads and says "This instrument changed. Review it and try again."). "Fetch prospectus" and "Upload PDF" (accept `application/pdf`, client check ≤ 10 MB, the server stays authoritative). Shows the ingestion result: Created / Unchanged, sections found, missing, warnings, or the error text for each `Prospectus.*` code. Buttons use `aria-disabled` while busy. |

- Header: "Catalog" link when signed in. `core/api/catalog-api.ts`, `prospectus-api.ts`, `admin-catalog-api.ts`
  (typed; the ETag is read from the response header). `core/catalog/labels.ts` for enum labels and `Prospectus.*`
  error texts.

### 4. Bundle size (VA-R-019)
- Measure first: `pnpm build` with stats (`--stats-json`) and an analyzer run through `pnpm dlx` (report which tool);
  list what moved into the initial chunk between 444 kB (before #10) and 507 kB.
- Fix the cause (typical: a Material module or a heavy service imported by the shell, the home page or a guard; eager
  imports in `app.config.ts`); every feature route lazy, including the catalog pages.
- Target: initial bundle under 500 kB raw with the catalog pages added. If the target cannot be met, stop and report
  the numbers and the options before changing any budget.
- Record before/after numbers in the PR body and the delta.

### 5. E2E (Playwright, local)
`catalog.e2e.ts` (list, filter by asset class, open a detail, external links present), `catalog-admin.e2e.ts`
(`admin` deactivates and re-activates an instrument; `investor` sees no admin panel; upload of a synthetic PDF
generated by a test helper → Created then Unchanged), `a11y.e2e.ts` extended to `/catalog` and a detail page. Run the
whole suite twice.

### 6. Phase 2 close-out (VA-D-175)
- Audit Briefs #11–#13 deltas against the ADRs; add `## Amendments` entries where a decision changed (expected: none
  beyond those already made; report the audit table either way).
- `planning-baseline.md`: section 7, Phase 2 → `Done`; section 4 reflects ingestion (PDF not stored, one current
  document, fetch rules, admin actions); section 9 updates VA-R-019 (closed or open with numbers).
- `README.md`: Phase 2 done; screenshots of the catalog list and detail (light and dark) via the `@screenshots` spec.

## Acceptance criteria
- [ ] `If-Match` flow: correct ETag → 204 + new ETag; stale → 412; missing → 428; investor → 403; signed-out → 401.
- [ ] A deactivated instrument disappears from the default list (and from the cached active catalog) and appears with
      "Show inactive"; reactivation restores it.
- [ ] Initial bundle < 500 kB raw (or a stop-and-report as in task 4).
- [ ] E2E green twice; axe no serious/critical violations; Vitest, lint, build, backend tests green; CI green after push.
- [ ] Keyboard-only use of the list, detail and admin panel; 320 px width works.
- [ ] Phase 2 close-out done (audit table, baseline, README); `-Stop` → "Still running: none".

## Tests
- **Unit (Application):** activate/deactivate (version mismatch, idempotent no-op, not found).
- **Integration (HTTP):** the `If-Match` matrix above; concurrent deactivate with the same ETag → one 204 and one 412;
  cache invalidated (list reflects the change at once); authorization matrix.
- **Vitest:** list (query params for filters, sort and paging; inactive toggle only for admins), detail (labels,
  external link attributes, prospectus states), admin panel (confirm dialog, 412 reload, upload size check, each
  ingestion result and error text), labels coverage, header link.
- **E2E:** task 5.

## Rules to respect
`AGENTS.md`, `.claude/rules/*`, ADR-0004, ADR-0006, ADR-0007. English everywhere. No Vanguard text in fixtures.

## Out of scope
Recommendations (Phase 3), public catalog, editing instrument attributes (they come from the manifest), scheduled
ingestion, prospectus section text for non-admins (#15).

## Commit plan (no push)
1. `docs: add Brief #13` (if not on `main`)
2. `feat: add instrument activate and deactivate with optimistic concurrency`
3. `feat: add the catalog list and detail pages`
4. `feat: add the admin panel for instrument state and prospectus ingestion`
5. `perf: bring the initial bundle back under budget`
6. `test: add catalog end-to-end tests`
7. `docs: close Phase 2 (ADR audit, baseline, README)`
8. `docs: add Brief #13 decisions delta` (last; include the planning decisions above)

## Pull request
Body in `.git/vestalign-pr-body.md` following the template; test counts, both E2E runs, bundle before/after,
screenshots, the audit table. Title exactly as in the header.

## Report back
Plan versus result, deviations, bundle numbers, Close-out block with the owner's commands (push, `gh pr create` with
the exact title and body file, then `git switch main; git pull --ff-only; git branch -D feat/catalog-ui`), and the
Decisions delta already committed. After the merge the owner re-uploads `decisions.md`, `planning-baseline.md` and any
amended ADR to the Claude project.

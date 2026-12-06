# Brief #11 — Instrument catalog: model, catalog policy and seed import of the Vanguard sample

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`; Docker Desktop running):
1. `git switch main; git pull --ff-only`. This file is in `docs/briefs/` (committed on the branch).
2. `claude` → `Read docs/briefs/brief-11-catalog-model.md and execute it. Present your plan first and wait for my approval.`

| Item | Value |
| --- | --- |
| Branch | `feat/catalog-model` |
| PR title (exact, becomes the squash commit) | `feat: add the instrument catalog with the Vanguard sample import` |
| Phase | 2 Instruments (first brief) |

---

## Goal
The 37 instruments of `samples/instruments/vanguard-sample-2026-12-05.json` become a versioned catalog in PostgreSQL,
imported automatically and idempotently at startup, readable through the API. The catalog policy (horizon class →
minimum horizon) is defined in code now, ready for eligibility in Phase 3. No prospectus ingestion and no UI yet.

## Context
- Binding: `docs/planning-baseline.md` section 4, `samples/instruments/README.md` (field meanings), ADR-0004, ADR-0007,
  `AGENTS.md`, `.claude/rules/*`, `docs/decisions.md` (VA-D-010, VA-D-017, VA-D-023 Wellington/Wellesley stay).
- Planning decisions for this brief (record them in the delta):
  - **Import at startup, not by an admin call.** After migrations, under the same advisory lock, the API imports the
    newest manifest shipped with it when its snapshot date is newer than the last imported one. No manual step on the
    VPS (contract row 5 spirit). The manifest is an embedded resource of Infrastructure, linked from `samples/`.
  - **Import rules:** upsert by ticker; Vanguard and VestAlign attributes come from the manifest; new instruments
    start active; an existing instrument keeps its `IsActive` (an admin decision in #13 survives a refresh); an
    instrument missing from a newer snapshot is deactivated, never deleted (recommendation snapshots may point to it).
    Each import writes a `catalog_snapshots` row (snapshot date, source, imported at, counts added / updated /
    deactivated).
  - **An invalid manifest fails the start** (it ships with the code, so it is a bug, not user input). Validation:
    required fields, enum values, risk 1–5, expense ratio 0 ≤ x < 2, minimum ≥ 0, equity share 0–100 only for
    allocation classes, target year only for `TargetDate`, unique tickers, `summaryProspectusUrl` https on the
    allow-listed host `personal1.vanguard.com`, other URLs https on `investor.vanguard.com` / `personal1.vanguard.com`.
  - **Catalog policy in code** (`CatalogPolicies.V1`, same pattern as `SuitabilityPolicies`): `Cash` 0, `ShortTermBond`
    1, `CoreBond` 3, `ConservativeAllocation` 3, `LongTermBond` 5, `ModerateAllocation` 5, `BroadEquity` 5,
    `ConcentratedEquity` 7 years; `TargetDate` has no fixed minimum (its window rule is Phase 3).
  - **The catalog API requires sign-in** (fallback policy) for now; a public catalog page is a later UI choice.
  - **HybridCache** (in memory) holds the active catalog for Phase 3; the import invalidates it. Read endpoints may use
    the database directly.
- Owner request from Brief #10's close-out: add a rule to `AGENTS.md` (Conventions): "Never create a `git worktree`
  whose `node_modules` or other folders are links to the main checkout; measure and test in the normal checkout."

## Environment rules
Never push; versions only from CPM (HybridCache package already there); `-Snapshot` first, `-Stop` last.

## Tasks

### 1. Branch
`git switch -c feat/catalog-model`; commit this brief (`docs: add Brief #11`) unless it is already on `main`.

### 2. Domain (`VestAlign.Domain/Catalog/`)
- Value objects: `Ticker` (1–5 upper-case letters), `VanguardFundId` (4 digits), `ExpenseRatio` (decimal percent +
  as-of date), `HttpsUrl` (absolute https), enums `Vehicle` (`Etf`, `MutualFund`), `AssetClass` (`Cash`,
  `FixedIncome`, `MultiAsset`, `Equity`), `HorizonClass` (nine values above), `ManagementStyle` (`Index`, `Active`).
  Reuse `RiskLevel` and `EquityShare` from Brief #8.
- `Instrument` aggregate: id, the manifest fields, `IsActive`, `LastSnapshotDate`. Methods: `Create(...)`,
  `ApplySnapshot(...)` (updates attributes, keeps `IsActive`), `Deactivate()`, `Activate()` (both used by #13 and by the
  import). Invariants as in the validation list.
- `CatalogPolicy` / `CatalogPolicies.V1` with `MinimumHorizonYears(HorizonClass)` (`TargetDate` → none).

### 3. Application
- Ports: `IInstrumentRepository`, `ICatalogSnapshotRepository`, `ICatalogReadService`, `ICatalogCache`.
- `CatalogImporter` (application service): parse manifest DTOs → domain, compare with the last snapshot date, apply the
  import rules, write the snapshot row, invalidate the cache; returns counts. Pure enough to unit-test with fakes.
- Queries (`Features/Catalog/`): `ListInstruments` (paged; filters `assetClass`, `maxRiskLevel`, `active` (default
  true); sort `ticker` (default), `expenseRatio`, `riskLevel` with `-` for descending and `ticker` as tie-breaker),
  `GetInstrument` (by ticker; 404 `Instrument.NotFound`).

### 4. Infrastructure
- Migration `AddCatalog`: `vestalign.instruments` (all fields, unique `ticker`, `xmin` concurrency token for #13),
  `vestalign.catalog_snapshots`.
- Manifest loading: embedded resource linked from `samples/instruments/vanguard-sample-*.json`; the newest by the date
  in the file name; `System.Text.Json` DTOs with strict options (unknown properties rejected).
- Run the importer from `DatabaseMigrator` right after migrations, inside the advisory lock, then log the counts
  (no instrument data in logs beyond counts and the snapshot date).
- `ICatalogCache` with HybridCache (key per snapshot), registered in Infrastructure.

### 5. Api (`Endpoints/CatalogEndpoints.cs`)
- `GET /api/v1/instruments` → `PagedResponse<InstrumentSummary>` (`ticker`, `name`, `vehicle`, `assetClass`,
  `vanguardCategory`, `riskLevel`, `expenseRatioPercent`, `isActive`), policy `reads`.
- `GET /api/v1/instruments/{ticker}` → `InstrumentDetail` (all fields, URLs, `horizonClass`, `minimumHorizonYears`
  from the catalog policy, `snapshotDate`).
- Every catalog response includes `attribution`: "Fund data: public Vanguard information as of <snapshot date>.
  VestAlign is not affiliated with or endorsed by The Vanguard Group." and `disclaimer`.

### 6. Docs
`AGENTS.md` worktree rule; `samples/instruments/README.md` "Refreshing" section now says the API imports the newest
file at startup; `README.md` status (Phase 2 started).

## Acceptance criteria
- [ ] Empty database → start → 37 instruments, one snapshot row (37 added); restart → nothing changes (same counts,
      no new row).
- [ ] Spot values through the API: `VBIAX` expense 0.07, risk 3, equity share 60, `ModerateAllocation`, minimum horizon
      5; `VTHRX` target year 2030; `VTI` ETF, minimum 0, risk 4.
- [ ] A newer test snapshot without one ticker deactivates it and updates a changed expense ratio; an admin-style
      deactivated instrument stays inactive after a refresh.
- [ ] Two API instances starting together import once (advisory lock).
- [ ] Build 0 warnings; all tests green locally and in CI; `-Stop` → "Still running: none".

## Tests
- **Unit (Domain):** value objects (valid/invalid), `Instrument` invariants and `ApplySnapshot` keeping `IsActive`,
  `CatalogPolicies.V1` table.
- **Unit (Application):** importer with fakes: first import, same date (no-op), newer snapshot (add, update,
  deactivate), invalid manifest (each validation rule → specific error), cache invalidation called.
- **Integration (HTTP, Testcontainers):** seeded catalog (count, spot values), paging/filter/sort (including tie-break),
  404 for an unknown ticker, 401 without a token, attribution and disclaimer present, newer-snapshot import using a
  synthetic test manifest (test resources only), parallel start imports once.
- **Architecture:** existing rules; Application has no `System.Text.Json` attributes on domain types.

## Rules to respect
`AGENTS.md`, `.claude/rules/*`, ADR-0004, ADR-0007. English everywhere. No Vanguard page is fetched in this brief.

## Out of scope
Prospectus ingestion (#12), admin endpoints and catalog UI (#13), eligibility and ranking (Phase 3), embeddings
(Phase 3b), bundle-size investigation (#13).

## Commit plan (no push)
1. `docs: add Brief #11` (if not on `main`)
2. `feat: add catalog value objects, the instrument aggregate and catalog policy v1`
3. `feat: add the catalog importer`
4. `feat: persist the catalog and import the shipped manifest at startup`
5. `feat: add the instrument read endpoints`
6. `docs: add the worktree rule and update the catalog docs`
7. `docs: add Brief #11 decisions delta` (last; include the planning decisions above)

## Pull request
Body in `.git/vestalign-pr-body.md` following the template; test counts, import log line, spot-value calls. Title
exactly as in the header.

## Report back
Plan versus result, deviations, test counts, Close-out block with the owner's commands (push, `gh pr create` with the
exact title and body file, then `git switch main; git pull --ff-only; git branch -D feat/catalog-model`), and the
Decisions delta already committed.

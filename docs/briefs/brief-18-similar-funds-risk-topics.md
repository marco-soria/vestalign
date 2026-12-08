# Brief #18 — Similar funds and risk-topic exploration on the recommendation page

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`; Docker Desktop running):
1. `git switch main; git pull --ff-only`. This file is in `docs/briefs/` (committed on the branch).
2. `claude` → `Read docs/briefs/brief-18-similar-funds-risk-topics.md and execute it. Present your plan first and wait for my approval.`

| Item | Value |
| --- | --- |
| Branch | `feat/semantic-exploration` |
| PR title (exact, becomes the squash commit) | `feat: add similar funds and risk-topic exploration from the precomputed prospectus embeddings` |
| Phase | 3b Semantic exploration (second and last brief; closes Phase 3b) |

---

## Goal
Below a recommendation, a signed-in user can (a) see the eligible funds whose summary prospectus reads most like a
recommended fund and (b) pick a risk topic and see which eligible funds discuss it most closely, each with a prospectus
excerpt. Everything comes from the vectors imported in Brief #17 with pgvector queries; nothing changes the profile,
eligibility, ranking or the stored recommendation (ADR-0002, ADR-0009).

## Context
- Binding: ADR-0002, ADR-0007 (citations), ADR-0009 with its amendment, `AGENTS.md`, `.claude/rules/*`,
  `docs/decisions.md` (newest delta up to VA-D-307 / VA-R-034), `docs/planning-baseline.md`.
- Already built: `prospectus_chunk_embeddings` (vector, hash prefix, fingerprint), `risk_topic_embeddings`,
  `UsableChunks.Ids` (Domain), `Chunker` + `ChunkingPolicies.V1`, `RiskTopics.V1`, `IProspectusReadService
  .GetCurrentSectionsAsync`, `ExcerptBuilder`, citation attribution, `HybridCatalogCache` (tag invalidation pattern),
  recommendation snapshots with per-instrument outcomes, the recommendation page and its instrument cards.
- **VA-R-031:** every semantic result must be filtered with `UsableChunks` (hash prefix and fingerprint).
- Sanity check from #17 (VA-D-293): VOO → VIG, VYM, VUG; BND → VBIAX, VGSH, VGLT; VWINX → VBIAX, VWELX, VSMGX.
- VA-R-033 is closed: the first real `images.yml` run after #17a succeeded (owner, 2026-12-08). Record it in the delta.

### Planning decisions (record them in the delta)
| Topic | Decision | Rejected |
| --- | --- | --- |
| Scope | Both features are **recommendation-scoped**: candidates are instruments whose outcome in the stored snapshot is eligible **and** that are active now. The source fund for "similar" must be the primary or in the shortlist of that recommendation | Catalog-wide exploration (later, if wanted) |
| Similarity of funds | Cosine distance between per-fund **centroids**: the average of the fund's usable chunk vectors (pgvector `avg`), computed in SQL. Rank ascending by distance, tie-break by ticker (ordinal). Top **3**, the source fund excluded | Average pairwise chunk similarity (O(n²), used only for the #17 sanity check; report whether the top 3 for VOO, BND and VWINX differ) |
| Topic search | Distance between the topic vector and each usable chunk of the candidates (`<=>`, cosine); a fund's rank is its closest chunk. Top **5** funds, tie-break by ticker | Free-text search (Phase 6) |
| Exactness | With filters, results must be complete and exact: do not depend on HNSW recall (with ~440 rows an exact scan is fine; if the index is used, iterative scan must be on). An oracle test compares the SQL result with a brute-force computation over synthetic vectors | Trusting approximate search with filters |
| Evidence | Each result carries its **best-matching chunk**: section and excerpt rebuilt from the stored section with `ChunkingPolicies.V1`, cut with the citation rules (≤ 500 characters + "…"), plus the citation attribution. For "similar", the best chunk is the candidate chunk closest to the source centroid | Showing vector text from the seed (it has none) |
| No numbers | Responses expose **rank only**, never distances or scores (false precision; ADR-0002 spirit) | Showing a percentage |
| Stale funds | A fund without usable chunks is left out; the response returns `excludedWithoutCurrentEmbeddings` (count) and the UI says so | Showing stale results |
| Live, not stored | Results are computed on request and never stored in the snapshot; the response carries `model`, `chunkingPolicyVersion`, `riskTopicsVersion` | Freezing them in the recommendation |
| Cache | The usable-chunk set (ids + rebuilt chunk texts by id) lives in HybridCache with one tag, invalidated after a prospectus ingestion or upload that changes a document and after a seed import. Query results are not cached | Caching per request |
| Codes, not sentences | The API returns topic **codes**; the SPA owns the English labels (equal to the `RiskTopics.V1` labels) | Labels from the API |

### Endpoints (owner-scoped; another user's assessment → 404, as everywhere)
- `GET /api/v1/risk-topics` → `{ version, codes: [...] }` in `RiskTopics.V1` order (signed in, `reads` policy).
- `GET /api/v1/assessments/{id}/recommendation/similar/{ticker}` → 404 when there is no recommendation or the ticker is
  not its primary or shortlist.
- `GET /api/v1/assessments/{id}/recommendation/topics/{code}` → 404 for an unknown topic code.
- Result item: `ticker`, `name`, `rank`, `role` (`Primary` / `Shortlist` / `None`, from the snapshot), `match`
  (`section`, `excerpt`). Response: `items`, `excludedWithoutCurrentEmbeddings`, `model`, `chunkingPolicyVersion`,
  `riskTopicsVersion`, `attribution`, `disclaimer`. `reads` rate-limit policy; `Cache-Control: private, no-store`.

### UI copy (English, exact)
- Section heading: **Explore further**
- Note under it: "Exploration only. These results compare the wording of summary prospectuses using precomputed
  language embeddings. They are not recommendations and do not change your profile, eligibility or ranking."
- Card button: **Similar funds**. Panel title: "Eligible funds whose prospectus reads most like {ticker}".
- Topic area title: **Explore by risk topic**. Panel title: "Eligible funds whose prospectus discusses {topic} most
  closely".
- Topic labels: Interest rate risk, Credit risk, Inflation risk, Currency risk, Emerging markets risk, Concentration
  risk, Stock market declines, Liquidity risk (use the `RiskTopics.V1` labels if they differ, and report it).
- Badges: "Your primary pick", "In your shortlist".
- Empty: "No other eligible fund has a current prospectus analysis."
- Excluded note (only when > 0): "{n} eligible fund(s) were left out because their prospectus analysis is not current."
- Each excerpt shows its section name and the existing citation attribution; the page keeps the disclaimer.

## Environment rules
Never push; `-Snapshot` first, `-Stop` last; pnpm only; no excerpt or section text in logs (log counts and codes);
no calls to Vanguard; no model at runtime (`-WithAi` not needed).

## Tasks
1. **Branch** `feat/semantic-exploration`; commit this brief (`docs: add Brief #18`).
2. **Application:** queries `GetSimilarInstruments` and `GetRiskTopicMatches`, `GetRiskTopics`; ports for the usable
   chunk set and the vector queries (no Pgvector types outside Infrastructure); ownership and snapshot checks reuse the
   recommendation read path.
3. **Infrastructure:** the usable-chunk provider (rebuild with `Chunker`, filter with `UsableChunks.Ids`, HybridCache
   tag, invalidation hooks in prospectus ingestion/upload and the seed importer); the pgvector queries (centroids with
   `avg`, cosine `<=>`, exact results).
4. **Api:** the three endpoints, OpenAPI document (and snapshot if present).
5. **SPA:** API client, "Explore further" section on the recommendation page, "Similar funds" on the primary and
   shortlist cards, topic chips, loading/error/empty states, accessible (buttons, `aria-expanded`, focus), both themes.
6. **Docs (Phase 3b close-out):** ADR-0009 amendment if any decision above refines it (centroids, exactness,
   recommendation scope, rank only); `docs/planning-baseline.md` updated for Phase 3b (status, features, cut order);
   methodology page text gets one short paragraph on exploration if the page lists features.

## Acceptance criteria
- [ ] Ineligible, inactive or stale funds never appear; the source fund never appears in its own "similar" list.
- [ ] Oracle test: SQL results equal a brute-force computation on synthetic vectors (similar and topic).
- [ ] Changing a document (ingest a different synthetic PDF) removes that fund's results until vectors match again;
      the cache is invalidated without a restart.
- [ ] Another user's assessment → 404 on all recommendation-scoped endpoints; unknown topic → 404; ticker not in the
      recommendation → 404.
- [ ] No distances or scores in any response; no excerpt text in logs (test or log-capture check).
- [ ] The stored recommendation is byte-identical before and after using the features.
- [ ] Real seed, dev database: report the top 3 similar for VOO, BND, VWINX and the top 5 for InterestRate and
      Currency for one Balanced and one AggressiveGrowth persona (ids only).
- [ ] Build 0 warnings; all suites green; E2E twice; `-Stop` → "Still running: none".

## Tests
- **Unit:** role mapping, ranking/tie-break helpers, excerpt cut, SPA label map covers every code of `/risk-topics`.
- **Integration (Testcontainers, pgvector image):** oracle tests, eligibility/active/stale filters, ownership
  isolation, 404 cases, cache invalidation after ingestion and after seed import, snapshot unchanged.
- **Architecture:** Pgvector types only in Infrastructure; Domain unchanged in dependencies.
- **SPA (Vitest):** section rendering, badges, empty and excluded notes, error state, keyboard use.
- **E2E (Playwright):** dev sign-in → recommendation → "Similar funds" on the primary shows up to 3 results with
  excerpts → a topic chip shows up to 5. Assert structure, not specific tickers.

## Rules to respect
`AGENTS.md`, `.claude/rules/*`, ADR-0002, ADR-0009. English everywhere.

## Out of scope
Catalog-wide exploration, free-text search, runtime embeddings, storing semantic results, a similarity score in the UI,
the narrator (Phase 4).

## Commit plan (no push)
1. `docs: add Brief #18`
2. `feat: add pgvector queries for similar funds and risk topics over usable chunks`
3. `feat: add the exploration endpoints`
4. `feat: add the explore section to the recommendation page`
5. `docs: close Phase 3b in the baseline and ADR-0009`
6. `docs: add Brief #18 decisions delta` (last; include the planning decisions above, IDs after VA-D-307 / VA-R-034)

## Pull request
Body in `.git/vestalign-pr-body.md` following the template; test counts, the real-seed report (ids only), E2E twice.
Title exactly as in the header.

## Report back
Plan versus result, deviations, the real-seed lists, Close-out block with the owner's commands (push, `gh pr create`
with the exact title and body file, then `git switch main; git pull --ff-only; git branch -D feat/semantic-exploration`),
and the Decisions delta already committed.

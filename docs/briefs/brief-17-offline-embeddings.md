# Brief #17 — Offline embeddings: chunking policy, local embedding tool, vector seed and startup import

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`; Docker Desktop running):
1. `git switch main; git pull --ff-only`. This file is in `docs/briefs/` (committed on the branch).
2. `claude` → `Read docs/briefs/brief-17-offline-embeddings.md and execute it. Present your plan first and wait for my approval.`
3. Task 7 calls Vanguard 37 times and runs a local model: Claude Code asks the owner before starting it.

| Item | Value |
| --- | --- |
| Branch | `feat/offline-embeddings` |
| PR title (exact, becomes the squash commit) | `feat: add offline prospectus embeddings with a shipped vector seed and pgvector import` |
| Phase | 3b Semantic exploration (first brief) |

---

## Goal
Prospectus sections become deterministic chunks; a development-only tool embeds them, plus a curated list of risk
topics, with a local model and writes a vector seed file; the Api creates the pgvector tables and imports the seed at
startup. No model, key or extra memory in the deployed Api (ADR-0009). Queries, API endpoints and UI are Brief #18.

## Context
- Binding: ADR-0009 (offline embeddings, chunk ids, stale vectors, HNSW cosine, features), ADR-0004 (with amendments),
  ADR-0007, `AGENTS.md`, `.claude/rules/*`, `docs/decisions.md` (VA-D-025..031, VA-R-005..007, VA-R-022 heading
  variants, VA-R-025 E2E changes `VHT` in the dev database, VA-D-035 `-WithAi` returns "with the context narrator").
- Reference: FinGuard's Ollama wiring (`-WithAi` in `dev-session.ps1`, `AddOllama` in its AppHost with
  `OLLAMA_KEEP_ALIVE`, `CommunityToolkit.Aspire.Hosting.Ollama`, `CommunityToolkit.Aspire.OllamaSharp`,
  `Microsoft.Extensions.AI` on the 10.x line; FinGuard's `Directory.Packages.props` comments explain the version holds),
  in `$env:TEMP\finguard-ref`.
- Verified facts (planner, 2026-12-07; re-check at execution):
  - `nomic-embed-text` on Ollama: Apache 2.0, 768 dimensions, about 274 MB, CPU is enough; it expects task prefixes
    (`search_document: ` for documents, `search_query: ` for queries).
  - pgvector's `vector` extension is **not trusted**: `CREATE EXTENSION vector` needs a superuser (or a provider's admin
    role). The VestAlign login role on the VPS will not be a superuser.
- Planning decisions for this brief (record them in the delta):
  - **Model:** `nomic-embed-text`, pinned by the Ollama model digest; 768 dimensions; prefixes added by the embedding
    adapter, never stored in chunk text. Chosen for license, size and CPU use; the alternative is recorded if the
    planner's facts no longer hold.
  - **Chunking policy v1 in code** (`ChunkingPolicies.V1`, Domain): sections `InvestmentObjective`,
    `PrincipalInvestmentStrategies`, `PrincipalRisks`; chunks of at most 1 000 characters, split at paragraph, then
    sentence, then space boundaries; deterministic; chunk id `<ticker>:<sha256 prefix 12>:<section>:<index>` (ADR-0009).
    The Api recomputes chunk text from stored sections with the same policy, so the seed holds no text.
  - **Risk topics v1 in code** (`RiskTopics.V1`): eight topics with a code, an English label and a query text written by
    us: `InterestRate`, `Credit`, `Inflation`, `Currency`, `EmergingMarkets`, `Concentration`, `StockMarketDeclines`,
    `Liquidity`. Their query vectors are part of the seed.
  - **Stale vectors are decided at query time**, not at import: every seed vector is stored with its document hash
    prefix; a vector counts only when that prefix matches the instrument's current document. A later ingestion of the
    same document makes its vectors usable without a new import.
  - **The seed is committed** (VA-R-007 decided) if it stays under 3 MB: float32 little-endian, base64 per vector. Over
    3 MB → stop and report before committing.
  - **Extension creation:** the migration runs `CREATE EXTENSION IF NOT EXISTS vector`; on the VPS the extension is
    created beforehand by an admin step in the joint V2 brief (new amendment request VA-AR-003). Verify that the
    statement succeeds for a non-superuser when the extension already exists, and fails clearly when it does not.
  - **The seed model is independent of the Phase 6 runtime AI provider** (joint decision with FinGuard, still open).
    The tool embeds only public prospectus text and our own topic queries, through `IEmbeddingGenerator`; the provider
    is tool configuration (Ollama by default, no API key). Any runtime feature that embeds a query (for example
    free-text search, not planned) must use the model named in the seed header or regenerate the seed first; the
    importer rejects a seed whose dimension differs from the column.
  - **No model on the VPS (VestAlign's position for the joint Phase 6):** the owner's target is one 4 GiB VPS for both
    apps; a local model needs about 3 GB. VestAlign precomputes every AI output offline (embeddings now, the context
    paragraph in Phase 4) and runs none at runtime. Proposed to FinGuard as **VA-AR-004** with the handoff
    `docs/joint/finguard-handoff-2026-12-07-ai-and-vps-budget.md` (already in the working tree, written by the planner).

## Environment rules
Never push; versions from CPM, added with the script on the 10.x / FinGuard-compatible lines (Aspire stays 17.0.0,
VA-R-008); `-Snapshot` first; the model runs only through `-StartAspire -WithAi`; `-Stop` last. No prospectus text in
the repo, seed, logs or tests.

## Tasks

### 1. Branch
`git switch -c feat/offline-embeddings`; commit this brief (`docs: add Brief #17`) unless it is already on `main`.

### 2. Domain
- `Embeddings/ChunkingPolicy`, `ChunkingPolicies.V1`, `Chunker` (pure) and `ChunkId` (parse and format).
- `RiskTopic` and `RiskTopics.V1` (code, label, query text).
- `EmbeddingModelInfo` (name, digest, dimension) value object.

### 3. Seed format and import (Application + Infrastructure)
- Seed file `samples/embeddings/prospectus-embeddings-<yyyy-MM-dd>.json`: header (`model`, `modelDigest`,
  `dimension`, `chunkingPolicyVersion`, `riskTopicsVersion`, `createdAt`, `catalogSnapshotDate`), `chunks` (`id`,
  `vector`) and `topics` (`code`, `vector`). Strict DTOs; an invalid seed fails the start (it ships with the code).
- Migration `AddEmbeddings`: `CREATE EXTENSION IF NOT EXISTS vector`; `vestalign.prospectus_chunk_embeddings`
  (`chunk_id` PK, `ticker`, `document_hash_prefix`, `section`, `chunk_index`, `model`, `embedding vector(768)`),
  HNSW index with `vector_cosine_ops`; `vestalign.risk_topic_embeddings` (`code` PK, `model`, `embedding vector(768)`);
  `vestalign.embedding_seed_imports` (seed file hash, imported at, counts).
- `EmbeddingSeedImporter`: runs at startup after the catalog import, inside the advisory lock; imports when the seed
  file hash is new (replace all rows in one transaction); logs counts only. `Pgvector.EntityFrameworkCore` (and
  `Pgvector`) only in Infrastructure; register the vector type with Npgsql as its docs say.
- Embedded resource linked from `samples/embeddings/`, newest by date (same pattern as the catalog manifest).

### 4. Embedding tool (development only)
- New project `tools/VestAlign.EmbeddingTool` (console), in the solution under `/tools/`, never in an image. It reads
  the current documents' sections from the local database (reuse Infrastructure read services), chunks them with
  `ChunkingPolicies.V1`, embeds chunks and topic queries through `IEmbeddingGenerator<string, Embedding<float>>`
  (Microsoft.Extensions.AI over OllamaSharp), verifies the dimension, and writes the seed file. Prints counts per
  ticker, missing sections, and the file size.
- AppHost: with `-WithAi`, add Ollama (`OLLAMA_KEEP_ALIVE` short, as FinGuard), pull `nomic-embed-text`, and the tool
  as a resource with explicit start referencing the database and the model. Without `-WithAi`, nothing changes.
- `dev-session.ps1`: restore `-WithAi` for this use; `docs/dev-environment.md` explains how to regenerate the seed.

### 5. Architecture
The tool may reference Infrastructure; nothing references the tool; the Api has no reference to OllamaSharp,
Microsoft.Extensions.AI or the Ollama hosting package (test).

### 6. Amendment request and docs
- `docs/vps-joint-deploy-contract.md` (VestAlign section, "Amendment requests" table only; the agreed part above the
  line is not edited): add **VA-AR-003** and **VA-AR-004** with the wording of section 3 of the handoff file, and a
  link to that file.
- Commit the handoff file `docs/joint/finguard-handoff-2026-12-07-ai-and-vps-budget.md` as written (fix only facts
  that turn out wrong, and report them).
- ADR-0009: amendment only if a decision changes (for example the seed size rule or query-time staleness).
- `samples/embeddings/README.md`: format, model, how to regenerate, no text inside.

### 7. Generate the real seed (owner confirms first)
1. Re-ingest all 37 prospectuses with `scripts/ingest-prospectuses.ps1` (one-second pause; this also replaces the
   synthetic `VHT` document left by E2E, VA-R-025). Report the warning table (VA-R-022) and add heading variants with
   synthetic tests if any section is missing because of a variant.
2. `-StartAspire -WithAi`, run the tool, commit the seed (size limit above), restart the Api and report the import counts.

## Acceptance criteria
- [ ] Chunker golden tests: a synthetic section yields the expected chunk boundaries and ids; same input → same chunks.
- [ ] Empty database → start → migration creates the extension and tables; the seed imports once; a restart imports
      nothing new.
- [ ] Non-superuser test (Testcontainers): with the extension pre-created by the superuser, the migration succeeds for a
      plain login role; without it, the start fails with a clear message naming VA-AR-003.
- [ ] A vector whose hash prefix differs from the current document is not returned by a test query (staleness at query
      time); after ingesting a matching document it is.
- [ ] Real seed: ≤ 3 MB, counts per ticker reported, every topic present; tool and model not referenced by the Api.
- [ ] Build 0 warnings; tests green locally and in CI (CI never runs the model); `-Stop` → "Still running: none".

## Tests
- **Unit (Domain):** chunker (boundaries, long sentence, long token, empty section, id format and parsing), topics
  table, model info.
- **Unit (Application/Infrastructure):** seed parsing (valid, wrong dimension, unknown topic, bad chunk id, duplicate id,
  bad base64), importer (new hash, same hash, replace in one transaction), vector encoding round trip.
- **Integration (Testcontainers, pgvector image):** migration and extension (superuser and plain role), import, an HNSW
  cosine query on synthetic vectors returning the expected nearest neighbour, staleness by hash prefix.
- **Architecture:** task 5.

## Rules to respect
`AGENTS.md`, `.claude/rules/*`, ADR-0002 (no model decides anything), ADR-0009. English everywhere.

## Out of scope
Similar-instruments and risk-topic queries, endpoints and UI (#18); free-text semantic search (Phase 6 decision); any
runtime embedding; the narrator (Phase 4).

## Commit plan (no push)
1. `docs: add Brief #17` (if not on `main`)
2. `feat: add the chunking policy, chunk ids and risk topics`
3. `feat: add the embeddings schema, seed format and startup import`
4. `feat: add the development embedding tool with a local model`
5. `docs: add VA-AR-003, VA-AR-004, the FinGuard handoff, embeddings docs and ADR-0009 amendment if needed`
6. `feat: add the generated prospectus embeddings seed`
7. `docs: add Brief #17 decisions delta` (last; include the planning decisions above)

## Pull request
Body in `.git/vestalign-pr-body.md` following the template; test counts, the ingestion warning table, seed size and
counts, model digest. Title exactly as in the header.

## Report back
Plan versus result, deviations, versions added, seed facts, Close-out block with the owner's commands (push,
`gh pr create` with the exact title and body file, then `git switch main; git pull --ff-only; git branch -D
feat/offline-embeddings`), and the Decisions delta already committed. Remind the owner to take the handoff file
(VA-AR-001, VA-AR-003, VA-AR-004 and the runtime-or-precomputed question) to the FinGuard planning project.

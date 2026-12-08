# ADR-0009: Semantic exploration with pgvector and offline embeddings

- Status: Accepted, amended
- Date: 2026-12-06
- Supersedes in part: ADR-0007 (its last decision bullet: semantic search as an optional feature). Records VA-D-025
  to VA-D-031.

## Context
pgvector is part of the final scope (owner, VA-D-025). Constraints: no API keys or model in the VPS until the joint
Phase 6 AI decision; the API runs within ~512 MB (contract row 12); profile, eligibility, ranking and citations are
deterministic (ADR-0002). The universe is small (37 funds, a few hundred prospectus chunks).

## Decision
- Embeddings are computed **offline** by a development-only tool (Aspire + local Ollama, as FinGuard ADR-0015) and
  shipped as a seed file; the deployed API only stores vectors and runs pgvector queries. No embedding model, key or
  extra memory in production.
- Chunk id `<ticker>:<document sha256 prefix>:<section>:<index>`; the seed stores id, model name, model digest,
  dimension and vector, never text. Vectors whose document hash differs from the ingested prospectus are skipped and
  reported stale; the UI hides semantic results for that fund.
- v1 features need no runtime embedding: **Similar instruments** (nearest neighbours of a recommended fund, filtered
  by the user's eligibility) and **Explore by risk topic** (a curated topic list whose query vectors are precomputed
  with the same model). Free-text semantic search waits for the joint Phase 6 AI decision.
- Semantic results never change the profile, eligibility or ranking; they are shown below the recommendation with the
  same citation format.
- HNSW index, cosine distance; `vector` extension created by a migration in Phase 3b; `Pgvector.EntityFrameworkCore`
  only in Infrastructure. The model (license, dimension) is chosen and pinned in the brief that builds the tool.
- The shared VPS PostgreSQL must run a pgvector image (amendment request VA-AR-001, required).

## Consequences
- Semantic features cost nothing at runtime and stay reproducible.
- Content refreshes need an offline re-run of the tool.
- The seed is tied to one model version.

## Alternatives considered
- Runtime embeddings through a hosted API: needs keys; part of the Phase 6 decision.
- A local embedding model container on the VPS: memory on a small shared VPS.
- An in-process ONNX model: breaks the memory budget and contract row 12.
- PostgreSQL full-text search only: kept for the deterministic citations; no semantic similarity.

## Amendments
- 2026-12-07 — VA-D-271, VA-D-273 (Brief #17): the migration only runs `CREATE EXTENSION IF NOT EXISTS vector`.
  `vector` is not a trusted extension, so on the shared server a superuser creates it in schema `public` before the
  api starts (amendment request VA-AR-003); a start without it fails with a message naming VA-AR-003. Every seed
  vector is imported with its document hash prefix and a fingerprint of its chunk text (16 hex characters of SHA-256,
  never the text); a vector counts only while both match the chunk the Api rebuilds from the current document with
  the current chunking policy, so staleness is decided at query time, not at import. The importer rejects a seed whose
  chunking policy or risk topic version differs from the code.
- 2026-12-08 — VA-D-308 to VA-D-317 (Brief #18): both features are scoped to one recommendation. Candidates are the
  funds eligible in its stored snapshot that are active now; "similar" starts only from its primary pick or a
  shortlisted fund (which may have been deactivated since). Similarity of funds is the cosine distance between per-fund
  centroids (the average of a fund's usable chunk vectors), top 3; a topic ranks funds by their chunk closest to the
  topic vector, top 5; ties break by ticker (ordinal). Queries are exact: distances are computed over the filtered ids,
  so the HNSW index is not used. Responses carry the rank only, never a distance or score, and are computed on request,
  never stored with the recommendation.

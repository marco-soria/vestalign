# ADR-0007: Instrument universe, prospectus ingestion and section citations

- Status: Accepted, amended
- Date: 2026-12-05

## Context
Recommendations must be grounded in the instruments' own documents. The original idea was a RAG pipeline with
pgvector embeddings. Embeddings need a model: an API key conflicts with the no-keys rule until Phase 6, an in-process
model breaks the ~512 MB memory budget (contract row 12), and a semantic search would make citations depend on a
model. US fund summary prospectuses follow the fixed section structure of Form N-1A.

## Decision
- The universe is a curated, dated manifest (`samples/instruments/vanguard-sample-<date>.json`, 37 funds and ETFs)
  imported by a seed command. Vanguard attributes are kept as published; VestAlign adds `horizonClass`,
  `equitySharePercent` and `targetYear`.
- An admin ingests a summary prospectus either by upload or by fetching the manifest URL from the allow-listed host
  `personal1.vanguard.com` (https only, no cross-host redirects, 10 MB, PDF content type, timeout, resilience handler).
  Text is extracted with a PDF library and split into the N-1A summary sections; documents are stored with SHA-256,
  fetch time, page count and source URL.
- Citations are chosen deterministically by section (`Investment Objective`, `Principal Risks`) for each recommended
  instrument. No retrieval model.
- Prospectus PDFs and extracted text are never committed; tests use a synthetic prospectus.
- Semantic search over prospectus chunks with pgvector is an optional later feature; its embeddings provider is part
  of the joint Phase 6 AI decision.

## Consequences
- Citations are reproducible and explainable; no model or extension is needed for the core.
- The app makes outbound calls only on an admin action and only to one host.
- pgvector remains in the plan (image ready) but out of the critical path.

## Alternatives considered
- RAG with embeddings now: rejected (keys or memory, non-deterministic citations).
- Committing prospectus text to the repo: rejected (size, rights, staleness).
- Calling Vanguard's internal JSON endpoints from the app: rejected (undocumented, terms, fragility).

## Amendments
- 2026-12-06 — VA-D-155: the catalog manifest is imported at startup after migrations, under the advisory lock
  (Brief #11).
- 2026-12-06 — VA-D-025..031: semantic search over prospectus chunks is in scope with offline embeddings; superseded in
  part by ADR-0009.
- 2026-12-07 — VA-D-179: the PDF itself is not stored. A document keeps its SHA-256, page count, source (fetched URL or
  upload), ingestion time and extracted sections; the file can be fetched again (Brief #12).
- 2026-12-07 — VA-D-180: one current document per instrument. A new hash becomes current; older documents and their
  sections are kept, marked not current, because recommendation snapshots may cite them (Brief #12).
- 2026-12-07 — VA-D-241: citations are built when a recommendation is created, from the document captured then, and
  stored in the immutable snapshot with the citation policy version; a later ingestion never changes them. Excerpts
  follow citation policy v1 (baseline 5 item 5) (Brief #15).

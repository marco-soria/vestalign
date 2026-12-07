# Prospectus embeddings seed (ADR-0009, Brief #17)

`prospectus-embeddings-<yyyy-MM-dd>.json` holds the vectors that VestAlign's semantic features query (Brief #18).
A development-only tool computes them with a local model (`tools/VestAlign.EmbeddingTool`). The Api imports the newest
file at startup, once per file hash, and runs no model. The seed holds **no text**: chunk ids, text fingerprints, topic
codes and vectors only. Vectors are derived from public Vanguard summary prospectus text (VA-R-007). VestAlign is not affiliated
with or endorsed by The Vanguard Group.

## Format
Strict JSON (exact camelCase names, no unknown fields, no nulls); the Api fails to start on an invalid seed.

| Field | Meaning |
| --- | --- |
| `header.model` | Ollama model and tag, `nomic-embed-text:v1.5` (Apache 2.0) |
| `header.modelDigest` | Ollama digest of the model (64 hex characters); the tool refuses another digest |
| `header.dimension` | 768, the `vector(768)` columns; another dimension needs a migration first |
| `header.chunkingPolicyVersion` | Must equal the code's `ChunkingPolicies.Current` version, else the Api does not start. `ChunkingPolicies.V1`: objective, principal strategies and principal risks; chunks of at most 1 000 characters, cut at paragraphs, then sentence ends, then spaces |
| `header.riskTopicsVersion` | Must equal the code's `RiskTopics.Current` version. `RiskTopics.V1`: eight curated risk topics with query texts written by VestAlign |
| `header.createdAt` | UTC time of generation; its date is the file name's date |
| `header.catalogSnapshotDate` | The catalog snapshot the documents belonged to |
| `chunks[].id` | `<ticker>:<document sha256 prefix 12>:<section>:<index>`, index from 0 per section |
| `chunks[].fingerprint` | First 16 hex characters of the SHA-256 (UTF-8) of the chunk text as the chunker produced it |
| `chunks[].vector`, `topics[].vector` | float32 little-endian, base64 |
| `topics[].code` | Topic code; every topic of the version is present |

The Api recomputes a chunk's text from the stored prospectus section with the policy version in the header. A vector
counts only while its id (with the document hash prefix) and its fingerprint match a chunk rebuilt from the
instrument's current document (`UsableChunks`). A refreshed prospectus, or a change of the text normalization or cut
rules, makes the affected vectors stale until the seed is regenerated. Topic queries were embedded with the prefix `search_query: ` and chunks
with `search_document: ` (nomic task prefixes, not stored). A feature that embeds a query at runtime must use the same
model and prefix, or regenerate the seed first.

## Regenerate
See `docs/dev-environment.md`, "Regenerate the embeddings seed": `dev-session.ps1 -StartAspire -DevAuth -WithAi`,
ingest every prospectus, start `embedding-tool` from the dashboard, commit the file if it is 3 MB or less.

# Handoff to the FinGuard planning project — AI at runtime and the VPS memory budget

From: VestAlign planning, 2026-12-07. Paste this into the FinGuard planning project. It proposes contract amendments
(`docs/vps-joint-deploy-contract.md` v3) and asks one question; nothing here is decided for FinGuard.

## 1. Target VPS (owner's working assumption, final choice in the joint Phase 6)
One DigitalOcean Basic droplet, 2 shared vCPUs, 4 GiB RAM, 80 GiB SSD, USD 24/month before taxes, for both apps.
Larger droplets double the cost (8 GiB = USD 48/month). Hetzner has fewer options from the owner's country.

## 2. Memory budget on 4 GiB (estimate; verify in V1 with `docker stats` under load)

| Component | Measured / estimated | Planned limit |
| --- | --- | --- |
| OS, Docker, shared reverse proxy | ~0.5 GiB (estimate) | — |
| PostgreSQL 18 (pgvector image), two databases | ~0.3–0.5 GiB (estimate, `shared_buffers` ~256 MB) | tuned in V2 |
| FinGuard api | ~84 MiB after startup and smoke requests (contract row 12, measured) | `mem_limit` 512 MiB |
| VestAlign api | ~59 MiB after startup and smoke requests (row 12, measured) | `mem_limit` 512 MiB |
| Two nginx entry containers | ~20–40 MiB total (estimate) | small |
| **Total with both apis at their limit** | **~2.3 GiB** | leaves ~1.5 GiB headroom |

A local model does not fit: FinGuard's own AppHost notes about 3 GB of RAM for its narrator model in Ollama, and
inference on 2 shared vCPUs would slow both apis. Dokploy or other tooling chosen in Phase 6 must be counted here.

## 3. Amendment requests

| ID | Request | Reason |
| --- | --- | --- |
| VA-AR-001 | (unchanged) Shared PostgreSQL 18 from `pgvector/pgvector:pg18-*`, pinned by digest | VestAlign needs pgvector; superset of `postgres:18` |
| VA-AR-003 | The V2 bootstrap creates the `vector` extension in schema `public` of the `vestalign` database (`CREATE EXTENSION vector SCHEMA public`) as a superuser before the VestAlign api starts | `vector` is not a trusted extension; the `vestalign` login role is not a superuser. VestAlign's migration only runs `CREATE EXTENSION IF NOT EXISTS vector` |
| VA-AR-004 | In "Open for Phase 6", replace "a small local model" with "precomputed offline": AI options become **off (template only)**, **precomputed offline** (generated on the developer machine with any model, reviewed, shipped as data), or **a hosted API**. Add to row 12: "no model container on the VPS" | Section 2: a model on a 4 GiB VPS does not fit the budget |

## 4. Question for FinGuard: AI at runtime or precomputed?
- **VestAlign's position:** precomputed. Its context paragraph and its embeddings depend only on public fund data,
  so they are generated offline per instrument and imported at startup (embeddings: VestAlign Brief #17). The VPS runs
  no model and holds no AI key; zero extra RAM or CPU at runtime.
- **For FinGuard to decide:** does its narrator need user-specific data (transactions, balances, names)?
  - No → precomputed offline works the same way.
  - Yes → only a hosted API fits the budget. A **free tier** (for example the Gemini API unpaid quota) is not
    acceptable for user data: its terms let the provider use inputs and outputs to improve its products, with human
    review, and ask developers not to submit personal information. A paid tier or "off" remains; a key-based vendor
    still needs FinGuard's ADR-0020 amended first (D-456 revised).
- Re-check provider terms, prices and limits with current docs in Phase 6.

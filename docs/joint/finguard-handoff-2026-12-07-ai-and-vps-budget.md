# Handoff to the FinGuard planning project — AI at runtime, VPS options and the memory budget

From: VestAlign planning, 2026-12-07. Paste this into the FinGuard planning project. It proposes contract amendments
(`docs/vps-joint-deploy-contract.md` v3), compares VPS options and asks questions; nothing here is decided for
FinGuard. Prices and terms were checked on 2026-12-07 from public pages and change often: re-check before ordering.

## 1. Reference setup (owner's choice, adaptable)
The owner wants to follow Milan Jovanović's "Pragmatic Self-Hosting" setup: Ubuntu LTS VPS, **Dokploy** (Docker
deployments, with **Traefik** for TLS), **Tailscale** for SSH, the Dokploy panel and CI deploys, **Cloudflare R2** for
off-site database dumps with restore tests, **UptimeRobot** on the readiness endpoint, and GitHub Actions → GHCR →
deploy through Tailscale. It fits the contract's open items (proxy, backups, monitoring, deployment step). The course
uses Hetzner; see section 3 for why that is a poor fit now.

## 2. Memory budget (estimate; verify in V1 with `docker stats` under load)

| Component | Measured / estimated | Planned limit |
| --- | --- | --- |
| OS and Docker | ~0.4 GiB (estimate) | — |
| Dokploy (panel, its own database, Traefik) | ~350–450 MiB idle (third-party measurement); Dokploy asks for 2 GB RAM and 30 GB disk minimum | — |
| PostgreSQL 18 (pgvector image), two databases | ~0.3–0.5 GiB (estimate, `shared_buffers` ~256 MB) | tuned in V2 |
| FinGuard api | ~84 MiB after startup and smoke requests (contract row 12, measured) | `mem_limit` 512 MiB |
| VestAlign api | ~59 MiB after startup and smoke requests (row 12, measured) | `mem_limit` 512 MiB |
| Two nginx entry containers | ~20–40 MiB total (estimate) | small |
| **Total with both apis at their limit** | **~2.6–2.8 GiB with Dokploy, ~2.3 GiB without** | |

- **4 GiB** works with plain Compose and one proxy; with Dokploy it leaves about 1.2 GiB for PostgreSQL cache, image
  pulls during deploys and spikes. Tight but possible if images are never built on the VPS.
- **8 GiB** gives comfortable headroom with Dokploy; at budget providers it costs less than 4 GiB at DigitalOcean.
- **A local model does not fit either size:** FinGuard's own AppHost notes about 3 GB of RAM for its narrator model
  in Ollama, and CPU inference on shared vCPUs would slow both apis.

## 3. VPS options from Peru (owner in Lima)

| Provider and plan | vCPU / RAM / disk | Price (before taxes) | Locations closest to Lima | Notes |
| --- | --- | --- | --- | --- |
| DigitalOcean Basic | 2 shared / 4 GiB / 80 GiB | USD 24/mo; 8 GiB USD 48 | US East (no South America) | Hourly billing, simplest, mature. 8 GiB doubles the cost |
| Akamai (Linode) Shared | 2 / 4 GB / 80 GB | USD 24/mo; São Paulo USD 33.60 | São Paulo, US | Similar to DigitalOcean; São Paulo costs more |
| Vultr Regular Cloud Compute | 2 shared / 4 GiB / 80 GB | ~USD 0.027/h (~USD 18–20/mo); São Paulo ~USD 0.041/h | **Santiago**, São Paulo, Mexico City, Miami | Hourly; Santiago likely has the lowest latency from Lima (verify) |
| **netcup VPS 1000 G12** | 4 vCore / 8 GB DDR5 / 256 GB NVMe | ~EUR 10.37/mo incl. German VAT (less outside the EU, verify) | Manassas (US East) | Best price per GB of RAM with good performance; check contract term, location fee and identity checks for non-EU customers |
| Hostinger KVM 2 | 2 / 8 GB / 100 GB | USD 8.79/mo only with long prepayment; ~USD 24.49 month to month; renewal higher | **São Paulo**, Boston | Weekly backups included; Dokploy template; cheap only if paying 1–2 years upfront |
| Contabo Cloud VPS 10 | 4 / 8 GB / 75 GB | ~EUR 4.50–5.50/mo; setup fee on short terms | US East/Central | Cheapest, but CPU not guaranteed and weak reviews on reliability |
| Hetzner | — | Raised twice in 2026 (US new orders +158% on average in June) | US | New cloud servers restricted for new customers since 26 June 2026. **Not recommended now** |

Latency matters little for two portfolio apps (US East is ~70–110 ms from Lima); reliability, RAM per dollar and
simple restore matter more.

**VestAlign's recommendation:** an **8 GB** VPS with Dokploy, first choice **netcup VPS 1000 G12 (Manassas)**; if
netcup's terms do not work from Peru, **Hostinger KVM 2 (São Paulo)** with prepayment. If the owner prefers hourly
billing and the simplest provider, **Vultr 4 GiB in Santiago or Miami with plain Compose** (no Dokploy). Avoid
Hetzner and Contabo for now. Final choice: joint Phase 6.

## 4. Amendment requests

| ID | Request | Reason |
| --- | --- | --- |
| VA-AR-001 | (unchanged) Shared PostgreSQL 18 from `pgvector/pgvector:pg18-*`, pinned by digest | VestAlign needs pgvector; superset of `postgres:18` |
| VA-AR-003 | The V2 bootstrap creates the `vector` extension in schema `public` of the `vestalign` database (`CREATE EXTENSION vector SCHEMA public`) as a superuser before the VestAlign api starts | `vector` is not a trusted extension; the `vestalign` login role is not a superuser. VestAlign's migration only runs `CREATE EXTENSION IF NOT EXISTS vector` |
| VA-AR-004 | In "Open for Phase 6", replace "a small local model" with "precomputed offline": AI options become **off (template only)**, **precomputed offline** (generated on the developer machine with any model, reviewed, shipped as data), or **a hosted API**. Add to row 12: "no model container on the VPS" | Section 2: a model does not fit the budget |

## 5. Question for FinGuard: AI at runtime or precomputed?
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

## 6. Orchestration questions for the joint Phase 6 (FinGuard leads)
1. **Dokploy and the contract:** Dokploy's Traefik becomes the shared proxy. Row 7: `TRUSTED_PROXY_CIDR` of each entry
   container must be Traefik's network; do the fixed app subnets (FinGuard `10.89.0.0/24`, VestAlign `10.90.0.0/24`)
   coexist with `dokploy-network`, and how does Traefik reach each `web` container?
2. **Compose source:** does Dokploy deploy each app's published `docker-compose.yaml` as is, or does the joint brief
   adapt it? Row 14: deploy immutable SHA tags from GHCR, never build on the VPS.
3. **PostgreSQL:** one shared container (Dokploy-managed or plain Compose), pgvector image (VA-AR-001), databases,
   roles and the `vector` extension created by the bootstrap (VA-AR-003); `mem_limit` per container.
4. **Backups:** `pg_dump` per database to R2 on a schedule, plus a tested restore into a temporary database.
5. **Monitoring:** UptimeRobot on `/health` of both apps through the public hostnames.
6. **Access:** SSH and the Dokploy panel only through Tailscale; only 80/443 public.
7. **Order of work:** each project finishes its own code readiness (contract rows 1–14) first; the joint V1/V2/V3
   briefs live in the FinGuard project.

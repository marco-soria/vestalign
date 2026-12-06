# Brief #7 — Compose readiness: entry container, Compose publish, compose-smoke, images on GHCR

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`; Docker Desktop running):
1. `git switch main; git pull --ff-only`. This file is in `docs/briefs/` (committed on the branch).
2. `claude` → `Read docs/briefs/brief-07-compose-readiness.md and execute it. Present your plan first and wait for my approval.`

| Item | Value |
| --- | --- |
| Branch | `feat/compose-readiness` |
| PR title (exact, becomes the squash commit) | `feat: produce a Docker Compose deployment with one entry container and images on GHCR` |
| Phase | 0 Foundations (last brief) |

---

## Goal
VestAlign runs as the joint VPS will run it: an `api` container and one `web` entry container (nginx) that serves the
SPA, forwards `/api/`, `/health` and `/alive` to `api:8080`, sets security headers and writes `runtime-config.json`
from environment variables. The Compose file comes from `aspire publish`. A scripted compose-smoke proves it locally
and in CI, and `images.yml` pushes both images to GHCR after green CI on `main`. This closes Phase 0: contract rows 1,
2, 3, 7 (entry side), 10, 11, 12 (measured) and 14.

## Context
- Binding: `AGENTS.md`, `.claude/rules/*`, ADR-0005, ADR-0006, `docs/decisions.md` (VA-D-006 naming, VA-D-036
  actionlint, VA-R-008 Aspire held at 17.0.0, VA-AR-002 upload 10 MB), `docs/vps-joint-deploy-contract.md` rows 1–14
  and its "Reusable from the FinGuard repository" section.
- Reference: FinGuard Brief #29 (`docs/briefs/brief-29-vps-readiness.md`, ADR-0022) and its files, in
  `$env:TEMP\finguard-ref` (refresh with `git pull --ff-only`): `src/frontend/finguard-web/Dockerfile`,
  `docker/default.conf`, `docker/proxy.conf`, `docker/security-headers.conf`, `docker/40-finguard-config.sh`,
  `deploy/compose/` (`compose.local.yml`, `.env.example`, `README.md`), `scripts/compose-publish.ps1`,
  `scripts/compose-smoke.ps1`, `.github/workflows/images.yml`, the CI `compose-smoke` job, the SDK container
  properties in `FinGuard.Api.csproj`. FinGuard decisions to keep: D-454 (`Deploy:Target`, no database service in the
  output), D-459 (forwarded headers), D-462 (`*_DB_CONNECTION_STRING`), D-466 (smoke details), D-468 (digest pins).
- VestAlign differences: no Azure target (only `local` default and `compose`), no AI provider settings (template only,
  Phase 4), naming from VA-D-006, admin prospectus upload needs a 10 MB API limit and an 11 MB nginx body envelope
  (VA-AR-002; the endpoint itself arrives in Phase 2).

## Environment rules
Never push; versions only from CPM / the registry; base images pinned by **multi-arch index digest**; `-Snapshot`
first, `-Stop` last; always `docker compose down` (without `-v`) at the end of a smoke run.

## Preflight
```powershell
pwsh scripts/dev-session.ps1 -Snapshot
git -C "$env:TEMP\finguard-ref" pull --ff-only
docker version --format '{{.Server.Version}}'; docker compose version; aspire --version
docker buildx imagetools inspect nginxinc/nginx-unprivileged:<current stable alpine tag>   # report tag + digest
docker buildx imagetools inspect mcr.microsoft.com/dotnet/aspnet:10.0                       # report digest
```

## Tasks

### 1. Branch
`git switch -c feat/compose-readiness`; commit this brief (`docs: add Brief #7`) unless it is already on `main`.

### 2. AppHost publish target (contract row 1)
`Deploy:Target` = `local` (default, today's model) or `compose` (adds `AddDockerComposeEnvironment`, api + web, **no
PostgreSQL service**, no dashboard). Invalid value fails the AppHost. `scripts/compose-publish.ps1` runs `aspire publish`
for `compose` and writes `deploy/compose/docker-compose.yaml` (committed, regenerated only by the script).

### 3. Api container (rows 3, 6, 11, 12)
SDK container properties in `VestAlign.Api.csproj` (as FinGuard): image `vestalign-api`, base
`mcr.microsoft.com/dotnet/aspnet:10.0` pinned by digest with the tag kept beside it, non-root user, port 8080.
Configuration only by env vars: `VESTALIGN_DB_CONNECTION_STRING` (mapped to `ConnectionStrings:vestalign`),
`Authentication__Schemes__Bearer__Authority`/`Audience`, `ForwardedHeaders__KnownNetworks=10.90.0.0/24`,
`RateLimiting__*`, `OTEL_EXPORTER_OTLP_ENDPOINT` (optional). Kestrel `MaxRequestBodySize` 10 MB. No model, no keys.

### 4. Web entry container (rows 2, 7, 10, 11)
Under `src/frontend/vestalign-web/`: `Dockerfile` (pnpm multi-stage build, `pnpm install --frozen-lockfile`, runtime
`nginx-unprivileged` by digest, uid 101) and `docker/`:
- `default.conf`: SPA fallback, cache rules (hashed assets long, `index.html` and `runtime-config.json` no-store),
  `client_max_body_size 11m`, forwards `/api/`, `/health`, `/alive` to `http://api:8080`.
- `proxy.conf`: one `X-Forwarded-For` value that **replaces** the caller's header; `real_ip` from
  `TRUSTED_PROXY_CIDR` only (empty = trust nobody); `X-Forwarded-Proto` only from the trusted proxy.
- `security-headers.conf`: CSP with `frame-src` and `connect-src` for `*.ciamlogin.com` (MSAL), `frame-ancestors
  'none'`, HSTS off at this layer (TLS is the shared proxy's), `X-Content-Type-Options`, `Referrer-Policy`,
  `Permissions-Policy`.
- `40-vestalign-config.sh`: writes `runtime-config.json` at start from env vars (`AUTH_MODE` = `entra` only in
  Compose, `ENTRA_CLIENT_ID`, `ENTRA_AUTHORITY`, `ENTRA_API_SCOPE`, `ENTRA_REDIRECT_URI`; `apiBaseUrl` empty); fails
  the container start on a missing required value; renders `TRUSTED_PROXY_CIDR` into the nginx config.
- Entry listens on 8080 inside its network. `deploy/compose/compose.local.yml` maps a host port for local smoke only;
  the generated VPS file publishes **no** host ports.

### 5. `deploy/compose/`
`docker-compose.yaml` (generated), `compose.local.yml` (PostgreSQL 18 from `PostgresImage` digest in tmpfs, network
`10.90.0.0/24`, host port for `web`), `.env.example` (every variable, no values for ids or secrets), `README.md` (how
to run the stack locally, what the VPS will add).

### 6. compose-smoke (`scripts/compose-smoke.ps1`, adapted from FinGuard D-466)
Build both images, `docker compose up` with the override, wait for health, then check:
`GET /` → SPA with the CSP header; `GET /runtime-config.json` reflects the env values; `GET /health` → 200 through the
entry; `GET /api/v1/meta` → 200 with the disclaimer; `GET /api/v1/me` without a token → 401; spoofed
`X-Forwarded-For` from an untrusted peer does not change the rate-limit partition (override
`RateLimiting__AnonymousPerMinute=2`); `docker stats --no-stream` for the api after the requests (row 12; report MiB,
three runs). Always `docker compose down`.

### 7. CI and images
- `ci.yml`: new `compose-smoke` job (Linux) running the script; `actionlint` (pinned image digest, as FinGuard) in the
  `hygiene` job (VA-D-036); `ci-gate` needs both.
- `images.yml`: on `workflow_run` of CI, only when CI succeeded for a push to `main` in this repository, builds the
  commit CI tested and pushes `ghcr.io/marco-soria/vestalign-api` and `vestalign-web` tagged by SHA and `main`;
  `packages: write` on that job only; also `workflow_dispatch`. Copy FinGuard's guard conditions exactly.
- `dependabot.yml`: `docker` ecosystem for `src/frontend/vestalign-web` (base images), monthly, grouped.

### 8. Docs
- ADR-0008 "Compose deployment shape" (VestAlign's version of FinGuard ADR-0022) + index row. Note: the semantic search
  ADR from VA-D-025..031 then becomes ADR-0009.
- `docs/dev-environment.md`: digest refresh now covers `nginx-unprivileged` and `aspnet`.
- Contract "VestAlign status": every row answered (`Met (local)` / `Partly` / `Deferred to V1–V3` with reason);
  remove "Planned".
- `README.md`: Phase 0 done; how to run the Compose stack.

## Acceptance criteria
- [ ] `scripts/compose-publish.ps1` regenerates `docker-compose.yaml` with no diff; no PostgreSQL service and no host
      ports in it.
- [ ] `scripts/compose-smoke.ps1` green three times locally; api memory reported each time.
- [ ] Images: non-root (`docker inspect` user), base digests pinned, sizes reported.
- [ ] Missing `ENTRA_CLIENT_ID` (or another required env) → the web container fails to start with a clear log line.
- [ ] CI on the PR: `hygiene` (with actionlint), `backend`, `frontend`, `compose-smoke` green; `ci-gate` green.
- [ ] `images.yml` passes actionlint; it runs only after the merge (owner checks the GHCR packages then).
- [ ] No tenant id, client id or secret in the diff; `-Stop` → "Still running: none"; "compose stack down: yes".

## Tests
- **AppHost tests:** `compose` target has `api` and `web`, no PostgreSQL resource, no dashboard; `local` unchanged;
  invalid `Deploy:Target` fails.
- **Integration:** `VESTALIGN_DB_CONNECTION_STRING` maps to the connection; body over 10 MB → 413.
- **Script tests:** a small test for `40-vestalign-config.sh` (valid env → JSON; missing value → non-zero exit), run in
  CI with `bash`.
- **Smoke:** task 6 checks.
- Existing suites green.

## Rules to respect
`AGENTS.md`, `.claude/rules/*`, ADR-0005, contract rows 1–14. English everywhere.

## Out of scope
VPS, shared proxy, TLS, DNS, backups, monitoring, CD to the VPS (joint V1–V3); the prospectus upload endpoint (Phase
2); any AI provider (Phase 4/6); E2E (#10).

## Commit plan (no push)
1. `docs: add Brief #7` (if not on `main`)
2. `feat: select the publish target and add a Docker Compose environment`
3. `feat: containerize the api with pinned base image and env configuration`
4. `feat: add the web entry container with api forwarding, headers and runtime config`
5. `test: add the local Compose smoke and script tests`
6. `ci: add compose-smoke, actionlint and the GHCR images workflow`
7. `docs: add ADR-0008 and update the contract status`
8. `docs: add Brief #7 decisions delta` (last; the PR must carry it)

## Pull request
Body in `.git/vestalign-pr-body.md` following the template, with the contract rows 1–14 table, the smoke output and
memory figures, and owner steps after merge (check the two GHCR packages, link them to the repository). Title exactly
as in the header.

## Report back
Plan versus result, deviations, image digests and sizes, memory figures, Close-out block with the owner's commands
(push, `gh pr create` with the exact title and body file, then `git switch main; git pull --ff-only; git branch -D
feat/compose-readiness`), and the Decisions delta already committed.

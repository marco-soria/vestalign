# ADR-0008: Compose deployment shape

- Status: Accepted
- Date: 2026-12-06
- Implements: ADR-0005 (joint VPS deployment), contract rows 1, 2, 3, 7, 10, 11, 12 and 14. VestAlign's version of
  FinGuard ADR-0022.

## Context
The joint VPS runs FinGuard and VestAlign with Docker Compose, one shared reverse proxy and one shared PostgreSQL
server ([vps-joint-deploy-contract.md](../vps-joint-deploy-contract.md)). The contract asks each app for one entry
container, configuration by environment variables only, and images from a registry. VestAlign has no cloud target:
it runs locally with Aspire and on the VPS with Compose.

## Decision
1. **Publish target.** The AppHost reads `Deploy:Target`: `local` (default, the `aspire run` model: PostgreSQL
   container, Api, Angular dev server) or `compose` (`Aspire.Hosting.Docker`, publish mode only). Any other value, or
   `compose` outside publish mode, stops the AppHost.
2. **Compose output.** `scripts/compose-publish.ps1` writes `deploy/compose/docker-compose.yaml`, which is committed and
   never edited by hand:
   - `api`: the Api image, port 8080 inside the network only, `ASPNETCORE_ENVIRONMENT=Production`, the database from
     `VESTALIGN_DB_CONNECTION_STRING` (an external server; no PostgreSQL service), Entra values from variables,
     `ForwardedHeaders__KnownNetworks=10.90.0.0/24`.
   - `web`: the entry container, port 8080 inside the network. **No host port in either service**: the shared proxy
     reaches web on a Docker network.
   - One bridge network with the fixed subnet `10.90.0.0/24` (FinGuard has `10.89.0.0/24`), no Aspire dashboard.
   `compose.local.yml` adds PostgreSQL 18 with pgvector in tmpfs and a host port for web, for local runs and the smoke
   test only.
3. **Entry container.** `src/frontend/vestalign-web/Dockerfile`: a pnpm build (`--frozen-lockfile`), then
   `nginxinc/nginx-unprivileged:stable-alpine` pinned by multi-arch index digest (uid 101). nginx serves the SPA with
   the SPA fallback, `index.html` and `runtime-config.json` `no-store`, hashed bundles immutable for a year, forwards
   `/api/`, `/health` and `/alive` to `http://api:8080` (Docker DNS, re-resolved) and accepts bodies up to 11 MB (the
   10 MB upload of VA-AR-002 plus its envelope). Headers: CSP with `connect-src` and `frame-src` for
   `https://*.ciamlogin.com` (MSAL) and `frame-ancestors 'none'`, `X-Content-Type-Options`, `Referrer-Policy`,
   `Permissions-Policy`; no HSTS at this layer (TLS is the shared proxy's).
4. **Runtime config.** `docker/40-vestalign-config.sh` runs before nginx and writes `runtime-config.json` from
   `AUTH_MODE` (`entra` only), `ENTRA_CLIENT_ID`, `ENTRA_AUTHORITY`, `ENTRA_API_SCOPE` and `ENTRA_REDIRECT_URI`, with an
   empty `apiBaseUrl` (same origin, no CORS). A missing or malformed value stops the container with a
   `vestalign-web: ...` line.
5. **Two proxies in a row (contract row 7).** nginx takes the client address from `X-Forwarded-For` only when the TCP
   peer is in `TRUSTED_PROXY_CIDR` (`real_ip`, recursive; empty = trust nobody) and sends the Api one
   `X-Forwarded-For: $remote_addr`, replacing what the caller sent. `X-Forwarded-Proto` comes only from a trusted peer
   and only as `http` or `https`. The Api trusts forwarded headers from the Compose subnet only (`ForwardLimit = 1`,
   Brief #5).
6. **Api image.** .NET SDK container support (`dotnet publish -t:PublishContainer`, no Dockerfile), base
   `mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra` pinned by multi-arch index digest in
   `ContainerBaseImage` with the tag kept beside it: non-root `app` user (uid 1654), port 8080, ICU and tzdata, no
   shell. Container health is checked through web or the smoke script, not inside the api container. Kestrel limits
   request bodies to 10 MB.
7. **Images.** `.github/workflows/images.yml` builds both images after CI succeeded for a push to `main` in this
   repository (`workflow_run`, the commit CI tested) and on manual dispatch, and pushes
   `ghcr.io/marco-soria/vestalign-api` and `vestalign-web` tagged with the commit SHA and `main`, never `latest`, with
   `GITHUB_TOKEN` (`packages: write` on that job only).
8. **No AI provider and no telemetry backend** in Compose: `OTEL_EXPORTER_OTLP_ENDPOINT` on the api exports when set.

## Consequences
- `scripts/compose-smoke.ps1` proves the shape locally and in CI (`compose-smoke` job).
- The VPS must set `TRUSTED_PROXY_CIDR` to the shared proxy's network, or every visitor shares one anonymous
  rate-limit partition (the proxy's address). Verify with two real clients in the joint V2 brief.
- If the shared proxy joins the Compose network itself, it sits inside `10.90.0.0/24` and could reach the api directly
  with forwarded headers the api trusts. The joint V1 brief either attaches the proxy through a separate network to
  web only, or narrows the api to web's fixed address (`KnownProxies`).
- Dependabot updates the web Dockerfile's base images; the api's `ContainerBaseImage` and the PostgreSQL digest are
  refreshed by hand (`docs/dev-environment.md`).

## Alternatives considered
- **`mcr.microsoft.com/dotnet/aspnet:10.0` as the api base** (as Brief #7 wrote): larger, with a shell; FinGuard
  already runs chiseled-extra (owner decision, VA-D-101).
- **A host port on web in the deployed file** (as FinGuard): the shared proxy routes on the Docker network, so a host
  port would be one more public surface.
- **PostgreSQL in the app's Compose file**: the VPS shares one server with one database and role per app.
- **Baking the runtime config into the image**: one image per environment and ids in the registry.
- **Appending to `X-Forwarded-For` in nginx**: with `ForwardLimit = 1` the Api would see the shared proxy's address for
  every visitor and the anonymous limit would become global.

## Amendments
- 2026-12-13 — VA-D-420: the tag kept beside the `ContainerBaseImage` digest names the exact servicing release
  (`aspnet:10.0.16-noble-chiseled-extra`), not the moving `10.0` tag, so the pinned runtime is readable from the
  project file. Same image family, still pinned by multi-arch index digest.

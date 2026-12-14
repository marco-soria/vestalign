# Development environment

## Prerequisites (Windows)
- Docker Desktop, running (PostgreSQL for Aspire and for the integration tests).
- .NET SDK from `global.json` (10.0.405, runtime 10.0.16; `rollForward: latestFeature`, Microsoft.Testing.Platform runner).
  Install the .NET 10 SDK with the standalone installer, because Visual Studio updates can remove the SDK it manages.
- Node.js 24 LTS (`.node-version`).
- pnpm through Corepack (`corepack enable`); from Brief #3 the version comes from `packageManager` in
  `src/frontend/vestalign-web/package.json`. Never npm, yarn or npx.
- Aspire CLI as a .NET global tool, at the AppHost's Aspire version (`AspireVersion` in `Directory.Packages.props`,
  17.0.1 today). It must be the only Aspire CLI on the machine, and it is shared with FinGuard: both repositories move
  to a new Aspire version together. Do not use `aspire update --self`: it is for the script and native installs, not
  for a .NET tool:
  ```powershell
  dotnet tool install -g Aspire.Cli --version 17.0.1   # first install
  dotnet tool update  -g Aspire.Cli --version <new>    # when AspireVersion changes (both repos)
  aspire --version
  aspire doctor                                        # environment check
  ```
- Local tools: `dotnet tool restore` installs `dotnet-ef` from `.config/dotnet-tools.json` (same version as EF Core).

## Package versions
Central package management: every version lives in `Directory.Packages.props`; projects reference packages without a
version. Resolve a version at the time you need it, stable only:
```powershell
pwsh scripts/Get-LatestNuGetVersion.ps1 -Id Microsoft.EntityFrameworkCore   # latest stable on any line
```
The script returns the newest stable version overall. Stay on the line the file names (for example 10.x for
`Microsoft.*` packages: 11.x pulls .NET 11 abstractions into `net10.0`); the comments in `Directory.Packages.props`
record each rule and every deviation from FinGuard.

## Refreshing pinned image digests
The PostgreSQL image is pinned by digest in one place, `src/backend/Shared/PostgresImage.cs`, which the AppHost, the
integration tests and the AppHost tests all compile. Refresh it deliberately (a new pgvector or PostgreSQL patch),
never by tag drift:
```powershell
docker buildx imagetools inspect pgvector/pgvector:pg18-trixie   # "Digest:" line = multi-arch index digest
```
1. Put the index digest (without `sha256:`) into `PostgresImage.Sha256` and update the resolved date and versions in
   its comment.
2. `pwsh scripts/dev-session.ps1 -StartAspire`, check `/health`, then `-Stop`. The data volume survives a minor
   PostgreSQL update; a major one needs a dump and restore.
3. `dotnet test --solution VestAlign.slnx` (integration tests pull the new digest; the AppHost tests assert the model
   carries it).
4. Copy the same digest into `deploy/compose/compose.local.yml` and run `pwsh scripts/compose-smoke.ps1`.

The container base images (ADR-0008) are pinned by multi-arch index digest with the tag kept beside it:
```powershell
docker buildx imagetools inspect nginxinc/nginx-unprivileged:stable-alpine           # web runtime
docker buildx imagetools inspect node:24-alpine                                      # web build stage
docker buildx imagetools inspect mcr.microsoft.com/dotnet/aspnet:10.0.16-noble-chiseled-extra  # api base (exact servicing tag)
```
- `src/frontend/vestalign-web/Dockerfile` (`FROM` lines): Dependabot's `docker` ecosystem proposes updates monthly;
  refresh by hand the same way when needed.
- `ContainerBaseImage` in `src/backend/VestAlign.Api/VestAlign.Api.csproj`: Dependabot does not read it. Refresh it in
  each majors review and after a .NET security patch, with the resolved date in its comment (monthly routine:
  `docs/runbooks/security-updates.md`).
- After either: `pwsh scripts/compose-smoke.ps1` (both images rebuilt, stack checked through web).

## Secrets
No secrets in the repo. Since Aspire 17 the AppHost parameters (for example the generated
`Parameters:postgres-password`) live in the Aspire secret store, not in .NET user secrets:
`%USERPROFILE%\.aspire\secrets\<UserSecretsId>\Development.json`. Manage them with
`aspire secret list|get|set|delete|path --apphost src/backend/VestAlign.AppHost/VestAlign.AppHost.csproj` once the
AppHost exists (Brief #2). Never print a value in a shared transcript.

Entra External ID (Brief #6, `docs/runbooks/entra-setup.md`): identifiers, not passwords, but never committed.

| Where | Keys |
| --- | --- |
| AppHost secret store | `Entra:TenantId`, `Entra:TenantSubdomain`, `Entra:ApiClientId`. With `Entra:TenantId` set the Api validates Entra tokens; without it (or under `-DevAuth`) the Api runs its development token issuer. |
| `src/frontend/vestalign-web/public/runtime-config.local.json` (gitignored) | `apiBaseUrl` and `auth`: `mode` `entra`, `clientId`, `authority`, `apiScope`, `redirectUri`. Read by development builds only; the committed `runtime-config.json` has `auth.mode` `dev`. |

## Shells
- **PowerShell 7 (recommended).** Every command in `AGENTS.md` is written for it.
- **Git Bash works**, with one difference: `Aspire.Cli` is a native tool, so the .NET SDK writes an `aspire.cmd` shim
  in `%USERPROFILE%\.dotnet\tools`, not an `aspire.exe`. Git Bash finds `.exe` files without the extension but not
  `.cmd`, so type `aspire.cmd`, or add `alias aspire=aspire.cmd` to `~/.bashrc`. `scripts/dev-session.ps1` runs with
  `pwsh` from either shell.

## Run (from Brief #2)
```powershell
dotnet tool restore
aspire run          # owner; agents use: pwsh scripts/dev-session.ps1 -StartAspire
```
The dashboard URL (with login token) is printed on start; the `web` URL is in the dashboard.

## Session script (`scripts/dev-session.ps1`)
Work-session hygiene for agents. Both state files live in `.git`, so they are never committed.

| Switch | What it does |
| --- | --- |
| `-Snapshot` | Records what already runs (processes, containers) in `.git/vestalign-session-baseline.txt`. First step of every brief. |
| `-StartAspire` | The only way an agent starts Aspire: `aspire start` for this repo, recorded in `.git/vestalign-agent-processes.txt` (PID, start time, branch). Prints the dashboard URL. |
| `-DevAuth` | With `-StartAspire`, on a machine configured for Entra: development sign-in for this run only (useful from Brief #6, see below). |
| `-WithAi` | With `-StartAspire`: adds a local Ollama with the pinned models and the development tools: the embedding tool (Brief #17) and the context catalog tool (Brief #20, `docs/runbooks/context-catalog.md`) (`VestAlign:Ai:Enabled=true`). Off by default. |
| `-Report` | Default. Lists this repo's AppHosts, Api / ng serve / DCP processes, Playwright browsers, Testcontainers and Aspire containers, marked baseline / agent / new / unknown owner. |
| `-Stop` | Stops agent-recorded AppHosts gracefully, then every other "new" item, then runs `dotnet build-server shutdown`. Never removes Docker volumes, never stops baseline items, leaves an unknown-owner AppHost alone. |
| `-WhatIf` | With any switch: shows what would happen and changes nothing. |

```powershell
pwsh scripts/dev-session.ps1 -Snapshot
pwsh scripts/dev-session.ps1 -StartAspire
pwsh scripts/dev-session.ps1 -Report
pwsh scripts/dev-session.ps1 -Stop -WhatIf
pwsh scripts/dev-session.ps1 -Stop
```

`-DevAuth` sets `Entra__TenantId` to a single space for `aspire start` only (an empty value is deleted on Windows; the
AppHost will read whitespace as no tenant, pinned by an AppHost test in Brief #6) and moves
`src/frontend/vestalign-web/public/runtime-config.local.json` to `runtime-config.local.json.devauth-bak` while Aspire
runs. A failed start restores the file at once; otherwise `-Stop` restores it. `-Snapshot` and `-Report` warn while the
file is moved aside. User secrets are never touched.

Checks: `pwsh scripts/dev-session.test.ps1` runs a throwaway copy of the script with fake `aspire`, `docker` and
`dotnet`, so nothing starts and nothing is stopped.

## Ingest prospectuses locally (from Brief #12)
An admin ingests a fund's summary prospectus in two ways. The Api can fetch it from the instrument's manifest URL on
`personal1.vanguard.com` (the only allowed host). An admin can also upload a PDF of up to about 10 MB. The Api stores
the SHA-256, page count, source and the N-1A sections, never the PDF. Ingesting the same file again changes nothing.

```powershell
pwsh scripts/dev-session.ps1 -StartAspire -DevAuth
pwsh scripts/ingest-prospectuses.ps1 -WhatIf                     # lists the calls, sends nothing
pwsh scripts/ingest-prospectuses.ps1 -Tickers VTI,VBIAX,VMFXX    # one call per ticker, one second apart
pwsh scripts/ingest-prospectuses.test.ps1                        # checks the script with fakes, sends nothing
pwsh scripts/dev-session.ps1 -Stop
```

Without `-Tickers` the script ingests every active instrument; without `-Token` it gets a development token for
`admin`. Upload by hand in Scalar (`/scalar`): `POST /api/v1/admin/instruments/{ticker}/prospectus`, multipart field
`file`. Read the result with `GET /api/v1/instruments/{ticker}/prospectus` (any signed-in user; no section text) and
`GET /api/v1/admin/instruments/{ticker}/prospectus/sections/{kind}` (admin). Never commit a Vanguard PDF or its text;
tests build synthetic PDFs (`tests/Shared/SyntheticProspectusPdf.cs`).

## Regenerate the embeddings seed (from Brief #17)
The deployed Api runs no model (ADR-0009). It imports `samples/embeddings/prospectus-embeddings-<date>.json` at startup,
once per seed file hash. The seed holds chunk ids and vectors, never text: the Api recomputes chunk text from the stored
sections with the chunking policy named in the seed. Regenerate it after a prospectus refresh, a new chunking policy, a
new risk topic list or a new model.

```powershell
pwsh scripts/dev-session.ps1 -StartAspire -DevAuth -WithAi
pwsh scripts/ingest-prospectuses.ps1                             # every active instrument, one second apart
# Aspire dashboard: start "embedding-tool" (explicit start; it waits for the database and the model download)
pwsh scripts/dev-session.ps1 -Stop
```

- `-WithAi` adds `ollama` (data volume `vestalign-ollama-data`; `OLLAMA_KEEP_ALIVE` 2 minutes), the model `embeddings`
  (`nomic-embed-text:v1.5`, about 274 MB once) and `embedding-tool`, and the model `context-model` (`qwen2.5:7b`, about
  4.7 GB once) and `context-catalog-tool` (see `docs/runbooks/context-catalog.md`). Without `-WithAi` none of them
  exists.
- The tool checks the local model's digest against the pinned one (`tools/VestAlign.EmbeddingTool/NomicEmbedder.cs`)
  and the dimension (768, the `vector(768)` columns). It adds the task prefixes `search_document: ` and
  `search_query: `; they are never stored.
- Its console output (dashboard, `embedding-tool` logs) lists chunks per ticker, missing sections, instruments without a
  current document, the file size and the file's sha256 prefix. Exit code 1 means the seed is over 3 MB: do not commit it.
- It writes the file with today's UTC date. Commit it, restart the Api and check the log line
  `Embeddings seed ... imported: N chunk vector(s), 8 topic vector(s)`. Delete an older seed in the same commit, or
  keep it: the Api always imports the newest by date.
- A vector counts only while its document hash prefix and its text fingerprint match the chunk rebuilt from the
  instrument's current document. A refreshed prospectus, or a change of the normalization or cut rules, makes the
  affected vectors stale until the seed is regenerated. The Api refuses a seed of another chunking policy or risk topic
  version.
- A model with another dimension needs a migration first; the importer rejects the seed otherwise.

## End-to-end tests (Playwright, from Brief #10)
Local only, like FinGuard: CI runs Vitest, not E2E. The suite runs against the Aspire stack in development sign-in,
with Chromium and one worker (the flows share the `investor` and `admin` development users and one database).

```powershell
pwsh scripts/dev-session.ps1 -Snapshot
pwsh scripts/dev-session.ps1 -StartAspire -DevAuth
cd src/frontend/vestalign-web
pnpm exec playwright install chromium        # once per Playwright version
$env:E2E_BASE_URL = 'http://localhost:4200'  # the web endpoint; ng serve proxies /api and /dev/token
pnpm e2e
$env:E2E_SCREENSHOTS = '1'; pnpm e2e --grep '@screenshots'   # README images in docs/images (sample data, dev users)
cd ../../..; pwsh scripts/dev-session.ps1 -Stop
```

`playwright.config.ts` has no `webServer` block and fails fast without `E2E_BASE_URL`. Every flow imports `test` from
`e2e/support.ts`, whose automatic fixtures fail a test on a request to another origin or on any app output in the
browser console. `a11y.e2e.ts` runs `@axe-core/playwright` (WCAG 2.x A/AA tags) in both themes and fails on serious or
critical violations. Vitest never picks up `e2e/` (it runs `src/**/*.spec.ts` only); ESLint covers it.

The suite changes the development database: `VHT`'s current prospectus becomes the synthetic PDF (re-fetch it with
`pwsh scripts/ingest-prospectuses.ps1 -Tickers VHT`, VA-R-025) and the `investor`'s data is deleted
(`your-data.e2e.ts`, VA-R-039). The screenshot spec saves the full pages plus the Summary and "Explore further"
sections, light and dark. Before a release, also run the [manual smoke checklist](testing/manual-smoke.md).

## Close a session
`pwsh scripts/dev-session.ps1 -Stop`, then the Close-out block (`AGENTS.md`, "Closing a work session").

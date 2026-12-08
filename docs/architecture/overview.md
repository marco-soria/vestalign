# Architecture overview

How VestAlign is built, in four views. The decisions behind them are in the [ADRs](../adr/README.md); the domain
rules in the [planning baseline](../planning-baseline.md). Names match the code: project names under `src/backend/`,
service names in [`deploy/compose/docker-compose.yaml`](../../deploy/compose/docker-compose.yaml), network names from
the [joint deployment contract](../vps-joint-deploy-contract.md) v5.

## 1. Containers

```mermaid
flowchart LR
  Browser(["Browser"])
  Entra["Entra External ID<br/>(MSAL, PKCE)"]
  Proxy["Shared Traefik proxy, TLS<br/>(VPS only)"]
  Vanguard["Vanguard summary<br/>prospectus host"]

  subgraph App["VestAlign (Docker Compose, network 10.90.0.0/24)"]
    Web["web: nginx<br/>SPA, /api forwarding,<br/>runtime-config.json, /version.json"]
    Api["api: .NET 10 Minimal APIs<br/>Api → Application → Domain<br/>Infrastructure"]
  end

  DB[("PostgreSQL 18 + pgvector<br/>schema vestalign")]

  subgraph Dev["Developer machine (offline)"]
    Ollama["Ollama"]
    EmbTool["EmbeddingTool"]
    CtxTool["ContextCatalogTool"]
    Seeds[/"embeddings seed +<br/>reviewed context catalog<br/>(committed)"/]
  end

  Browser --> Proxy --> Web --> Api --> DB
  Browser -. "sign-in" .-> Entra
  Api -. "validates JWTs" .-> Entra
  Api -. "admin-triggered fetch,<br/>SSRF guard" .-> Vanguard
  Ollama --- EmbTool --> Seeds
  Ollama --- CtxTool --> Seeds
  Seeds -. "imported or embedded<br/>at startup" .-> Api
```

- **web** (`src/frontend/vestalign-web`, nginx-unprivileged): serves the Angular SPA, forwards `/api/`, `/health` and
  `/alive` to `api:8080`, writes `runtime-config.json` from environment variables at start and serves `/version.json`.
  It is the only entry; locally Aspire runs the SPA with `pnpm start` on port 4200 instead.
- **api** (`VestAlign.Api`, chiseled .NET image): Minimal API endpoints under `/api/v1`, migrations at startup under an
  advisory lock, then the catalog manifest, the embeddings seed and the context catalog are loaded.
- **PostgreSQL 18 with pgvector**: one database, schema `vestalign`. Locally an Aspire container with a data volume; on
  the VPS the shared server, reached over `vestalign-db-net`.
- **Offline tools** (`tools/`): `VestAlign.EmbeddingTool` writes `samples/embeddings/prospectus-embeddings-*.json`;
  `VestAlign.ContextCatalogTool` drafts `src/backend/VestAlign.Infrastructure/Narrative/context-catalog.json`, which the
  author reviews ([runbook](../runbooks/context-catalog.md)). Both run only with `dev-session.ps1 -StartAspire -WithAi`;
  an architecture test keeps the Api free of any model client or tool reference.

## 2. Layers and what the architecture tests enforce

```mermaid
flowchart TB
  Api["VestAlign.Api<br/>endpoints, auth, ProblemDetails,<br/>rate limits, OpenAPI + Scalar"]
  Infra["VestAlign.Infrastructure<br/>EF Core, migrations, repositories,<br/>read services, PDF, fetcher, narrators"]
  App["VestAlign.Application<br/>Features/&lt;Area&gt;/&lt;UseCase&gt;,<br/>ports, mediator, behaviors"]
  Domain["VestAlign.Domain<br/>entities, value objects,<br/>scorer, Result / Error"]
  Defaults["VestAlign.ServiceDefaults<br/>telemetry, health, JSON logs"]
  Host["VestAlign.AppHost<br/>Aspire, Compose publish"]

  Api --> App
  Api --> Infra
  Infra --> App
  App --> Domain
  Api --> Defaults
  Host -. "runs (no reference)" .-> Api
```

`tests/VestAlign.ArchitectureTests` (ArchUnitNET) checks:

| Rule | Test |
| --- | --- |
| `Domain` depends on no other layer or package; the recommendation domain only on `Domain` and the BCL | `Domain_Types_DependOnNoOtherLayerOrPackage`, `RecommendationDomain_Types_DependOnlyOnDomainAndTheBcl` |
| `Application` has no outer-layer or infrastructure package (EF Core, Npgsql, ASP.NET Core) | `Application_Types_DependOnNoOuterLayerOrInfrastructurePackage` |
| `Infrastructure` does not depend on `Api` | `Infrastructure_Types_DoNotDependOnApi` |
| EF Core, pgvector, PdfPig and `HttpClient` only in `Infrastructure`; `ICurrentUser` implemented there | `EntityFrameworkCore_IsUsedOnlyByInfrastructure`, `Pgvector_IsUsedOnlyByInfrastructure`, `PdfPigAndHttpClient_AreUsedOnlyByInfrastructure`, `CurrentUser_Implementations_LiveInInfrastructure` |
| Endpoints never touch persistence; handlers live in `Features` and return a `Result` | `Endpoints_DoNotDependOnPersistence`, `Handlers_LiveInFeaturesAndReturnAResult`, `ApiAndInfrastructure_DoNotImplementResultErrorOrMediatorAbstractions` |
| No model client and no offline tool in the Api | `Api_RuntimeDependencies_HaveNoModelClientNorTheTool`, `Projects_NoneReferencesTheTool` |

Ownership (every user-owned row filtered by `ICurrentUser.Id`) is checked by the integration tests: each slice has an
isolation case where another user gets 404.

## 3. Recommendation flow

```mermaid
sequenceDiagram
  autonumber
  actor U as User (SPA)
  participant W as web (nginx)
  participant A as api
  participant D as PostgreSQL

  U->>W: POST /api/v1/assessments (all answers)
  W->>A: forward
  A->>A: SuitabilityScorer: scores, caps, profile (pure)
  A->>D: INSERT assessment (owner_id)
  A-->>U: 201 profile + disclaimer

  U->>W: POST /api/v1/assessments/{id}/recommendation
  W->>A: forward
  A->>D: read assessment (owner_id) and active catalog
  A->>A: eligibility, primary pick, shortlist (pure)
  A->>D: INSERT recommendation snapshot + citations
  A-->>U: 201 snapshot

  U->>W: GET /api/v1/assessments/{id}/recommendation
  W->>A: forward
  A->>D: read snapshot (owner_id)
  A->>A: template narrative from stored facts + context paragraph (embedded catalog)
  A-->>U: 200 snapshot, narrative, context, disclaimer

  U->>W: GET …/recommendation/similar/{ticker} or …/topics/{code}
  W->>A: forward
  A->>D: exact pgvector query over current vectors, limited to the funds eligible in the snapshot
  A-->>U: 200 ranked funds with excerpts (never changes the snapshot)
```

Another user's id answers 404 at every step. Nothing in this flow calls a model.

## 4. Deployment on the VPS (contract v5, Phase 6)

```mermaid
flowchart LR
  Internet(["Internet"]) -->|"HTTPS"| Traefik

  subgraph Dokploy["dokploy-network (external)"]
    Traefik["Traefik<br/>(Dokploy, TLS)"]
  end

  subgraph AppNet["VestAlign app network, 10.90.0.0/24"]
    Web["web<br/>TRUSTED_PROXY_CIDR =<br/>dokploy-network subnet"]
    Api["api<br/>trusts only 10.90.0.0/24"]
  end

  subgraph DbNet["vestalign-db-net"]
    PG[("shared PostgreSQL 18 + pgvector<br/>database and role vestalign")]
  end

  FG["FinGuard web / api<br/>(own networks, finguard-db-net)"]

  Traefik -->|"vestalign.marcosoria.dev"| Web
  Traefik --> FG
  Web --> Api
  Api --> PG
  FG -. "via finguard-db-net" .-> PG
  GHCR[("GHCR<br/>images by full SHA")] -. "pull" .-> Web
  GHCR -. "pull" .-> Api
```

- `web` joins its app network and the external `dokploy-network`; Traefik labels go on `web` only. `api` joins the app
  network and `vestalign-db-net`, so the two apps' apis never share a network.
- In the generated `docker-compose.yaml` the app network is the Aspire-named `aspire` network with the fixed subnet
  `10.90.0.0/24` (Compose prefixes it with the project name). `dokploy-network`, `vestalign-db-net` and the Traefik
  labels are added on the VPS (Dokploy's Domains tab and FinGuard's V2 bootstrap); the Compose smoke checks they are
  absent from the published file.
- Images are pulled by immutable SHA tag; nothing is built on the VPS. `/version.json` and `/api/v1/version` show the
  deployed SHA.

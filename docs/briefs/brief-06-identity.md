# Brief #6 — Identity: Entra External ID, development auth, users, `/api/v1/me`, MSAL in the SPA

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`; Docker Desktop running):
1. `git switch main; git pull --ff-only`. This file is in `docs/briefs/` (committed on the branch).
2. `claude` → `Read docs/briefs/brief-06-identity.md and execute it. Present your plan first and wait for my approval.`
3. Owner steps in the Entra admin center are marked **[Owner]**; Claude Code writes the runbook and waits for them.

| Item | Value |
| --- | --- |
| Branch | `feat/identity` |
| PR title (exact, becomes the squash commit) | `feat: add Entra External ID authentication, development auth and the current user endpoint` |
| Phase | 0 Foundations |

---

## Goal
Every API call except health, docs, meta and the development token requires a valid Entra External ID access token
with scope `access_as_user`. A user row is provisioned on first sign-in (no name or email stored). `Catalog.Admin`
gates future admin endpoints. Locally, a development token issuer replaces Entra when asked, and it can never run
outside Development. The SPA signs in with MSAL + PKCE (or the dev provider), sends the token only to the API, and
knows the current user. Contract row 9.

## Context
- Binding: `AGENTS.md`, `.claude/rules/backend.md`, `.claude/rules/frontend.md`, `.claude/rules/testing.md`,
  ADR-0006, ADR-0003, ADR-0004, `docs/decisions.md` (VA-D-007, VA-D-022: the `Catalog.Admin` role does not exist yet),
  contract row 9.
- Tenant already created by the owner ("completed through Step 7"): external tenant `vestalignid`, registrations
  `VestAlign API` and `VestAlign Web`, user flow `SignUpSignIn` with email one-time passcode.
- Reference (copy and adapt, never reference), in `$env:TEMP\finguard-ref` (refresh with `git pull --ff-only`):
  - Backend: `src/backend/FinGuard.Api/DevAuth/` (`AuthenticationSetup.cs`, `DevTokenIssuer.cs`,
    `DevTokenEndpoints.cs`), `RateLimiting/RequestPartition.cs`; tests `tests/FinGuard.Api.IntegrationTests/Tenancy/`
    (`AuthenticationTests`, `EntraAuthenticationTests`, `EntraTokens`, `ProductionEnvironmentTests`).
    FinGuard decisions to keep: D-370 (JwtBearer, no Microsoft.Identity.Web, scope fixed in code), D-379 (set
    `options.Audience` explicitly, fail the start when missing), D-446 (`dev-session.ps1 -DevAuth` is the only way
    agents run dev auth).
  - Frontend: `src/app/core/auth/*`, `core/http/auth.interceptor.ts`, `problem-details.interceptor.ts`,
    `api-error.ts`, `core/api/api-base.ts`, `features/login/*` (FinGuard D-376, D-390, D-394).
  - Runbook: `docs/runbooks/entra-setup.md` (parts A–C).
- VestAlign differences: no tenants and no onboarding page; users are provisioned automatically; one app role.

## Environment rules
Never push; versions only from CPM / the registry (stable, recorded); `-Snapshot` first, `-Stop` last; run dev auth
only through `pwsh scripts/dev-session.ps1 -StartAspire -DevAuth`. Never commit tenant ids, client ids or secrets:
API settings in user-secrets, SPA settings in `public/runtime-config.local.json` (gitignored).

## Preflight
```powershell
pwsh scripts/dev-session.ps1 -Snapshot
git -C "$env:TEMP\finguard-ref" pull --ff-only
pnpm view @azure/msal-browser dist-tags --json   # latest stable
git status --short
```

## Tasks

### 1. Branch
`git switch -c feat/identity`; commit this brief (`docs: add Brief #6`) unless it is already on `main`.

### 2. Runbook and Entra changes
- `docs/runbooks/entra-setup.md` adapted from FinGuard for `vestalignid`: Part A records what exists (tenant,
  registrations, scope `access_as_user`, user flow, redirect URI `http://localhost:4200`, SPA platform, v2 tokens) and
  adds **the app role**: on `VestAlign API` → App roles → `Catalog.Admin` (display "Catalog administrator", allowed
  member types Users/Groups, value `Catalog.Admin`), then Enterprise applications → `VestAlign API` → Users and groups
  → assign the owner's test user. Part B: local configuration (user-secrets keys, `runtime-config.local.json` shape)
  and sign-in check. Part C: the VPS origin redirect URI (Phase 6).
- **[Owner]** create and assign the role, then give Claude Code the non-secret values to put in user-secrets locally
  (tenant subdomain/id, API client id, SPA client id). Claude Code continues with dev auth if the owner is not ready.

### 3. Domain and Application: users
- `User` aggregate (`VestAlign.Domain/Users/`): `UserId` (strongly typed Guid), `ExternalIdentity` value object
  (`Issuer`, `Subject` = the token's `oid`), `CreatedAt`. Factory validates both values. No name, email or claims
  stored. No domain events (the event-hook test stays deferred, VA-D-071).
- Ports: `IUserRepository` (by external identity, add), `IUserReadService` (by id → `MeResponse`).
- `ICurrentUser` (port from #5): `IsAuthenticated`, `ExternalIdentity`, `IsCatalogAdmin`, and `UserId` (resolved
  lazily once per request via the repository; `null` when not provisioned).
- Use cases (`Features/Users/`): `EnsureCurrentUser` command (idempotent: creates the user when missing; returns
  `Created` or `Existing`), `GetCurrentUser` query (`User.NotProvisioned` → 404).
- `MeResponse`: `userId`, `isCatalogAdmin`, `createdAt`.

### 4. Infrastructure
- Migration `AddUsers`: table `vestalign.users` (`id` uuid PK, `issuer`, `subject`, `created_at`), unique
  `(issuer, subject)`. A race on first sign-in is handled: unique violation → read the existing row.
- Repository and read service implementations; `ICurrentUser` implementation reading `HttpContext.User`
  (`oid`, `iss`, `roles`) with `MapInboundClaims = false`.

### 5. Api: authentication and authorization
- `AuthenticationSetup` from FinGuard: JwtBearer with `Authentication:Schemes:Bearer:Authority` (`ciamlogin.com`) and
  `Audience` (D-379), v2 tokens, scope `access_as_user` **fixed in code**. Fallback policy: authenticated + scope.
  Policy `CatalogAdmin`: fallback + role `Catalog.Admin`.
- Development token issuer (FinGuard `DevAuth`): enabled only by `-DevAuth` in Development; `POST /dev/token` with
  users `investor` and `admin` (the latter with `Catalog.Admin`); signing key generated per process; a startup check
  fails the app when dev auth is configured in any other environment. `/dev/token` is anonymous and rate-limited by
  the `anonymous` policy.
- Endpoints (`Endpoints/MeEndpoints.cs`): `POST /api/v1/me` → `EnsureCurrentUser` (201 with `Location` when created,
  200 when existing); `GET /api/v1/me` → 200 or 404 `User.NotProvisioned`. Policy `reads` for GET, `anonymous`
  is not used.
- Rate limiting: authenticated requests partition by the token subject (hashed, never logged), anonymous by IP
  (FinGuard `RequestPartition`, without tenant).
- OpenAPI: bearer security scheme; Scalar keeps working in Development (document how to paste a dev token).
- `.claude/rules/backend.md`: anonymous list = `/health`, `/alive`, `/api/v1/meta`, `/dev/token` (Development), docs.

### 6. SPA
- `runtime-config.json` gains `auth`: `{ "mode": "dev" }` committed; `entra` mode (`clientId`, `authority`,
  `apiScope`, `redirectUri`) only in `runtime-config.local.json`. Validation as in Brief #3 (invalid → startup error).
- Copy and adapt `core/auth/*` (`AuthProvider`, `DevAuthProvider`, `EntraAuthProvider` loading MSAL lazily,
  `AuthService`, `authGuard`, `guestGuard`, `safeReturnUrl`, `provideAuth`), `core/http/*` (`authInterceptor`: token
  only for the API origin's `/api/`, 401 signs out; `problemDetailsInterceptor` → typed `ApiError`), `core/api/`
  (`api-base.ts`, `me-api.ts`).
- `provisionedGuard`: `GET /api/v1/me`; on 404 `POST /api/v1/me`; caches the result for the session.
- Login page (`/login`, `guestGuard`): "Sign in" (Entra) or "Sign in as investor / admin" (dev mode only).
- Header: "Sign in" / "Sign out" button; a "Catalog admin" badge when `isCatalogAdmin`. Home stays public; its
  "Start assessment" button still says "Available soon".
- Add `@azure/msal-browser` (exact version resolved today).

### 7. Docs
- `AGENTS.md` Commands: `-StartAspire -DevAuth`; how to get a dev token for Scalar.
- Contract "VestAlign status": row 9 → `Met (local)`.
- `docs/dev-environment.md`: user-secrets keys and `runtime-config.local.json` (no values).

## Acceptance criteria
- [ ] Without a token: `GET /api/v1/me` → 401; `/health`, `/alive`, `/api/v1/meta` still 200.
- [ ] Dev auth (`-StartAspire -DevAuth`): sign in as `investor` in the SPA → user provisioned once, header shows
      "Sign out", no admin badge; `admin` shows the badge.
- [ ] **[Owner]** Entra mode with `runtime-config.local.json`: real sign-in with email OTP works at
      `http://localhost:4200`; `/api/v1/me` returns the owner's user with `isCatalogAdmin` true. Claude Code marks this
      "owner to verify" if not done during the session.
- [ ] With `ASPNETCORE_ENVIRONMENT=Production` and dev auth configured, the api refuses to start; `/dev/token` → 404.
- [ ] No tenant id, client id or secret in the diff (`git grep` check reported).
- [ ] All tests green locally and in CI; `-Stop` → "Still running: none".

## Tests
- **Unit (Domain):** `ExternalIdentity` validation; `User.Create`.
- **Unit (Application):** `EnsureCurrentUser` creates once and returns `Existing` afterwards (fake repository);
  `GetCurrentUser` not provisioned → `User.NotProvisioned`.
- **Integration (HTTP):** Entra-shaped tokens signed with a test key (FinGuard `EntraTokens`): valid → 200; wrong
  audience, wrong issuer, expired → 401; missing scope → 403; `CatalogAdmin` policy with and without the role (test-only
  endpoint); `POST /me` 201 then 200 and one row; concurrent first `POST /me` calls → one row; **ownership:** two users
  get different `userId`s and each `GET /me` returns only its own; Production refuses dev auth; rate limit partitions
  by user (user A exhausting its window does not limit user B).
- **Architecture:** `ICurrentUser` implementation lives in Infrastructure; Application does not reference
  `System.Security.Claims` or ASP.NET Core.
- **SPA (Vitest):** provider selection from runtime config; `authInterceptor` (token only to API origin, not to
  `/health` or other origins; 401 → sign out); `safeReturnUrl` (absolute, protocol-relative and backslash URLs
  rejected); `guestGuard`/`authGuard` redirects; `provisionedGuard` (200 → cache; 404 → POST → cache; error → error
  page); header badge.

## Rules to respect
`AGENTS.md`, `.claude/rules/*`, ADR-0006. English everywhere. No personal data stored or logged.

## Out of scope
Assessments and any business endpoint (Phase 1); admin catalog endpoints (Phase 2); Compose, nginx, VPS redirect URI
(#7 / Phase 6); E2E (#10); account deletion (#21).

## Commit plan (no push)
1. `docs: add Brief #6` (if not on `main`)
2. `docs: add the Entra setup runbook`
3. `feat: add the user aggregate and current user use cases`
4. `feat: add JWT authentication, authorization policies and development auth`
5. `feat: add the current user endpoints and per-user rate limiting`
6. `feat: add sign-in, guards and interceptors to the web app`
7. `docs: update commands, dev environment and contract status`
8. `docs: add Brief #6 decisions delta` (last; record that `POST /me` provisions instead of the GET in ADR-0006)

## Pull request
Body in `.git/vestalign-pr-body.md` following the template; screenshots of the signed-out and signed-in header
(investor and admin). Title exactly as in the header.

## Report back
Plan versus result, deviations, resolved versions, which acceptance items are "owner to verify", Close-out block with
the owner's commands (push, `gh pr create` with the exact title and body file, then `git switch main;
git pull --ff-only; git branch -D feat/identity`), and the Decisions delta already committed.

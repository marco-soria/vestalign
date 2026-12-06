# ADR-0006: Identity: Entra External ID, user-owned data, admin role

- Status: Accepted, amended
- Date: 2026-12-05

## Context
The contract (row 9) requires JWT bearer against Entra External ID configured by environment variables and a
development-only auth path. VestAlign users are individuals, not entities: there is no tenant concept.

## Decision
- Own external tenant `vestalignid` (contract option A), linked to the same Azure subscription for billing; separate
  SPA (`VestAlign Web`) and API (`VestAlign API`) registrations; scope `access_as_user`; user flow `SignUpSignIn` with
  email one-time passcode. Redirect URIs: `http://localhost:4200` now, the VPS origin in Phase 6.
- API: JWT bearer with authority and audience from configuration; the `access_as_user` scope is required by the
  fallback policy; health endpoints and API docs are the only anonymous endpoints.
- App role `Catalog.Admin` on the API registration, assigned in the tenant; checked by the `CatalogAdmin` policy.
- Users: a `users` row keyed by the token's `oid` (plus the issuer), created on first `GET /api/v1/me`. No name or
  email is stored. All user data references `owner_id`.
- Development: an in-process token issuer (`/dev/token`, users `investor` and `admin`) mapped only in Development and
  guarded by a startup check that fails in any other environment (copied from FinGuard ADR-0008 and D-446).
- SPA: MSAL + PKCE behind an `AuthProvider` abstraction copied from FinGuard; Entra ids come from
  `runtime-config.json`.

## Consequences
- No tenant isolation layer; ownership isolation is tested per endpoint instead.
- Admin assignment is manual in the Entra admin center (documented in the runbook).

## Alternatives considered
- Reuse FinGuard's tenant with new registrations: possible, but sign-in branding and URLs would say FinGuard.
- Roles stored in the database: rejected, Entra app roles are enough for one role.

## Amendments
- 2026-12-06 — VA-D-084: the user is provisioned by an idempotent `POST /api/v1/me`; `GET /api/v1/me` only reads
  (Brief #6).

# ADR-0005: Local first, joint VPS deployment with FinGuard

- Status: Accepted, amended
- Date: 2026-12-05

## Context
FinGuard Phase 6 deploys FinGuard and VestAlign together on one VPS (FinGuard ADR-0021, ADR-0022, D-451). VestAlign
goes from local straight to the VPS; its videos are recorded there. Cost must stay near zero.

## Decision
- Phases 0–5 run locally with Aspire (`aspire run`) and Docker Desktop. No Azure resources besides the Entra
  External ID tenant.
- VestAlign meets `docs/vps-joint-deploy-contract.md` v3 rows 1–14: Aspire publishes Docker Compose; one entry
  container (`web`, nginx) serves the SPA and forwards `/api/`, `/health`, `/alive` to `api:8080`; configuration by
  environment variables; migrations at startup; images built by GitHub Actions after green CI and pushed to GHCR
  (`ghcr.io/marco-soria/vestalign-api`, `vestalign-web`) tagged by commit SHA.
- Naming: subdomain `vestalign.marcosoria.dev`, Compose subnet `10.90.0.0/24`, database and login role `vestalign`,
  entry container on port 8080 inside its network, no host ports in the VPS Compose.
- Files are copied from FinGuard and adapted, never referenced across repositories.
- Phase 5 produces the "VestAlign status" table for rows 1–14; the joint briefs V1–V3 are written in the FinGuard
  planning project.

## Consequences
- The deployment shape is proven early (Phase 0, Brief #7) with a local compose-smoke.
- Contract changes go to the FinGuard project as amendment requests.

## Alternatives considered
- A separate host or an Azure phase for VestAlign: rejected (cost, D-451).

## Amendments
- 2026-12-08 — VA-D-391 (Brief #22): the contract is now v5 with rows 1–16. Rows 15 (version endpoints: `/version.json`
  and `GET /api/v1/version` return the commit SHA) and 16 (build once, smoke-test those images, then publish) are met
  since Brief #17a; Phase 5 closed with the "VestAlign status" table for rows 1–16. Aspire is started locally only
  through `scripts/dev-session.ps1 -StartAspire`, never with a plain `aspire run`.

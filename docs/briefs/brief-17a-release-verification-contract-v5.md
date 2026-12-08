# Brief #17a — Release verification and joint contract v5 (version endpoints, build once, smoke, publish)

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`; Docker Desktop running):
1. `git switch main; git pull --ff-only`. This file is in `docs/briefs/` (committed on the branch).
2. `git -C $env:TEMP\finguard-ref pull --ff-only` (read-only reference; FinGuard is at least at `057c8fd`, PR #62).
3. `claude` → `Read docs/briefs/brief-17a-release-verification-contract-v5.md and execute it. Present your plan first and wait for my approval.`

| Item | Value |
| --- | --- |
| Branch | `feat/release-verification` |
| PR title (exact, becomes the squash commit) | `feat: expose the release version, smoke-test the exact images before publishing and move the contract to v5` |
| Phase | Contract readiness, inserted before Phase 3b's Brief #18 (FinGuard is preparing the joint V1) |

---

## Goal
After a deploy anyone can prove which commit of VestAlign is live, and CI publishes only the exact images it
smoke-tested. VestAlign's copy of the joint contract moves to v5 and its status answers rows 15–16, so FinGuard can
start the joint V1 without waiting for VestAlign.

## Context
- Binding: the joint contract **v5** (FinGuard `docs/vps-joint-deploy-contract.md` in `$env:TEMP\finguard-ref`),
  ADR-0008, `AGENTS.md`, `.claude/rules/*`, `docs/decisions.md` (newest delta up to VA-D-293 / VA-R-032).
- Copy and adapt from FinGuard (never reference): Brief #31 and its PR #61 (`images.yml`, `compose-smoke.ps1`,
  `scripts/ghcr-tag-state.sh` and its test, the api's `Versioning/` folder, the web `Dockerfile` and entrypoint for
  `/version.json`), and the fix PR #62. FinGuard decisions to mirror: D-481, D-482, D-486, D-487, D-488 as superseded
  by **D-490**, D-489.
- Accepted by FinGuard (D-469, contract v4): VA-AR-001, VA-AR-003, VA-AR-004. FinGuard also chose the reference stack
  (D-471: Dokploy with Traefik, Tailscale, R2, UptimeRobot), the networking (D-472), public GHCR packages and
  `linux/amd64` only (D-473, D-489), and an 8 GB x86 VPS, netcup first (D-474). The joint V1–V3 briefs live in the
  FinGuard project; VestAlign receives only the contract (FinGuard D-483).
- Platform facts adopted by FinGuard (contract v5 note to VestAlign): netcup VPS 1000 G12.5 (8 GB, x86, Manassas);
  Dokploy's control plane ~1.5 GB at rest. **Dokploy's Domains tab adds the Traefik labels and `dokploy-network` to
  `web`**: VestAlign's compose files carry no Traefik labels and no `dokploy-network`. The shared PostgreSQL (pgvector
  PG18) is a Dokploy Compose service backed up to R2, so `docker-compose.yaml` keeps no database service (only
  `compose.local.yml` has one). Auto-deploy off; CI deploys through Dokploy's private API over Tailscale (joint V3).
  Readiness for monitoring and deploy verification = `/health` (row 4, already DB-aware).
- When rows 1–16 are met, the owner sends the "VestAlign status" table to the FinGuard planning project.
- FinGuard planning answers (2026-12-08): **VA-AR-002 accepted.** Dokploy's Traefik has no body limit unless the
  Buffering middleware is attached, which it will not be; each app keeps its own limit (VestAlign: Kestrel 10 MB, entry
  nginx `client_max_body_size 11m`, both already in place). Traefik's entrypoint `readTimeout` (60 s) covers the whole
  body; V2 tests a real 11 MB upload from Lima (FinGuard R-74). **The Aspire dashboard is excluded on the VPS**
  (`WithDashboard(false)`, already set; `aspire` in the compose file is only the network name). On the VPS `web` only
  `expose`s 8080 (already so in `docker-compose.yaml`); the V2 overlay drops any `ports`.
- The owner deleted `docs/joint/finguard-handoff-2026-12-07-ai-and-vps-budget.md` (PR #25, recommended by FinGuard);
  the contract's VestAlign section still links to it.
- Today `images.yml` rebuilds both images after CI and pushes `<sha>` and `main` directly; the compose smoke runs on
  separately built images. No version endpoint exists.

### Planning decisions (record them in the delta, mirroring FinGuard)
| Topic | Decision |
| --- | --- |
| Version | Both images receive the full 40-character commit SHA at build time. Api: MSBuild property `VestAlignSha` (default `dev`) compiled in as `AssemblyMetadata` (not `SourceRevisionId`, which SourceLink fills from git), the SDK's own revision label off and `ContainerLabel` `org.opencontainers.image.revision`. Web: build argument `VESTALIGN_SHA` (default `dev`), the same label. Both builds refuse any value other than 40 lower-case hex or `dev` |
| Endpoints | `web` serves `/version.json`; the api serves `GET /api/v1/version`. Both anonymous, return only `{ "sha": "<40 chars or dev>" }`, `Cache-Control: no-store`; the api endpoint uses the `anonymous` rate-limit policy and is in the OpenAPI document with its 429 response |
| Build once | `images.yml` builds each image once into the runner's engine, runs `scripts/compose-smoke.ps1` against those exact images (health, entry, both version endpoints and both labels equal the SHA), and only then pushes |
| Tags | Immutable full-SHA tag, never overwritten, plus the moving `main` tag. Existence check with `scripts/ghcr-tag-state.sh`: exists, missing (`not found` / `manifest unknown`) or any other error → fail the job. Both tags exist → no build, `main` moved. Otherwise build, smoke, push only the missing full-SHA tags |
| Moving `main` (FinGuard D-490) | Push the very image behind the full-SHA tag with `docker tag` + `docker push`; when the full-SHA tag already existed in GHCR, `docker pull` it first, never this run's rebuild. **Never** `docker buildx imagetools create` with a single source (it wraps the image in a new index and changes the digest). After pushing, check that the full-SHA tag and `main` resolve to the same digest and fail otherwise. Digests go to the job summary |
| Platform | `linux/amd64` only: remove the `platform` input and `setup-qemu-action` |

## Environment rules
Never push branches or images, never run workflows, never change GitHub settings; `-Snapshot` first and `-Stop` last;
pnpm only; versions of any new action pinned by commit SHA (resolve at execution, same as FinGuard's where possible).

## Tasks

### 1. Branch
`git switch -c feat/release-verification`; commit this brief (`docs: add Brief #17a`).

### 2. Bake the SHA and expose the version
- Api: `VestAlignSha` property, `AssemblyMetadata`, validation, `ContainerLabel`; `Versioning/` in the Api composition
  root with `GET /api/v1/version`; OpenAPI document (and snapshot, if the repo has one) updated.
- Web: `ARG VESTALIGN_SHA=dev`, validation in the Dockerfile, label, `/version.json` written into the image (static
  file, `no-store` in `default.conf`); `40-vestalign-config.sh` untouched unless needed, with its tests.
- Local Aspire and `compose.local.yml` report `dev`.

### 3. Compose smoke
`compose-smoke.ps1` takes the expected SHA (default `dev`) and the image references to test (default: build locally
as today); it checks `/version.json` through `web`, `/api/v1/version` through `web`, and both image labels. If the
smoke's anonymous rate-limit override is too tight for the extra request, raise it by one (as FinGuard D-487) and
say so.

### 4. `images.yml`: build once → smoke → publish
Rewrite following the table above and FinGuard's PR #61 + #62 (copy and adapt `ghcr-tag-state.sh` and its test; run
the test in CI where VestAlign runs its other script tests). Keep: `workflow_run` of CI only for a successful push to
`main` in this repository, `workflow_dispatch`, `GITHUB_TOKEN` only, `permissions` minimal, concurrency group.
actionlint clean.

### 5. Contract v5 and docs
- `docs/vps-joint-deploy-contract.md`: replace everything above the `---` line with FinGuard's v5 text as of
  `$env:TEMP\finguard-ref` (do not edit it). VestAlign section:
  - status table: add rows 15 and 16 ("Met (local)" with where; the real first publish after merge is the owner's
    check), update row 14 and row 12 ("no model container on the VPS");
  - amendment table: VA-AR-001, VA-AR-003, VA-AR-004 marked **Accepted (FinGuard D-469, contract v4)**; VA-AR-002 marked
    **Accepted (FinGuard planning 2026-12-08; real 11 MB upload tested in V2, FinGuard R-74)**;
  - replace the paragraph that links the deleted handoff file with one sentence citing FinGuard D-469 and contract v4.
- ADR-0008: `## Amendments` entry only if its text contradicts build once / version endpoints; otherwise none.
- `deploy/compose/README.md` and `docs/github-setup.md` (if it describes the images workflow): describe the new flow.

## Acceptance criteria
- [ ] `GET /api/v1/version` and `/version.json` return exactly `{ "sha": "dev" }` locally; anonymous; `no-store`.
- [ ] A build with an invalid SHA value fails (api and web), tested or shown in the report.
- [ ] Compose smoke green locally with the new checks; CI's compose job green.
- [ ] `images.yml`: smoke runs before any push; `main` moved with `docker tag` + `docker push` of the full-SHA image;
      digest equality check; `ghcr-tag-state.sh` cases tested in CI; actionlint clean. A documented dry run of the
      workflow logic is enough (no real push from this branch).
- [ ] Contract v5 in the repo; VestAlign status answers rows 1–16; no link to the deleted handoff.
- [ ] A check (test or compose-smoke assertion) proves `docker-compose.yaml` has no Traefik labels, no
      `dokploy-network`, no database service, no dashboard service and no `ports` on any service.
- [ ] Build 0 warnings; all suites green; E2E twice; `-Stop` → "Still running: none"; compose stack down.

## Tests
- **API (integration):** version endpoint shape, anonymous access, `no-store`, rate-limit policy; OpenAPI contains it.
- **Unit:** SHA validation helper (if any logic lives in code).
- **Scripts:** `ghcr-tag-state.test.sh` cases (exists, `not found`, `manifest unknown`, other error), the config
  script tests still green.
- **Compose smoke:** both version endpoints and labels.

## Rules to respect
`AGENTS.md`, `.claude/rules/*`, the contract (rows 1–16 are acceptance criteria). English everywhere.

## Out of scope
VPS, Dokploy, `dokploy-network` in the compose files, deploy step, UI version footer (all joint V1–V3 in FinGuard);
JSON console logs (Brief #21).

## Commit plan (no push)
1. `docs: add Brief #17a`
2. `feat: bake the commit sha into the images and expose version endpoints`
3. `ci: smoke-test the exact images before publishing them to GHCR`
4. `docs: move the joint contract to v5`
5. `docs: add Brief #17a decisions delta` (last; include the planning decisions above, IDs after VA-D-293 / VA-R-032)

## Pull request
Body in `.git/vestalign-pr-body.md` following the template; test counts, smoke output, the dry run of the workflow
logic. Title exactly as in the header. State that the first real `images.yml` run after merge is the only live test of
the GHCR "tag already exists" path and the owner watches it.

## Report back
Plan versus result, deviations, Close-out block with the owner's commands (`git push -u origin
feat/release-verification`, `gh pr create` with the exact title and `--body-file .git/vestalign-pr-body.md`, then after
merge `git switch main; git pull --ff-only; git branch -D feat/release-verification`), what to watch in the first
`images.yml` run (exists check, both digests equal, summary), and the Decisions delta already committed.
End with the **"VestAlign status" table for rows 1–16 as a paste-ready block** for the FinGuard planning project,
marking clearly what is met locally, what is partly met (row 8, JSON logs in Brief #21) and what is deferred to the
joint V1–V3.

# CI/CD

## CI today (`.github/workflows/ci.yml`)
Runs on every push to `main` and on every pull request. Superseded runs of the same ref are cancelled. The token is
read-only (`permissions: contents: read`). Every action is pinned by commit SHA.

| Job | What it does | When it runs |
| --- | --- | --- |
| `hygiene` | On pull requests: fails if an existing line of `docs/decisions.md` was changed or removed (append-only). Always: fails if `package-lock.json`, `yarn.lock` or `npm-shrinkwrap.json` is tracked (pnpm only). | Always |
| `detect` | Sets `dotnet` (a `*.slnx` is tracked) and `frontend` (`src/frontend/vestalign-web/package.json` exists). | Always |
| `backend` | SDK from `global.json`, `dotnet restore`, `dotnet format --verify-no-changes`, a NuGet audit (`dotnet list package --vulnerable --include-transitive`: any vulnerable package or audit problem fails), `build -c Release`, `test`. | `dotnet == 'true'` |
| `frontend` | pnpm (version from `packageManager`), Node from `.node-version`, `install --frozen-lockfile`, `pnpm audit --audit-level high`, lint, test, build. | `frontend == 'true'` |
| `ci-gate` | Fails if any job failed or was cancelled; skipped jobs are fine. | Always (`if: always()`) |

`backend` runs every test project in `VestAlign.slnx` (unit, integration, architecture, AppHost) through
Microsoft.Testing.Platform. There is no guard: if the solution has no test project, `dotnet test` prints "No test
projects were found." and exits 1, so the job fails (VA-R-009 closed). The integration tests start PostgreSQL
(`pgvector/pgvector`, the digest in `src/backend/Shared/PostgresImage.cs`) with Testcontainers, so the runner needs
Docker; `ubuntu-latest` provides it, and locally Docker Desktop must be running. The AppHost tests build the Aspire
model in publish mode and start nothing.

`ci-gate` is the only status check to require in the branch ruleset (`docs/github-setup.md`, step 6). A job that
`detect` turns off is skipped and `ci-gate` stays green.

Not in CI: the Playwright E2E suite runs locally against Aspire (`docs/dev-environment.md`), and the
[manual smoke checklist](testing/manual-smoke.md) runs before a release.

The decisions guard counts deleted lines in `git diff --numstat origin/<base>...HEAD -- docs/decisions.md`. A changed
line is one deletion plus one addition, so appending passes and any edit or removal fails.

Dependabot (`.github/dependabot.yml`) opens monthly grouped minor and patch updates for NuGet and GitHub Actions;
majors are adopted in dedicated briefs. The `npm` (pnpm) and `docker` (web Dockerfile base images) ecosystems cover the
web app. Aspire packages are updated like the others; the Aspire CLI is shared with FinGuard, so an Aspire update
moves both repositories and the CLI together (`docs/dev-environment.md`).

Lint workflow files locally with the pinned actionlint image (no npx, no pnpm dlx), from the repo root in PowerShell:
```powershell
docker run --rm -v "${PWD}:/repo" -w /repo rhysd/actionlint@sha256:b1934ee5f1c509618f2508e6eb47ee0d3520686341fec936f3b79331f9315667 -color   # 1.7.12
```
From Git Bash, prefix it with `MSYS_NO_PATHCONV=1` and use `$(pwd -W)`, or the `/repo` paths are rewritten.

## Compose readiness (Brief #7, ADR-0008)
- `hygiene` also runs actionlint (pinned image digest, as above), `40-vestalign-config.test.sh` and
  `scripts/ghcr-tag-state.test.sh` (bash).
- `compose-smoke` job, when both `dotnet` and `frontend` are true: `scripts/compose-smoke.ps1` builds both images,
  starts `deploy/compose/docker-compose.yaml` with `compose.local.yml` and checks the stack through the web entry
  container, including both version endpoints and image labels against the commit SHA; it always ends with
  `docker compose down`. `ci-gate` needs it.
- `.github/workflows/images.yml` (Brief #17a, build once): runs on `workflow_run` of CI, only when CI succeeded for a
  `push` to `main` in this repository, and on `workflow_dispatch`; checks out the commit CI tested; `linux/amd64` only;
  `packages: write` on that job only, `GITHUB_TOKEN` only. Steps:
  1. `scripts/ghcr-tag-state.sh` checks each full-SHA tag: `exists`, `missing` (`not found` / `manifest unknown`), any
     other error fails the job. Both exist: no build, only `main` is moved.
  2. Otherwise both images are built once into the runner's engine with the SHA baked in (`-p:VestAlignSha`,
     `VESTALIGN_SHA`), and `scripts/compose-smoke.ps1 -ApiImage -WebImage -Sha` tests those exact images.
  3. Only after a green smoke, the missing full-SHA tags are pushed (an existing one is never overwritten).
  4. `main` is moved with `docker tag` + `docker push` of the image behind the full-SHA tag (pulled first when it
     already existed in GHCR, never this run's rebuild; never `imagetools create`, FinGuard D-490). The job fails unless
     both tags resolve to the same digest; digests go to the job summary.

  5. The `deploy` job (`needs: images`, environment `production`, concurrency `ms-prod-vestalign`) deploys to the VPS
     through Tailscale and Dokploy and verifies the live SHA with `marcosoria-infra`'s `verify-release.ps1`, gated by
     the environment variable `DEPLOY_ENABLED` and the head of `main` (VA-D-401). By hand: `workflow_dispatch` with
     `deploy: true`. Details and rollback: [VPS deploy runbook](runbooks/vps-deploy.md).

  After the first run, link both GHCR packages to the repository.

No CD to any cloud: VestAlign is deployed only on the shared VPS (ADR-0005).

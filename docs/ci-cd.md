# CI/CD

## CI today (`.github/workflows/ci.yml`)
Runs on every push to `main` and on every pull request. Superseded runs of the same ref are cancelled. The token is
read-only (`permissions: contents: read`). Every action is pinned by commit SHA.

| Job | What it does | When it runs |
| --- | --- | --- |
| `hygiene` | On pull requests: fails if an existing line of `docs/decisions.md` was changed or removed (append-only). Always: fails if `package-lock.json`, `yarn.lock` or `npm-shrinkwrap.json` is tracked (pnpm only). | Always |
| `detect` | Sets `dotnet` (a `*.slnx` is tracked) and `frontend` (`src/frontend/vestalign-web/package.json` exists). | Always |
| `backend` | SDK from `global.json`, `dotnet restore`, `dotnet format --verify-no-changes`, `build -c Release`, `test`. | `dotnet == 'true'` |
| `frontend` | pnpm (version from `packageManager`), Node from `.node-version`, `install --frozen-lockfile`, lint, test, build. | `frontend == 'true'` |
| `ci-gate` | Fails if any job failed or was cancelled; skipped jobs are fine. | Always (`if: always()`) |

`backend` runs every test project in `VestAlign.slnx` (unit, integration, architecture, AppHost) through
Microsoft.Testing.Platform. There is no guard: if the solution has no test project, `dotnet test` prints "No test
projects were found." and exits 1, so the job fails (VA-R-009 closed). The integration tests start PostgreSQL
(`pgvector/pgvector`, the digest in `src/backend/Shared/PostgresImage.cs`) with Testcontainers, so the runner needs
Docker; `ubuntu-latest` provides it, and locally Docker Desktop must be running. The AppHost tests build the Aspire
model in publish mode and start nothing.

`ci-gate` is the only status check to require in the branch ruleset (`docs/github-setup.md`, step 6). Until Brief #2
adds the solution and Brief #3 the Angular app, `backend` and `frontend` are skipped and `ci-gate` is green.

The decisions guard counts deleted lines in `git diff --numstat origin/<base>...HEAD -- docs/decisions.md`. A changed
line is one deletion plus one addition, so appending passes and any edit or removal fails.

Dependabot (`.github/dependabot.yml`) opens monthly grouped minor and patch updates for NuGet and GitHub Actions;
majors are adopted in dedicated briefs. The `npm` (pnpm) and `docker` ecosystems are added with the web app.

Lint workflow files locally with the pinned actionlint image (no npx, no pnpm dlx), from the repo root in PowerShell:
```powershell
docker run --rm -v "${PWD}:/repo" -w /repo rhysd/actionlint@sha256:b1934ee5f1c509618f2508e6eb47ee0d3520686341fec936f3b79331f9315667 -color   # 1.7.12
```
From Git Bash, prefix it with `MSYS_NO_PATHCONV=1` and use `$(pwd -W)`, or the `/repo` paths are rewritten.

## Planned (Brief #7, Compose readiness)
Same shape as FinGuard, to meet the joint deployment contract (`docs/vps-joint-deploy-contract.md`, rows 11 and 14):
- `compose-smoke` job in `ci.yml`, when both `dotnet` and `frontend` are true: publishes the Compose stack from the
  AppHost, builds both images, starts the stack and checks it through the web entry container.
- `.github/workflows/images.yml`: runs on `workflow_run` of CI, only when CI succeeded for a push to `main`; builds the
  commit CI tested and pushes the api and web images to GHCR with immutable SHA tags (and `main`). Also
  `workflow_dispatch`. The deployment step comes with the joint Phase 6 briefs.

No CD to any cloud: VestAlign is deployed only on the shared VPS (ADR-0005).

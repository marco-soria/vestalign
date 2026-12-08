# GitHub setup and Git workflow (Windows)

One-time setup for `marco-soria/vestalign`, then the cycle for every brief. Same model as FinGuard
(`docs/git-workflow.md` there): one developer, AI assistants, every change through a PR checked by CI.

## 0. Machine prerequisites (PowerShell 7)
FinGuard's machine already has them; check the versions:
```powershell
git --version; gh --version; pwsh --version
dotnet --list-sdks            # a 10.0.x SDK
node --version                # 24.x
corepack enable; pnpm --version
docker version --format '{{.Server.Version}}'
aspire --version              # Aspire CLI as a .NET global tool, same version as the AppHost (FinGuard: 17.0.0)
```
Keep one Aspire CLI per machine (FinGuard `docs/dev-environment.md`). Git settings:
```powershell
git config --global init.defaultBranch main
git config --global core.longpaths true
gh auth status                # sign in with `gh auth login` if needed
```

## 1. Create the remote repository
Public, like FinGuard (rulesets and branch protection are available for public repositories on GitHub Free):
```powershell
gh repo create marco-soria/vestalign --public `
  --description "Educational investment suitability engine: .NET 10, Clean Architecture, Aspire, Angular 22, PostgreSQL" `
  --license mit
```
`--license mit` creates an initial commit with `LICENSE` on `main`.

## 2. Connect the local folder and make the planning commit
`D:\dev\projects\vestalign` already holds the planning files (AGENTS.md, CLAUDE.md, `.claude/`, `docs/`, `samples/`).
Claude cannot write into `.claude\` remotely, so the Claude Code settings and rules arrive in `setup\claude\`;
move them first:
```powershell
cd D:\dev\projects\vestalign
Move-Item setup\claude .claude; Remove-Item setup     # .claude\settings.json and .claude\rules\*.md
git init -b main
git config core.autocrlf false          # LF in the repo; .gitattributes arrives with Brief #1
git remote add origin https://github.com/marco-soria/vestalign.git
git pull origin main                    # brings LICENSE
git add .
git commit -m "docs: add planning baseline, ADRs, agent rules and instrument sample"
git push -u origin main
```
This is the only direct commit to `main`. Everything after it goes through PRs.

## 3. Repository settings (Settings → General)
- Features: Issues on; Wiki, Projects, Discussions off.
- Pull Requests: **Allow squash merging only** (untick merge commits and rebase merging); default squash message
  **"Pull request title"** (the PR title becomes the commit, FinGuard D-28); tick **Always suggest updating pull
  request branches** and **Automatically delete head branches**.
- About (gear icon on the main page): topics `dotnet`, `aspire`, `angular`, `clean-architecture`, `ddd`,
  `postgresql`, `entra-id`, `fintech`, `suitability`.

## 4. Actions and packages
- Settings → Actions → General: allow GitHub Actions; **Workflow permissions: Read repository contents** (workflows
  ask for `packages: write` per job, as FinGuard's `images.yml` does); leave "Allow GitHub Actions to create and
  approve pull requests" off.
- GHCR packages `vestalign-api` and `vestalign-web` appear after the first `images.yml` run (Brief #7). They start
  private; link them to the repository (package settings → "Manage Actions access" / "Connect repository"). Contract v5
  makes them public (FinGuard D-473); the visibility change happens in the joint V1. `images.yml` builds each image
  once, smoke-tests it and only then pushes the full-SHA tag and moves `main` (Brief #17a, `docs/ci-cd.md`); watch
  the first run's job summary for both digests.

## 5. Security (all free for public repositories)
Settings → Advanced Security (or "Code security"):
- Dependency graph, **Dependabot alerts** and **Dependabot security updates**: on.
- **Secret scanning** and **Push protection**: on.
- Code scanning with CodeQL default setup: optional; turn it on once C# and TypeScript code exist (after Brief #3).
Dependabot version updates come from `.github/dependabot.yml` (Brief #1), monthly and grouped, majors ignored, like
FinGuard.

## 6. Ruleset for `main` (after Brief #1 is merged)
The required check must have run once before GitHub lets you select it, so create the ruleset after the first PR.
Settings → Rules → Rulesets → New branch ruleset:
- Name `main`, Enforcement **Active**, target **Default branch**, no bypass list.
- Rules: Restrict deletions; Require linear history; **Require a pull request before merging** (required approvals
  **0**: a solo author cannot approve their own PR; allowed merge method: squash); **Require status checks to pass**
  → add `ci-gate`, tick "Require branches to be up to date"; Block force pushes.

## 7. Secrets and variables
None now. CI needs no secrets (tests use Testcontainers; auth tests use the dev issuer). The Entra ids are not
secrets but stay out of the repo: locally in user-secrets / `runtime-config.local.json`, in Compose through `.env`.
Phase 6 adds the VPS deployment secrets in an environment `vps` with required reviewers.

## 8. Cycle for each brief
1. Planner (Claude Desktop project) writes the brief; save it as `docs/briefs/brief-NN-<name>.md`.
2. Start from an up-to-date `main` and let Claude Code create the branch named in the brief:
   ```powershell
   git switch main; git pull --ff-only
   claude
   # Prompt: Read docs/briefs/brief-NN-<name>.md and execute it. Present your plan first and wait for my approval.
   ```
3. Claude Code implements and commits on the branch; it never pushes. It ends with the Close-out block and a
   Decisions delta, and leaves the PR body in `.git/vestalign-pr-body.md`.
4. Review locally (`git log --oneline main..HEAD`, `git diff main...HEAD`), then:
   ```powershell
   git push -u origin <branch>
   gh pr create --base main --head <branch> --title "<exact title from the brief>" --body-file .git/vestalign-pr-body.md
   ```
5. CI runs; fix on the same branch if red. Read the diff on GitHub as a reviewer.
6. Squash and merge when `ci-gate` is green; the branch is deleted automatically.
7. Clean up:
   ```powershell
   git switch main; git pull --ff-only; git branch -D <branch>   # -D: squash leaves the branch "unmerged" for Git
   ```
8. The Decisions delta goes into `docs/decisions.md` in the same PR. Re-upload `docs/decisions.md` (and any changed
   ADR, the baseline or AGENTS.md) to the Claude Project knowledge.

Rules: branch names `<type>/<short-description>` (`feat`, `fix`, `chore`, `docs`, `test`, `refactor`, `ci`); small
PRs; at most two branches in parallel and only one of them with a decisions delta.

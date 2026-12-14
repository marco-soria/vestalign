# VestAlign — decisions log

Paste this file into the Claude Project knowledge and update it at the end of every session ("Decisions delta").
Newest delta first. Append-only: correct an entry with a new one that supersedes it. IDs: `VA-D-###` decisions,
`VA-R-###` risks, `VA-Q-###` open questions. FinGuard entries are cited as "FinGuard D-###".

## Delta 2026-12-13 (chore: update Aspire to 17.0.1)

Branch `chore/aspire-17-0-1`, owner request. Aspire 17.0.1 (patch, released 2026-12-04), the coordinated move with
FinGuard (same bump today) and the shared Aspire CLI, which the owner updated to 17.0.1 (`aspire --version`
17.0.1+81f56a6b). Preflight: no `Aspire.AppHost.Sdk` (the AppHost uses `Microsoft.NET.Sdk` with
`AspireUseCliBundle`), no underscore-prefixed MTP workaround property in any project, props, targets or `global.json`.

### Decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-426 | `AspireVersion` moves from 17.0.0 to 17.0.1 (`Aspire.Hosting.AppHost`, `.Dotnet`, `.PostgreSQL`, `.JavaScript`, `.Docker`, `.Testing`). `AspireNpgsqlEfVersion` (already 17.0.1) is folded into `AspireVersion`. All seven are stable 17.0.1 on nuget.org (flat container index, 2026-12-13) | Owner approval of the plan |
| VA-D-427 | `CommunityToolkit.Aspire.Hosting.Ollama` stays on stable 17.0.0, pinned literally instead of `$(AspireVersion)`: 17.0.1 exists only as beta (`17.0.1-beta.1093`, `-beta.1137`); 17.0.0 needs Aspire.Hosting >= 17.0.0, so it runs on 17.0.1. Back to `AspireVersion` when a stable 17.0.1 or later ships | Owner: no beta packages |
| VA-D-428 | The `Aspire.*` ignore rule leaves `.github/dependabot.yml`; Aspire updates arrive in the monthly NuGet group. `docs/ci-cd.md` says an Aspire update moves both repositories and the shared CLI together; `docs/dev-environment.md` names 17.0.1 | Removal planned in the rule's own comment |

### Risks
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-008 | Done: VestAlign, FinGuard and the shared Aspire CLI move to 17.0.1 together (VA-D-426) | Owner, 2026-12-13 |
| VA-R-050 | Open: a monthly Dependabot group can now propose an Aspire version the shared CLI does not have yet; such a PR waits until FinGuard and the CLI move too | Check the CLI version before merging an Aspire bump |

### Results
- `dotnet list VestAlign.slnx package --include-transitive`: every `Aspire.*` package resolves to 17.0.1;
  `CommunityToolkit.Aspire.Hosting.Ollama` 17.0.0. `--vulnerable`: no vulnerable packages.
- `dotnet format VestAlign.slnx --verify-no-changes`: clean. `dotnet build -c Release`: 0 warnings, 0 errors.
- `dotnet test --solution VestAlign.slnx -c Release`: 1014 of 1014 passed, 0 failed.
- `dev-session.ps1 -StartAspire`: `/health` 200, `/alive` 200; then `-Stop`.
- `scripts/compose-publish.ps1` with Aspire CLI 17.0.1: `deploy/compose/docker-compose.yaml` is byte-identical to the
  17.0.0 output (no changes; the infra repo's `apps/vestalign` compose and check-drift are unaffected).
- `scripts/compose-smoke.ps1 -Sha <HEAD>` (as CI): both images built, every check PASS, "Compose smoke passed".
- Decisions guard: `git diff --numstat main...HEAD -- docs/decisions.md` shows 0 deletions.

### Next step
Owner: push, open and merge the PR together with FinGuard's 17.0.1 bump.

## Delta 2026-12-13 (docs: add the video links and finish the v1.0.0 release notes)

Branch `docs/video-links`, owner request. Docs only; nothing started (`-Snapshot` showed nothing running).

### Decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-423 | Both videos are published on YouTube: product demo and technical deep dive | Owner, 2026-12-13 |
| VA-D-424 | Links recorded: the README Videos line under "Live demo" replaces the commented placeholder (VA-D-409), and `## Videos` in `.github/release-notes/v1.0.0.md` lists both with one sentence each | |
| VA-D-425 | Release notes final: "draft" removed; a "Changes since the draft (#37–#41)" section (CVE-2026-128145 and .NET 10.0.16 servicing in packages and the api base image, paced prospectus bootstrap 37 of 37 with the seed matched, reason-text polish); open items from VA-R-042..VA-R-045. The `v1.0.0` tag and GitHub release are pending the owner | Supersedes the "draft" status of VA-D-409 |

### Risks
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-047 | Closed: `images.yml` run 49185805712 deployed `4d6ae09` (#41, api image on runtime 10.0.16) and its `deploy` job verified the live release, `RESULT: PASS (8/8)` | Read with `gh` (read-only), 2026-12-13 |
| VA-R-049 | Closed: the README Quality table said 263 Vitest tests, stale since #38 (VA-D-414: 264). `pnpm test` recounted 264 of 264 passed; README and release notes now say 264, "Counts as of 2026-12-13". Backend 1014 (761 + 222 + 14 + 17) matches VA-D-422's run; E2E 29 matches VA-D-414 | Found and fixed in this branch |

### Results
- Both README links resolve: `youtu.be` redirects to `youtube.com/watch` with HTTP 200, and YouTube oEmbed returns
  each video's title.
- Secret scan over the added lines (IPv4, GUIDs, token and key patterns): no match.
- Decisions guard: `git diff --numstat main...HEAD -- docs/decisions.md` shows 0 deletions.

### Next step
Owner: push, open and merge the PR, then create the `v1.0.0` tag and the GitHub release from
`.github/release-notes/v1.0.0.md`.

## Delta 2026-12-13 (fix: apply the December 2026 .NET servicing release (10.0.16))

Branch `fix/december-2026-security-update`, owner request. .NET 10.0.16 (2026-12-08, security release; SDK 10.0.405 in
band 4xx, per `release-metadata/10.0/releases.json`). Read-only audit first: the runtime packages and the api base
image digest were already on 10.0.16 since #37 (VA-D-410, VA-D-412); only the SDK pin and the image tag were behind.

### Decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-419 | `global.json` moves from 10.0.403 to 10.0.405 (`rollForward: latestFeature` kept). Supersedes VA-D-413: the owner has SDK 10.0.405 installed since 2026-12-09 (VA-R-046), so the pin no longer forces an install, and FinGuard keeps its own `global.json` | Owner approval of the audit plan |
| VA-D-420 | `ContainerBaseImage` tag changes from `aspnet:10.0-noble-chiseled-extra` to `aspnet:10.0.16-noble-chiseled-extra`, digest unchanged (`sha256:ec3eec86…`). `docker buildx imagetools inspect` of the 10.0.16 tag returns this index digest on 2026-12-13 | ADR-0008 amendment |
| VA-D-421 | `MicrosoftNet10Version` stays 10.0.16 and the `Microsoft.Bcl.Cryptography` advisory pin (VA-D-410) stays; `MicrosoftExtensions10Version` 10.11.1 is a separate train and unchanged | |
| VA-D-422 | Monthly security-update routine: `docs/runbooks/security-updates.md` (release metadata, SDK band, runtime packages, advisory pins, base image tag and digest, audits, image runtime check, record). Modelled on FinGuard D-519, written for VestAlign | `docs/dev-environment.md` links it |

### Results
- `dotnet --version` in the repo: 10.0.405.
- `dotnet list VestAlign.slnx package --vulnerable --include-transitive`: no vulnerable packages in any of 14 projects.
- `pnpm audit --audit-level high`: "No known vulnerabilities found".
- `dotnet format VestAlign.slnx --verify-no-changes`: clean. The first run without the solution argument crashed
  (`0xC0000005`, segfault in the format host); the retry with `VestAlign.slnx` exited 0.
- `dotnet build -c Release`: 0 warnings, 0 errors.
- `dotnet test --solution VestAlign.slnx`: 1014 of 1014 passed on runtime 10.0.16.
- `dotnet publish src/backend/VestAlign.Api -c Release -t:PublishContainer -p:ContainerImageTag=secupdate`: built on
  `aspnet:10.0.16-noble-chiseled-extra@sha256:ec3eec86…`; `docker run --rm --entrypoint dotnet vestalign-api:secupdate
  --list-runtimes`: `Microsoft.AspNetCore.App 10.0.16`, `Microsoft.NETCore.App 10.0.16`.
- Decisions guard: `git diff --numstat main...HEAD -- docs/decisions.md` shows 0 deletions.

### Next step
Owner: push, open and merge the PR; check that the `deploy` job verifies the new SHA.

## Delta 2026-12-10 (docs: record the VPS data bootstrap result)

Branch `docs/vps-data-bootstrap-result`. The owner ran the runbook step "Data bootstrap after the first deploy" against
`https://vestalign.marcosoria.dev` after #38 and #39 were deployed (`-PauseSeconds 7`, `-SeedFile
samples/embeddings/prospectus-embeddings-2026-12-07.json`).

### Decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-418 | Production prospectuses bootstrapped: 37 of 37, 36 `Created` and VSCGX `Unchanged`; no 422 and no 429 rows, no warnings. 35 documents have 11 sections; VMFXX and VUSXX have 10 (money market funds have no `PortfolioTurnover`, as in VA-D-290). Every hash prefix matches the 2026-12-07 seed (checked by the script and by hand), so the excluded list is "none" and no seed regeneration is needed | Owner run, output pasted in the session |

### Risks
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-048 | Closed: every fund has its prospectus on the VPS and all 37 count for exploration (VA-D-418) | |

### Next step
Owner: open a recommendation on the live site and check the prospectus excerpts and the exploration lists.

## Delta 2026-12-10 (chore: pace prospectus ingestion and document the VPS data bootstrap)

Branch `chore/vps-data-bootstrap`, owner request after a video review of the live site: only VSCGX has a prospectus on
the VPS, so citations and exploration are mostly empty.

### Decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-415 | `scripts/ingest-prospectuses.ps1` gains `-PauseSeconds` (default 1, unchanged), `-PassThru` (one object per ticker: Ticker, Status, Pages, Sections, Warnings, Hash; without it a table for display) and `-SeedFile` (after the run, lists the ingested tickers whose hash prefix no longer matches any chunk id in the seed, or "none"). The fetch endpoint uses the `uploads` policy, a token bucket of 10 per minute per user: one-second pauses get 429 after the tenth call, so the VPS run uses `-PauseSeconds 7` | `scripts/ingest-prospectuses.test.ps1` with fakes and a synthetic seed |
| VA-D-416 | `-Tickers` also accepts one comma-separated string: `pwsh <script> -Tickers VTI,VOO` passed `VTI,VOO` as a single ticker, so the documented commands fetched nothing | Found while writing the runbook |
| VA-D-417 | `docs/runbooks/vps-deploy.md` gains "Data bootstrap after the first deploy": masked token prompt (never on the command line), the run, how to read 422, 429 and the excluded list, and seed regeneration in its own PR (VA-R-032) | |

### Risks
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-048 | Open: production has one ingested prospectus (VSCGX) of 37. Until the owner runs the bootstrap, citations link to the source and exploration is mostly empty. Funds whose PDF changed after the 2026-12-07 seed stay out of exploration until the seed is regenerated; a `422 Prospectus.*` means Vanguard served no PDF to the VPS | Owner runs the runbook step after this PR and `fix/reason-text-polish` are deployed |

### Results
- `pwsh scripts/ingest-prospectuses.test.ps1`: all 13 checks passed.
- `-WhatIf -Tickers VTI,VOO`: two POSTs listed, both through `pwsh -File` and in-process.
- Seed `prospectus-embeddings-2026-12-07.json`: 37 tickers, one hash prefix each.

### Next step
Owner: merge both PRs, let both deploy, then run the runbook step "Data bootstrap after the first deploy" and paste
the excluded list (VA-R-048).

## Delta 2026-12-10 (fix: clearer risk-distance and percentage wording in fund reasons)

Branch `fix/reason-text-polish`, owner request after a video review of the live site. Web only.

### Decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-414 | `Ranked.RiskDistance` reads "At your highest fund risk level." for 0, "1 level below your highest fund risk level." for 1 and "{n} levels below your highest fund risk level." otherwise (was "{n} level(s) below your maximum risk."). Percentages in reason texts (`share`, `target`, `expenseRatio`) are shown like the fund card, without trailing zeros (40%, 0.1%, 0.08%; were two decimals) | `core/recommendations/reason-text.ts` |

### Results
- `pnpm lint`: clean. `pnpm test`: 264 of 264 passed. `pnpm build`: succeeded. `pnpm e2e` (`-StartAspire -DevAuth`): 29 of 29 passed.

### Next step
Owner: push, open and merge the PR; check that the `deploy` job verifies the new SHA.

## Delta 2026-12-09 (fix: CVE-2026-128145 in .NET packages and the api base image)

Branch `fix/cve-2026-128145`, owner request. CI's NuGet audit failed on GHSA-jhxf-6qff-p2jg (CVE-2026-128145, High,
DoS through crafted JSON/CBOR), published 2026-12-09. Affected: `Microsoft.Bcl.Cryptography`, `System.Text.Json` and
`System.Formats.Cbor` 10.0.0–10.0.15 and the .NET runtime 10.0.0–10.0.15; fixed in 10.0.16 (.NET 10.0.16, released
2026-12-08, SDK 10.0.405).

### Decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-410 | Transitive pin `Microsoft.Bcl.Cryptography` = `$(MicrosoftNet10Version)` (10.0.16) in `Directory.Packages.props`, with a comment naming the advisory. It came in as 10.0.2 through `Microsoft.IdentityModel.Tokens` 8.19.2 in `VestAlign.Api`, `VestAlign.Api.IntegrationTests` and `VestAlign.ArchitectureTests`; all three now resolve 10.0.16 | GHSA-jhxf-6qff-p2jg |
| VA-D-411 | `System.Text.Json` and `System.Formats.Cbor` resolve as packages in no project (`project.assets.json`): they come from the shared framework, so the runtime that runs the code decides | |
| VA-D-412 | Api base image `mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra` moves from `sha256:34effe1d…` (runtime 10.0.15, affected) to `sha256:ec3eec86…` (runtime 10.0.16), tag kept beside the digest. Checked on both index digests (`DOTNET_VERSION`, `ASPNET_VERSION`) and on the built `vestalign-api:smoke` (`docker image inspect`: 10.0.16) | `VestAlign.Api.csproj` |
| VA-D-413 | `global.json` stays at 10.0.403 with `rollForward: latestFeature`: CI already installs SDK 10.0.405 (runtime 10.0.16), and FinGuard shares this machine's toolchain (VA-R-008). `docs/dev-environment.md` recommends SDK 10.0.405 or later. The owner installs it; no machine-wide install by the agent | Owner decision |

### Risks
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-046 | Closed: local tests re-run on runtime 10.0.16, all green (SDK 10.0.405 from the standalone installer; `dotnet --version` 10.0.405 in the repo; build 0 warnings; 1014 of 1014 passed). The first run of this fix was on SDK 10.0.403 with runtime 10.0.14; CI (SDK 10.0.405, runtime 10.0.16) and the new api image (runtime 10.0.16) were patched throughout | Owner installed SDK 10.0.405 on 2026-12-09 |
| VA-R-047 | Open: the VPS runs the old api image (runtime 10.0.15) until this PR is merged and the CI deploy verifies the new SHA | Merge, then check the `deploy` job receipt |

### Results
- `dotnet list VestAlign.slnx package --vulnerable --include-transitive`: no vulnerable packages in any project (JSON
  form as CI: `problems` null, 0 vulnerable).
- `dotnet format --verify-no-changes`: clean. `dotnet build -c Release`: 0 warnings, 0 errors.
- `dotnet test` (all backend): 1014 of 1014 passed (761 unit, 222 integration, 14 architecture, 17 AppHost) on runtime
  10.0.14.
- `scripts/compose-smoke.ps1`: 22 PASS, "Compose smoke passed", stack down.

### Next step
Owner: push, open and merge the PR; check that the `deploy` job verifies the new SHA (VA-R-047).

## Delta 2026-12-09 (Brief #23 execution: Phase 6 close-out)

Branch `docs/phase-6-closeout`. Docs only. Phase 6 is Done for VestAlign. V3 is closed for both apps by FinGuard's
planning (FinGuard D-510..D-513; INF delta in `marcosoria-infra`); this delta records VestAlign's own view of it.
The tag and the v1.0.0 release wait for the videos.

### Decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-402 | VestAlign runs on the VPS deployed from `main` by CI. `images.yml` run 48426010621 built, smoke-tested and pushed `9e022e0c99dec877bbf2b415140ebe81691b5877`; its `deploy` job reached Dokploy through Tailscale and `verify-release.ps1` passed 8/8 (HTTP 301, certificate, web and api version = SHA, health, alive, anonymous 401, CSP). Dokploy deploys `IMAGE_TAG=main`; rollback by full SHA (proven on FinGuard; same procedure, `docs/runbooks/vps-deploy.md`) | Run 48426010621 job log; FinGuard D-510..D-513 |
| VA-D-403 | Backups: daily dump of the `vestalign` database to R2 `ms-prod-backups` with a 7-day lock; freshness check 3/3; restore proven into `vestalign_verify` (tables present) | INF delta; FinGuard D-510..D-513. Count comparison open (VA-R-042) |
| VA-D-404 | Uptime: UptimeRobot checks `https://vestalign.marcosoria.dev/health` every 5 minutes; green on 2026-12-09 (smoke V7) | INF delta; DOWN/UP test alerts open (VA-R-043) |
| VA-D-405 | VA-AR-002 verified: FinGuard R-74 is closed, a 9.0 MB prospectus upload went through Traefik in 1.96 s; an 11 MB upload returns 413 ProblemDetails from the api (smoke V4) | FinGuard R-74; owner, 2026-12-09 |
| VA-D-406 | Manual smoke VPS V1–V8: all passed, run by the owner on 2026-12-09 against `9e022e0c…` (V1 and V5 also machine-checked by run 48426010621). V6 notes the open count comparison | `docs/testing/manual-smoke.md` |
| VA-D-407 | Contract: header note "v5, final for Phase 6"; VestAlign status "after V3". Rows 1–11 and 13–16 Met, each naming its VPS evidence (run 48426010621, smoke V2, V3, V4, V7, V8, FinGuard R-74); row 11 is Met because image properties are build-time facts and row 16 guarantees the deployed digest is the smoke-tested one. Row 12 Partly: no `docker stats` on the VPS yet, the load figures are local (Brief #21) | `docs/vps-joint-deploy-contract.md` |
| VA-D-408 | The real `TRUSTED_PROXY_CIDR` lives in Dokploy by design and is never recorded in the repository; the proof of contract row 7 is behavioural (smoke V3) | Owner decision |
| VA-D-409 | README: Phase 6 Done with the runbook link, the live-demo line, a Deployment section linking `docs/runbooks/vps-deploy.md` and the public `marcosoria-infra` repository, the Videos line commented out until the links exist. Baseline: Phase 6 Done, verified facts rechecked 2026-12-09. Release notes draft `.github/release-notes/v1.0.0.md` with `## Videos` TODO; no tag, no release | |

### Risks
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-016 | Closed. Two machines got separate rate-limit partitions behind Traefik and `web` (smoke V3, owner, 2026-12-09): the api trusts forwarded headers only through the configured path. The `TRUSTED_PROXY_CIDR` value stays in Dokploy (VA-D-408) | Supersedes the open VA-R-016 |
| VA-R-042 | Open: the restore drill compares tables only; the row-count comparison between `vestalign` and `vestalign_verify` is not done yet | Tracked in `marcosoria-infra` `docs/operating-state.md` |
| VA-R-043 | Open: UptimeRobot DOWN/UP test alerts have not been triggered, so alert delivery is unproven | Same |
| VA-R-044 | Open: credentials expire 2027-12-09 (reminder 2027-11-09) | Same |
| VA-R-045 | Open: memory on the VPS not measured (contract row 12 Partly); no `mem_limit` set | Measure with `docker stats` on the VPS |

### Results
- Machine evidence read with `gh` (read-only): run 48426010621 for `9e022e0c…`, jobs `images` and `deploy` green,
  "Compose smoke passed", `RESULT: PASS (8/8)`.
- Secret scan over the changed files (IPv4, GUIDs, token and key patterns): no match.
- Local links in the changed files resolve, except three pre-existing FinGuard links in the copied contract text
  above the line (`adr/0022…`, `adr/0023…`, `phase-6-handover.md`), which VestAlign does not edit.
- No code changed; nothing started (`-Snapshot` showed nothing running).

### Open questions
None.

### Next step
Owner: push, open and merge the PR. Then record the two videos on the VPS; a later docs PR fills `## Videos`, the
README Videos line, and creates the `v1.0.0` tag and release.

## Delta 2026-12-09 (V3 Part A3: CI deploy to the VPS)

Branch `feat/vps-deploy`. Brief `docs/briefs/brief-v3-ci-deploy-backups-monitoring.md`, Part A3, with the owner's
addendum from FinGuard's Part A2 review. Planning decisions for V3 are FinGuard's: FinGuard D-502…D-508, R-74
(V2 closed, CI deploy through Tailscale and Dokploy, `IMAGE_TAG=main` with rollback by full SHA, backups, monitoring,
the 9 MB upload measurement). `marcosoria-infra` Part A1 is merged as `d03b584`; FinGuard's deploy job as `a586cdb`
(FinGuard D-509), copied and adapted here.

### Implementation decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-401 | `images.yml` `deploy` job: `needs: images`, runs on `workflow_run` or `workflow_dispatch` with `deploy: true`, environment `production`, concurrency `ms-prod-vestalign` without cancelling. `DEPLOY_ENABLED` is read by the first step, not a job-level `if` (environment variables are not available there); the step writes "disabled", "stale commit" or "Deploying <sha>" to the summary and later steps run only when `go` is `true`. Tailscale action v4.4.0 by SHA (OAuth, `tag:ci`; ephemeral, preauthorized nodes); Dokploy `POST /api/compose.deploy` with the `x-api-key` header and `curl --fail-with-body`; `verify-release.ps1` from `marcosoria-infra` at `d03b5843d346242ad469be6ca164f3de195c7835` with `-WaitSeconds 300`, receipt in the summary | `docs/runbooks/vps-deploy.md`; contract rows 14-15; README live link, Phase 6 in progress |

### Results
- actionlint (pinned image) clean. No workflow run, no call to Tailscale, Dokploy or the VPS: the owner checks the first
  run in B4.
- No backend or frontend code changed.

## Delta 2026-12-08 (fix: dark-mode select options and methodology tables; smoke record)

The owner's manual smoke run on `main` (`318717f`) found two UI issues. Both are fixed on
`fix/ui-contrast-smoke-closeout`. The run is recorded in `docs/testing/manual-smoke.md` ("Last run"). VPS V1–V8 stay
pending for the coordinated deployment, which is driven from the FinGuard repository.

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-397 | Angular Material colors native `<option>` text with `--mat-form-field-select-option-text-color` (default `neutral10`, dark) in both themes, while the browser draws the popup from `color-scheme`. In dark mode that gave dark text on a dark popup. The fix overrides both option tokens globally with `mat.form-field-overrides` (text `on-surface`; disabled at 38 %). A global `option` rule sets the background to `surface-container`. `color-scheme` stays owned by `ThemeService`, which already sets `dark` | Fixes every native select, not only `/catalog` |
| VA-D-398 | Option contrast, measured in Chromium (`on-surface` on `surface-container`): light 14.79:1, dark 12.73:1 | WCAG AA 4.5:1 met |
| VA-D-399 | The per-question *Answer* \| *Points* tables on `/methodology` get class `answers` with `table-layout: fixed` and a 5rem *Points* column. The Points column starts at the same x in all 10 tables at 1280 px and at 360 px, in both themes, with no horizontal scroll. The other `.rules` tables keep the automatic layout | |
| VA-D-400 | No failing unit test came before the fix (testing rule): the unit-test DOM computes no CSS. A temporary Playwright check measured contrast and column x and took screenshots. It ran in the scratchpad and is not committed | Flagged to the owner before the smoke record |

## Delta 2026-12-08 (Brief #22 execution: README, architecture overview, manual smoke; Phase 5 closed)

Brief #22 executed on `docs/readme-closeout`. The README is rewritten with a container diagram. The architecture
overview and the manual smoke checklist are new. The README screenshots are regenerated. The ADRs, baseline, CI/CD,
development environment and contract status are reconciled for the joint deployment. Phase 5 is Done; VestAlign is
ready for FinGuard's V2. Code changes are limited to the screenshot spec. Tests: backend 1014 (unit 761,
integration 222, architecture 14, AppHost 17), Vitest 263, E2E 29, compose-smoke 22 of 22; counts unchanged from
Brief #21.

### Planning decisions (brief, as executed)
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-385 | The README follows FinGuard's structure. Its sections are short and link to ADRs and docs: status per phase (0 to 6), screenshots, how it works, architecture at a glance, try it, sign-in and privacy, API with rate limits, Compose and CI/CD, quality, repository map, working with AI agents, documentation | |
| VA-D-386 | Diagrams are Mermaid only, never images. The README has one container diagram. `docs/architecture/overview.md` has the containers, the layers with their architecture tests, the recommendation flow as a sequence diagram and the VPS deployment | |
| VA-D-387 | The `@screenshots` spec makes the screenshots from sample data and the development users only. Kept: questionnaire, result, catalog, instrument and recommendation, in light and dark. Added: `summary-{theme}` (the Summary with the context paragraph) and `explore-{theme}` ("Explore further" with Interest rate risk open). `recommendation-320.png` and its spec step are removed. Every image has descriptive alt text | |
| VA-D-388 | `docs/testing/manual-smoke.md` has `[auto]` and `[owner]` steps in three sections: Local (L1 to L13), Compose (C1 to C6), and VPS after FinGuard's V3 (V1 to V8). It requires that the development database ends as it was found | |

### Owner decisions (plan review)
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-389 | The test file over 10 MB is made in the scratchpad. It is never committed and is deleted at the end | |
| VA-D-390 | Where the docs and the code differ, the docs follow the code and each difference is reported. A difference that breaks a recorded decision is flagged as a possible defect, not documented as intended. No code changes | None found |
| VA-D-391 | The development database ends as it started. Every instrument is active with its real prospectus (`VHT` re-fetched with `scripts/ingest-prospectuses.ps1`, VA-R-025). The smoke users' data is deleted with `DELETE /api/v1/me`. Mermaid is validated before commit with `pnpm dlx @mermaid-js/mermaid-cli` in the scratchpad | The `VHT` fetch is the only Vanguard call of the brief (owner-approved) |

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-392 | The new screenshots capture only the `Summary` and `Explore further` regions: the spec's `capture` takes an optional locator. The recommendation screenshot stays full-page | Readable at README width |
| VA-D-393 | Reconciliation. ADR-0009: status "Accepted, amended" (it had amendments, but its status did not say so). ADR-0005: an amendment for contract v5 rows 1 to 16 (it cited v3 rows 1 to 14). Baseline: contract v5, an ADR-0010 row, `DELETE /api/v1/me` (it said `/me/data`, superseded by VA-D-369), Phase 5 Done, a Phase 6 row, verified facts rechecked against the repository. `ci-cd.md`: lists the NuGet and pnpm audits; the pre-Brief #2 note is removed. `dev-environment.md`: notes the E2E side effects and the new screenshots. Contract: the status heading names Brief #22; rows unchanged | |
| VA-D-394 | The overview names the generated Compose app network as the code does: `aspire`, subnet `10.90.0.0/24`, with the Compose project name as prefix. `dokploy-network`, `vestalign-db-net` and the Traefik labels are added on the VPS, so they appear in the deployment view only | The brief called the app network `vestalign` |
| VA-D-395 | Mermaid check: the README diagram and the four overview diagrams render with mermaid-cli 12.2.0 and the installed Chrome (no browser download); exit 0 for all five | |
| VA-D-396 | Link check with a scratchpad script: relative links and GitHub anchors; external URLs are not fetched. It covered the README, the overview, the smoke checklist, the ADR index, ADR-0005, the baseline, CI/CD, the development environment, the Compose README and the contract. 82 links resolve. 3 links to FinGuard files are broken; all are in the part of the contract copied from FinGuard, which VestAlign does not edit | Reported to the owner |

### Manual smoke results (2026-12-08)
Local (Aspire with `-DevAuth`, branch at `2c7f7f6`): 20 of 20 `[auto]` API checks PASS.
- The five golden rankings match baseline section 5.
- The Balanced recommendation has the narrative, the context paragraph, 2 citations and `Ineligible.*` reasons.
- Similar funds for VBIAX and topic InterestRate answer 200. Another user gets 404 on all four URLs.
- `If-Match` answers 428, 412, 204 and 204, and VHT ends active. `investor` gets 403.
- The synthetic upload answers 201 `Created`; the 11 MB upload answers 413.
- Methodology works anonymously.
- The 429 answer has `Retry-After: 60` and code `RateLimit.Exceeded`.
- For both users, deletion answers 204; the old assessment is then 404 and the history starts empty.
- Log scan: no answer codes, narrative sentences, excerpt text or synthetic PDF title. SQL parameter values are masked.
- L1, L6 and L13 are `[owner]` steps; the E2E suite (29 passed) covers L6.

Compose (images built with SHA `2c7f7f6…`):
- compose-smoke: 22 of 22 PASS.
- `/version.json`, `/api/v1/version` and both revision labels equal the SHA.
- `/alive` through `web` answers 200.
- Only `web` publishes a host port, and only through `compose.local.yml`.
- 23 of 23 api log lines are JSON, including the migration and startup lines.
- C6 is an `[owner]` step.

### Risk triage
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-002, 003, 006, 010, 011, 013, 014, 015, 016, 017, 020, 021, 023, 025, 026, 027, 028, 030, 032, 034, 035, 036, 037, 039, 040 | Kept as recorded | |
| VA-R-041 | New: in Compose, the api logs a Data Protection warning at startup. Its keys are stored in a container directory and are not persisted | Observation only. Bearer token validation does not use Data Protection. Decide in V2: silence the warning or mount a key directory |

### Status for FinGuard
`.git/vestalign-status-for-finguard.md` (untracked) is now the "ready for V2" message. It contains:
- rows 1 to 16;
- the GHCR digests of Brief #21's run 48147819820 (`1a4ef1c`) and of the latest `main` run 48149163474 (`edb4c1a`),
  whose full-SHA and `main` tags have the same digest;
- the JSON logs and the memory tables;
- what VestAlign waits for: `TRUSTED_PROXY_CIDR` in V2, and the owner's Entra redirect URI registration for
  `https://vestalign.marcosoria.dev` before V3.

### Deviations from the brief
- One call to Vanguard: the owner required the `VHT` re-fetch (VA-D-391). The brief's environment rule said no calls.
- The `/alive` and host-port Compose checks ran in a second, short stack, because compose-smoke does not check them.
- The README status table and the baseline roadmap add a Phase 6 row.

### Open questions
None.

### Next step
Owner: push `docs/readme-closeout`, open the PR and merge. Then send `.git/vestalign-status-for-finguard.md` to the
FinGuard planning project for V2.

## Delta 2026-12-08 (Brief #21 execution: readiness hardening; Phase 5 started)

Brief #21 executed on `feat/readiness-hardening`. Outside Development the api writes JSON lines to stdout; a signed-in
user can delete all their data from a "Your data" page (`DELETE /api/v1/me`); tests guard the public surface, the
Production endpoints and the log contents; CI audits NuGet and pnpm dependencies; the api's memory was measured in
Compose under two request mixes. Owner approved the plan with four adjustments (VA-D-376 to VA-D-379). Tests: backend
1014 (19 new), frontend 263 (16 new), E2E 29 twice (2 new), compose-smoke passed locally.

### Planning decisions (brief, as executed)
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-367 | **JSON logs**: `ConfigureConsoleLogging` in ServiceDefaults adds `AddJsonConsole` outside Development (UTC, `yyyy-MM-ddTHH:mm:ss.fffZ`, scopes on, not indented); Development keeps the simple console. No Compose variable, no logging library. Message templates and logging rules unchanged | Serilog rejected |
| VA-D-368 | nginx access logs stay plain text; JSON for nginx only if FinGuard asks in V3 | |
| VA-D-369 | **Delete my data**: `DELETE /api/v1/me` → `DeleteCurrentUserCommand`; 204, also when nothing is left or the user was never provisioned. The Entra account is not touched; `POST /api/v1/me` afterwards provisions a fresh user with an empty history | Soft delete and deleting the Entra account rejected |
| VA-D-370 | "Your data" page at `/account/data` (header link "Your data"), English copy exactly as the brief; a dialog whose **Delete permanently** stays `aria-disabled` until `DELETE` is typed (trimmed, case-sensitive); on success "Your data has been deleted." shows for 2.5 s, then the SPA signs out. The stored-data sentence matches the `users` table (issuer, subject, `created_at`): no change | Dialog title "Delete your data?" added (the brief had none; a dialog needs an accessible name) |
| VA-D-371 | **Public surface test**: `PublicSurfaceTests` enumerates every `RouteEndpoint`. Anonymous everywhere: `/health`, `/alive`, `/api/v1/meta`, `/api/v1/methodology`, `/api/v1/version`. Anonymous in Development only: `/dev/token`, `/openapi/{documentName}.json`, `/scalar/{documentName?}` and Scalar's three asset routes. Every `/api/v1/admin/` endpoint carries `Catalog.Admin`; everything else falls back to the signed-in policy (`DenyAnonymousAuthorizationRequirement` asserted). Shown failing with a temporary `/api/v1/temporary-open` (not committed) | Review by hand rejected |
| VA-D-372 | **Production surface**: with its own configuration (`VestAlignApiFactory(docsEnabled: null)`, new) Production maps exactly the anonymous-everywhere set; `/scalar`, `/scalar/v1`, `/openapi/v1.json` and `POST /dev/token` are 404. No stack traces: the existing `ProblemDetailsTests.UnhandledException_AnyEnvironment_Returns500WithoutExceptionText` (Production case) covers it | |
| VA-D-373 | **Dependency audit** in CI: backend `dotnet list package --vulnerable --include-transitive --format json`, failing on any `problems` or any package with `vulnerabilities` (the command exits 0 either way; the jq filter was checked against a clean and a synthetic vulnerable file); frontend `pnpm audit --audit-level high`. Findings today: none in either | |
| VA-D-374 | **Memory**: `scripts/compose-load.ps1` (sibling of compose-smoke, no tool dependency) starts the stack with the smoke images, runs a paced mix through web, samples `docker stats` every 2 s, idles 60 s; one fresh stack per run; always `down`. No `mem_limit` change (V1/V2 decide). Figures below and in contract row 12 | |
| VA-D-375 | **Status file** `.git/vestalign-status-for-finguard.md` (untracked by construction): rows 1–16, the `images.yml` digest confirmation, JSON logs, memory, "waiting for V2: `TRUSTED_PROXY_CIDR`" | |

### Owner decisions (plan review)
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-376 | Before relying on cascades, every foreign key to `users` was listed: only `assessments.owner_id` and `recommendations.owner_id`, both `ON DELETE CASCADE` (plus `recommendations.assessment_id` CASCADE). No admin or audit column references a user (catalog and prospectus rows store no actor). A test (`Schema_EveryForeignKeyToUsers_CascadesOnDelete`) reads `pg_constraint` and fails if a new foreign key to `users` appears or one does not cascade | |
| VA-D-377 | `DELETE /api/v1/me` uses the `assessments` rate-limit policy | |
| VA-D-378 | Measurement-only overlay `deploy/compose/compose.measure.yml` (documented in `deploy/compose/README.md`, never published): the same api image in Development (`/dev/token`, Entra authority blanked), limits raised to 100000/min, api port on `127.0.0.1:18081`. The authenticated figures come from it; the anonymous Production-mode mix is the second, smaller table | |
| VA-D-379 | The capturing-logger privacy test runs with the Production levels (`appsettings.json`: Default Information, `Microsoft.AspNetCore` Warning) and asserts no record below Information, no answer code, no response sentence (40+ characters: narrative, reasons, excerpts), no `Score`/`Answer` state key and no request line (`/api/v1/` or a query value) at Information or above. Shown failing with `Microsoft.AspNetCore` at Information (12 of 61 records) | |

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-380 | Deletion is one `ExecuteDeleteAsync` on `users` by the token's issuer and subject, outside the unit of work like `AddIfAbsentAsync`: one statement, atomic with the cascades, and two concurrent calls both succeed (a tracked `Remove` would make the second a concurrency exception) | Same pattern as VA-R-014 |
| VA-D-381 | The first compose-smoke with JSON logs failed: two plain-text lines (`Cannot load library libgssapi_krb5.so.2`) from the runtime's native GSSAPI shim, triggered by Npgsql's default GSS encryption probe in the chiseled image. `AddInfrastructure` now sets `GssEncryptionMode=Disable` on the connection string (no Kerberos locally or on the shared server); the smoke then saw 25 of 25 lines as JSON | Extra commit `fix: disable Npgsql GSS encryption so every api log line is JSON` |
| VA-D-382 | The load script's workers use one keep-alive `HttpClient` each and pause 250 ms per mix iteration (`-PauseMs`). Unpaced, `Invoke-WebRequest` exhausted the host's ports (client errors) and then nginx exhausted the web container's source ports (`connect() ... (99: Address not available)`, 502) at about 1,000 requests/s | VA-R-040 |
| VA-D-383 | VA-R-029 fixed: catalog rows pass `{ catalogUrl: router.url }` as navigation state; the detail page's "Back to the catalog" follows it when it matches `^/catalog(\?|$)`, otherwise `/catalog` (unit tests incl. a foreign URL; E2E with a filtered list) | Extra commits for the fix and its E2E |
| VA-D-384 | The ServiceDefaults formatter test lives in `VestAlign.Api.IntegrationTests` (`ConsoleLoggingTests`, no database): no unit test project references ServiceDefaults | Brief listed it as a unit test |

### Memory (Compose, `docker stats`, 2026-12-08)
Authenticated mix, Development mode with raised limits (`compose.measure.yml`), 4 workers, 3 min, about 88 requests/s:

| Run | Requests | Baseline MiB | Peak MiB | End of load MiB | Settled MiB (60 s) | Status codes |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | 15,840 | 102.7 | 184.6 | 144.2 | 144.4 | 200 ×10,560, 201 ×5,280 |
| 2 | 15,864 | 101.9 | 182.2 | 133.3 | 132.3 | 200 ×10,576, 201 ×5,288 |
| 3 | 15,768 | 117.3 | 200.0 | 142.8 | 141.7 | 200 ×10,512, 201 ×5,256 |

Anonymous mix, Production with default limits, 4 workers, 2 min, about 105 requests/s:

| Run | Requests | Baseline MiB | Peak MiB | End of load MiB | Settled MiB (60 s) | Status codes |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | 12,684 | 101.3 | 141.5 | 114.2 | 113.8 | 200 ×3,648, 401 ×16, 429 ×9,020 |
| 2 | 12,656 | 102.8 | 142.4 | 113.0 | 112.4 | 200 ×3,640, 401 ×16, 429 ×9,000 |
| 3 | 12,824 | 101.4 | 141.4 | 111.8 | 111.3 | 200 ×3,688, 401 ×16, 429 ×9,120 |

The api now settles at about 100 MiB after startup (58 MiB on 2026-12-06, before the catalog, embeddings and context
catalog were loaded) and stayed under 200 MiB at peak, well inside the ~512 MB budget of row 12.

### Risk triage
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-005 | Closed: VA-AR-001 accepted (FinGuard D-469, contract v4) | |
| VA-R-008 | Closed: both repositories stay on Aspire 17.0.0; a later move is coordinated by FinGuard (`dependabot.yml` comment updated) | Overtaken by FinGuard's V1 on 17.0.0 |
| VA-R-012 | Closed: Playwright runs the E2E suite since Brief #10 | |
| VA-R-018 | Closed: the first `images.yml` run succeeded (VA-R-033) | |
| VA-R-029 | Closed: the back link restores the list state (VA-D-383) | |
| VA-R-038 | Closed: enforced by `ProductionLoggingPrivacyTests` (VA-D-379) | |
| VA-R-010 | Open: `/health` with the database down answers after the Npgsql connect timeout (15 s) | V2: FinGuard may add `Timeout=5` to the connection string |
| VA-R-016 | Open: the api trusts forwarded headers from the whole Compose subnet | V2 networking (`TRUSTED_PROXY_CIDR`, proxy on web only) |
| VA-R-002, 003, 006, 011, 013, 014, 015, 017, 020, 021, 023, 025, 026, 027, 028, 030, 032, 034, 035, 036, 037 | Kept as recorded (accepted, or waiting for their trigger) | |
| VA-R-039 | New: the E2E deletes the development `investor`'s data (`your-data.e2e.ts`), so a local history built by hand under that user is gone after an E2E run | Accepted: every E2E test creates what it needs |
| VA-R-040 | New: the entry container opens one upstream connection per request (`proxy_pass $vestalign_api`, no keepalive); above about 1,000 requests/s it runs out of source ports and answers 502 | Far above the rate limits and the VPS traffic; revisit with an `upstream` block and `keepalive` if the shared proxy ever sends that much |

### Status for FinGuard
Written to `.git/vestalign-status-for-finguard.md` (untracked): rows 1–16, the latest `images.yml` run on `main`
(`a0fed9c`, run 48127060868: full-SHA and `main` tags on the same digest for both images), JSON logs done, the memory
tables, and "waiting for V2: `TRUSTED_PROXY_CIDR`".

### Deviations from the brief
- Extra commits: the GSS fix (VA-D-381), the VA-R-029 fix and its E2E (VA-D-383), the README status line.
- Load is paced (VA-D-382); the authenticated mix runs in Compose through the owner's overlay instead of local Aspire.
- No stack-trace test was added: the existing Production case covers it (VA-D-372).
- Contract rows 14 and 16 also changed: the first live `images.yml` run is confirmed (both tags on one digest).

### Open questions
None.

### Next step
Owner: push `feat/readiness-hardening`, open the PR, merge, send `.git/vestalign-status-for-finguard.md` to the FinGuard
planning project. Then Brief #22 (README and documentation close-out).

## Delta 2026-12-08 (Brief #20 execution: precomputed context paragraph; Phase 4 closed)

Brief #20 executed on `feat/precomputed-context`. Every recommendation's narrative carries one optional context
paragraph, written offline by a local model, validated, reviewed and partly edited by the author, embedded in the Api as
`Narrative/context-catalog.json` and shown under the Summary with its label. The Api never runs a model (ADR-0010).
Owner decisions during execution changed the key (20 → 5), the prompt (v1 → v4) and the model (phi4-mini →
qwen2.5:7b). Tests: backend 995 (90 new), frontend 247 (2 new), E2E 27 twice, compose-smoke passed locally.

### Planning decisions (brief, as executed)
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-347 | **Catalog only**: a versioned JSON catalog embedded in the Api; no runtime model path in any environment. New ADR-0010 supersedes the runtime `IContextNarrator` of baseline section 6; ADR-0002 amended | A runtime provider for local runs rejected |
| VA-D-348 | Catalog shape `version`, `promptVersion`, `model`, `modelDigest`, `generatedOn`, `reviewedOn`, `entries` (`assetClass`, `text`). Loading never throws: a missing or unreadable file gives an empty catalog, an invalid or repeated entry is dropped and counted, a missing key gives `context: null` | `entries` lost `profile` with VA-D-361 |
| VA-D-349 | The context is read from the current catalog on every read, not frozen in the recommendation snapshot; the response carries the catalog version | Storing a catalog version per recommendation rejected |
| VA-D-350 | `narrative.context` is `null` or `{ text, model, catalogVersion, reviewedOn }` (`NarrativeContext`); OpenAPI follows | A bare string rejected |
| VA-D-351 | Startup log `Context catalog: version {v}, {n} entries, {d} dropped, reviewed {date}` (never the text) from a hosted service; `compose-smoke.ps1` requires `5 entries, 0 dropped` and a review date | |
| VA-D-352 | Generator `tools/VestAlign.ContextCatalogTool`: development only, Aspire resource `context-catalog-tool` with explicit start under `-WithAi`, `IChatClient` over OllamaSharp, model checked by digest, reuses the Api's `ContextPrompt` and `ContextParagraphValidator` (validator over the embedded manifest via `EmbeddedContextCatalog.CreateValidator()`), writes a draft with `reviewedOn: null`, prints keys, attempts and rule codes only. CI compiles it, never runs it; architecture tests keep model packages and both tools out of the Api | Calling a hosted API rejected |
| VA-D-353 | Review gate: a unit test over the embedded catalog requires `reviewedOn`, the current `ContextPrompt.Version`, a 64-hex `modelDigest`, every key present and nothing dropped | |

### Owner decisions (plan review)
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-354 | The catalog file lives in Infrastructure (`src/backend/VestAlign.Infrastructure/Narrative/context-catalog.json`, logical name `VestAlign.Context.context-catalog.json`, embedded only when present); key, prompt, validator, catalog model and reader live in Application. The loaded `ContextCatalog` is a singleton passed to the pure `TemplateNarrator`; no separate loader interface was needed | The brief's table row ("application layer") was wrong; task 3 was right |
| VA-D-355 | The review-gate tests (and the one real-catalog integration test) stay red from the loader commit until the review commit; the squash is green | Nothing is pushed in between |
| VA-D-356 | One `-WithAi` switch starts both models and both tools; each model is pulled once into `vestalign-ollama-data` | A second switch rejected |
| VA-D-357 | Validator matching: fund names as full names, case-insensitive (never single words such as "total" or "index"); tickers as whole words, case-sensitive; the word `Vanguard` rejected. Names and tickers come from the newest embedded instrument manifest | Tests include "total" and "index" passing |
| VA-D-358 | The #19 golden narratives and the narrator unit tests use a fixed `TestContextCatalog`; exactly one integration test (`CreateAndGet_Balanced_ReturnTheSameNarrativeWithTheReviewedContext`) and the E2E read the embedded catalog, and never assert its text | Editing a paragraph never breaks a golden test |
| VA-D-359 | A draft or an older prompt version serves nothing (`context: null`), so the "reviewed" label never shows on unreviewed text; both copies of a repeated key are dropped; profile words are matched case-insensitively | The agent's three choices, approved |

### Owner decisions (generation and review)
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-360 | Prompt v2: one of four fixed profile descriptions instead of the profile name; retries differ (temperature 0.2, 0.5, 0.8 and one fixed note per broken rule code, never the rejected text) | Prompt v1: phi4-mini repeated the profile name in 59 of 60 attempts, all 20 keys failed |
| VA-D-361 | **Key 20 → 5**: the asset class of the primary pick or `None`; the profile is never part of the key or the prompt and stays in the template. Prompt v3 gives one fixed, factual description per key, true for this catalog, and asks for general education (behaviour over time, main trade-off, why the horizon matters) | Supersedes the brief's key row: profile × asset class produced suitability claims by a model (ADR-0002) and keys that cannot occur. The 20-key draft was rejected and never reviewed |
| VA-D-362 | Validator (prompt v3): advice words add `suitable`, `suitability`, `appropriate`, `ideal`, `aligns`; profile words match by stem (`conservativ`, `moderat`, `aggressiv`, so "moderately" is rejected), `balanced` stays a whole word ("balance" passes), `risk level` kept | |
| VA-D-363 | **Model: `qwen2.5:7b`** (Apache-2.0, 4,683,073,952 bytes, digest `845dbda0ea48ed749caafd9e6037047aa19acfcfd82e704d7ca97d631a0b697e`) writes the whole catalog; `phi4-mini:3.8b` (MIT, digest `78fad5d182a7c33065e153a5f8ba210754207ba9d91973f57dffa7f487363753`) removed from the tool, the AppHost and the volume. No mixed catalog, no per-entry model, no rerun-only option, no fallback switch. Docker Desktop memory checked first: 15.46 GiB | phi4-mini failed `MultiAsset` on prompt v3 (`AdviceWord`; `ProfileWord`; `ProfileWord AdviceWord`) |
| VA-D-364 | Prompt v4: "Describe the fund type only; never mention investors, people, or who it suits." New rule `Context.AudienceWord` (`investor`, `investors`, whole words); advice words add `attractive`, `prefer`, `prefers`, `preferred`. Nothing in the prompt mentions inflation (a test guards it); facts are the author's review | |
| VA-D-365 | Review of catalog version 2 (qwen2.5:7b, prompt v4) on 2026-12-08, `reviewedOn: 2026-12-08`: **Cash** and **None** replaced fully by the author's text (inflation erodes value most over long periods; short-term bond prices can dip when rates rise); **MultiAsset** opening edited ("These funds combine stock funds", dropping "aim for a balance"); **FixedIncome** holdings phrase ("government bonds, corporate bonds or both") and last sentence (rates and the horizon) edited; **Equity** unchanged. Every paragraph passes the validator; model and digest unchanged | |
| VA-D-366 | The author may edit a paragraph during review if it still passes the validator (runbook `docs/runbooks/context-catalog.md`). The SPA label reads "Context written offline by an AI model ({model}) and reviewed, and where needed edited, by the author. It contains no figures, fund names or advice; everything above comes from fixed rules." | Supersedes the brief's label row |

### Generation report
| Run | Model, prompt | Result |
| --- | --- | --- |
| 1 | phi4-mini:3.8b, v1 (20 keys) | 0 of 20; 59 of 60 attempts `ProfileWord`, some also `AdviceWord`, one `SentenceCount`; no draft committed |
| 2 | phi4-mini:3.8b, v2 (20 keys) | 20 of 20 (16 on attempt 1, 4 on attempt 2 after `ProfileWord`); committed as draft, rejected in review (VA-D-361) |
| 3 | phi4-mini:3.8b, v3 (5 keys) | 4 of 5; `MultiAsset` failed all three attempts; draft discarded |
| 4 | qwen2.5:7b, v4 (5 keys) | 5 of 5: Cash attempt 3 (`Digit`; `AdviceWord`), FixedIncome attempt 2 (`AdviceWord AudienceWord`), MultiAsset attempt 2 (`ProfileWord`), Equity and None attempt 1; reviewed and edited (VA-D-365) |

### FinGuard ADR-0023
Adopted: catalog embedded and loaded once, never throwing; invalid and repeated entries dropped and counted; validator
and prompt version enforced at build time; generator reuses the runtime prompt and validator, retries up to three times
and writes a draft with `reviewedOn: null`; CI compiles it, never runs it; startup log line checked by compose-smoke;
the label says the text is precomputed by a model. Left out: the provider switch and the "exactly one provider" rule (no
runtime model path exists), stored provenance columns and outcome metrics (nothing is stored per recommendation),
serving drafts with a draft label (D-477), an OpenAI-compatible HTTP endpoint and `-KeepExisting` (the tool runs one
pinned Ollama model through Aspire and always writes all keys).

### Deviations from the brief
- Key, prompt input, model and label changed by the owner (VA-D-360 to VA-D-366).
- The commit plan gained `fix: pin the full phi4-mini manifest digest` (the first pin had 63 characters), two prompt
  commits (v2, v3), the model switch with prompt v4, the label commit and `test: match the context label anywhere in
  its paragraph` (Angular collapses the template's whitespace to a leading space).

## Delta 2026-12-08 (Brief #19 execution: template narrator; Phase 4 started)

Brief #19 executed on `feat/template-narrator`. Every recommendation response carries `narrative`
(`{ templateVersion, paragraphs, context: null }`): a profile paragraph and a match paragraph written by
`TemplateNarrator` from the assessment's stored profile and the recommendation snapshot with `NarrativeTemplates.V1`.
The recommendation page shows them as "Summary" above the primary pick. Owner approved the plan with three wording
changes and three notes (VA-D-333 to VA-D-338). Tests: backend 905 (25 new), frontend 245 (2 new), E2E 27 twice.

### Planning decisions (brief)
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-327 | `TemplateNarrator` lives in Application (`Features/Recommendations/Narrative/`), pure: (assessment profile, recommendation snapshot, template version) → narrative. No I/O, no clock, invariant culture | Domain (no sentences there) and SPA composition (two narratives once #20 lands) rejected |
| VA-D-328 | Rendered on read, never stored as text. The recommendation stores `narrative_template_version` (not null; existing rows migrated to 1). Templates are versioned in code like policies (`NarrativeTemplates.V1`); old versions stay, so an old recommendation reads the same forever | Storing the text rejected (duplication, migrations on wording fixes) |
| VA-D-329 | Content: a profile paragraph and a match paragraph with the brief's wording; the per-fund reasons stay in the SPA's lists | A narrative restating all reasons rejected |
| VA-D-330 | `RecommendationResponse.narrative` is `{ templateVersion, paragraphs: string[], context: null }`; `context` stays null until Brief #20. The response's `disclaimer` is shown with the narrative and not repeated in `paragraphs` | ADR-0002 amendment |
| VA-D-331 | Profile names and horizon band labels in the narrative are identical to the SPA's (`LEVEL_NAME`: Conservative, Moderate, Balanced, Aggressive growth; `HORIZON_BAND_LABEL`: Less than 1 year, 1 to 2 years, 3 to 5 years, 6 to 10 years, 11 to 20 years, More than 20 years) | Different wording per layer rejected |
| VA-D-332 | Numbers with the invariant culture (`40%`, never `40,0 %`); dates `yyyy-MM-dd` | Culture-dependent formatting rejected |

### Owner decisions (plan review)
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-333 | Inside sentence 1 the horizon label's first letter is lower-cased ("for a horizon of less than 1 year"); the label table stays identical to the SPA's, checked by a test that reads both SPA tables from `reason-text.ts` | Deviation from the brief's literal `{HorizonBandLabel}` |
| VA-D-334 | Without a primary pick the shortlist sentence is "The shortlist has {n} fund / {n} funds to compare; each one shows why it was listed."; with one it stays "The shortlist adds {n} more fund / funds to compare; …". Four strings, no "(s)" | "adds … more" read wrong after "there is no primary pick" (golden case Conservative 1–2 years) |
| VA-D-335 | Shares are formatted `0.##` with the invariant culture. Checked: `TargetEquityShare` (`EquityShare.Percent`, 0–100) and `EquitySharePercent` are stored in percent, not as fractions, so no scaling; the Balanced golden case reads "60%" | |
| VA-D-336 | One place builds the narrative input, from the assessment's domain `ProfileSnapshot`: the narrator takes `ProfileSnapshot` directly, so the planned `NarrativeProfile` record was not needed. Create reads its response back through `IRecommendationReadService`, so POST and GET render through the same code (one extra query on create); a unit and an integration test compare the two | `AssessmentResponse` as input rejected |
| VA-D-337 | A code or level without a phrase in the template throws (`InvalidOperationException`): a programming fault, guarded by the exhaustiveness tests (shown failing when a cap phrase is removed) | |
| VA-D-338 | The read service loads recommendation and assessment profile in one query: a join on `assessment_id` filtered by the current user's `owner_id` on both rows (both profiles are EF complex properties, so the projection works) | Two queries were the accepted fallback; not needed |

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-339 | Migration `AddNarrativeTemplateVersion` adds the column with default 1 for existing rows, then drops the default: new rows always write the version, the model has no default. Integration test: create a recommendation, migrate down to `AddEmbeddings` (column gone) and up again; the GET body is byte-identical, `details` unchanged (hash), version 1, no column default | |
| VA-D-340 | `Recommendation.Evaluate` takes the narrative template version (the domain does not know the templates); the create handler passes `NarrativeTemplates.Current.Version`. `WithCitations` keeps it | |
| VA-D-341 | Exhaustiveness covers every `ProfileLevel`, `HorizonBand`, `BindingAxis`, every `CapReasonCodes` constant and policy cap, every `NoticeCodes` constant, and every stored `Notice.*` recommendation code. `Notice.CitationsUnavailable` is excluded: it is added to the response on read and never reaches the narrator | |
| VA-D-342 | A shortlist of one fund ends "…; it shows why it was listed." ("The shortlist adds 1 more fund to compare; it shows why it was listed." / "The shortlist has 1 fund to compare; it shows why it was listed."); the plural forms keep "…; each one shows why it was listed." Changed inside v1 at owner review: v1 was never on `main` or deployed, and versioning protects published wording only. Golden cases: Conservative, less than 1 year (no primary) and a synthetic primary plus one shortlisted fund | Brief's "each one" for one fund rejected |
| VA-D-343 | The no-eligible-fund golden case uses one risk-5 fund (0 of 1 eligible): every profile has eligible funds in the seed. The culture test runs `es-PE`, `en-US` and `de-DE` with a 62.5% share ("62.5%") | |
| VA-D-344 | Application unit tests link the Domain tests' `TestAnswers` and `TestSnapshots` and the shipped seed (as the golden ranking cases use them); golden narratives start from persona answers, so the assessment facts are real scorer output | |
| VA-D-345 | SPA: `Narrative` type in `core/api/recommendations-api.ts`; a "Summary" section (`aria-labelledby`, a region) after the notices and above the primary pick, paragraphs bound with interpolation only; the context paragraph renders only when not null. No new CSS and no new colour pairs, so both themes use the existing text tokens | |
| VA-D-346 | No OpenAPI snapshot exists in the repo; `ApiDocsTests` asserts the `narrative` property of `RecommendationResponse` and the `NarrativeResponse` schema instead | Same as VA-D-323 |

### Risks and flags
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-037 | The label check parses the SPA's `reason-text.ts` with a regex: a reformat of those tables (for example double quotes) fails the test until the regex follows | Fails closed |
| VA-R-038 | The narrative text is a user's profile in plain English: it is never logged (the create log line keeps ids and counts only) | AGENTS.md logging rule |

### Open questions
None.

### Next step
Owner: push `feat/template-narrator`, open the PR, merge. Then Brief #20 (optional context narrator).

## Delta 2026-12-08 (Brief #18 execution: similar funds and risk-topic exploration; Phase 3b closed)

Brief #18 executed on `feat/semantic-exploration`. Below a recommendation, "Explore further" shows the eligible funds
whose summary prospectus reads most like a recommended fund, and the funds that discuss a chosen risk topic most
closely, each with an excerpt of its best-matching chunk. Everything comes from the vectors imported in Brief #17
through exact pgvector queries over the usable chunks; nothing changes the profile, eligibility, ranking or the stored
recommendation. Owner approved the plan with four adjustments (VA-D-318 to VA-D-320, VA-R-035). Tests: backend 880
(28 new), frontend 243 (8 new), E2E 27 twice. Phase 3b is done.

### Planning decisions (brief)
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-308 | Both features are recommendation-scoped: candidates are the funds eligible in the stored snapshot and active now; "similar" starts only from the primary pick or a shortlisted fund | Catalog-wide exploration rejected (later, if wanted) |
| VA-D-309 | Similarity of funds: cosine distance between per-fund centroids (pgvector `avg` of the usable chunk vectors), ascending, ties by ticker (ordinal), top 3, the source fund excluded. Catalog-wide on the dev seed the centroid top 3 differs from the #17 average-pairwise sanity check for all three: VOO centroid VTI, VIG, VUG (pairwise VIG, VYM, VUG); BND centroid BSV, VCIT, VGSH (pairwise VBIAX, VGSH, VGLT); VWINX centroid VWELX, VSCGX, VASIX (pairwise VBIAX, VWELX, VSMGX). Pairwise reproduces VA-D-293 | Average pairwise rejected (O(n²)) |
| VA-D-310 | Topic search: cosine distance between the topic vector and each usable candidate chunk; a fund ranks by its closest chunk; top 5, ties by ticker | Free-text search is Phase 6 |
| VA-D-311 | Exactness: results are complete and exact with the filters. Distances are computed over a materialized CTE of the given chunk ids, never in an `ORDER BY embedding <=> …` on the table, so the HNSW index is not used and no iterative scan is needed (about 440 rows). Oracle integration tests compare the SQL with a brute-force C# computation on synthetic vectors, ties included | Approximate search with filters rejected |
| VA-D-312 | Evidence: each result carries its best-matching chunk (for "similar": the candidate chunk closest to the source centroid), the section and an excerpt rebuilt from the stored section with `ChunkingPolicies.V1` and cut with the citation rules (500 characters, sentence keep 200, "…"), plus `Citation.Attribution` | The seed has no text |
| VA-D-313 | Responses expose the rank only, never distances or scores; tested in the API (no `distance`/`score` in the JSON) and the SPA | ADR-0002 spirit |
| VA-D-314 | A candidate without usable chunks is left out and counted in `excludedWithoutCurrentEmbeddings`; the UI shows "{n} eligible fund(s) were left out because their prospectus analysis is not current." only when n > 0 | VA-R-031 applied |
| VA-D-315 | Results are computed on request and never stored; responses carry `model`, `chunkingPolicyVersion`, `riskTopicsVersion`, `attribution`, `disclaimer`; `Cache-Control: private, no-store`; `reads` rate-limit policy | |
| VA-D-316 | The usable-chunk set (ids, ticker, section and rebuilt text, plus the stored model) is one HybridCache entry with tag `usable-chunks` and a 15-minute absolute expiry, local and distributed (owner); invalidated after an ingestion or upload that creates or reinstates a current document and after a seed import that replaces the vectors. Query results are not cached | Per-request cache rejected |
| VA-D-317 | The Api returns topic codes; the SPA owns the labels, equal to the `RiskTopics.V1` labels. `StockMarketDeclines` is "Stock market risk" (V1), not the brief's "Stock market declines" (owner confirmed) | Labels from the API rejected |

### Owner decisions (plan review)
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-318 | When the source fund itself has no usable chunks, "similar" answers 200 with `sourceHasCurrentEmbeddings: false` and no items (true otherwise); the UI says "The prospectus analysis for {ticker} is not current, so similar funds can't be shown." instead of the empty text. Tested in the API and the SPA | |
| VA-D-319 | Ingestion saves a new (`Created`) or reinstated (`Reinstated`) current document in the handler (`IUnitOfWork.SaveChangesAsync`), then invalidates the usable-chunk cache; `Unchanged` invalidates nothing. The unit-of-work behavior's later save is a no-op. Same order as `InstrumentStateChange` | Unit test checks save before invalidate |
| VA-D-320 | A source fund deactivated after the recommendation still works for "similar" (it is in the snapshot); its name then comes from the snapshot, otherwise from the active catalog. Result items are always active, so their names come from the catalog | Unit and integration test |

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-321 | Endpoints: `GET /api/v1/risk-topics` (`{ version, codes }`), `GET …/recommendation/similar/{ticker}`, `GET …/recommendation/topics/{code}`, tag `Exploration`. A missing or foreign recommendation is checked first (`Recommendation.NotFound`, 404), then `Exploration.InstrumentNotRecommended` (404) or `RiskTopic.NotFound` (404). Tickers and codes match exactly (ordinal): `voo` is 404 | AGENTS.md error codes |
| VA-D-322 | The similar response also carries `source` (`ticker`, `name`, `role`) so the UI and VA-D-320 have the name | Addition to the brief's shape |
| VA-D-323 | Application: ports `IUsableChunkCache` and `IExplorationQueries` in `Features/Exploration` (no Pgvector types); `ExplorationScope` filters candidates, maps roles from the snapshot, assigns ranks 1..n in query order and builds excerpts. Infrastructure: `HybridUsableChunkCache` (rebuild with `Chunker`, filter with `UsableChunks.Ids`) and `ExplorationQueries` (raw SQL through `Database.SqlQuery`). No OpenAPI snapshot exists, so none was updated | Architecture tests unchanged and green |
| VA-D-324 | Integration test databases close idle pooled connections after 2 seconds (`TestDatabase`): every test database has its own pool, and the ten new tests pushed the shared container past `max_connections` ("53300: too many clients") | Test-only |
| VA-D-325 | SPA: `core/api/exploration-api.ts`, labels and texts in `core/exploration/exploration-text.ts`, `ExploreFurther` (note, topic chips as `aria-pressed` buttons, one result panel), `SimilarFunds` (disclosure button with `aria-expanded`/`aria-controls`, loads once on first open, focus stays on the button) projected into the primary and shortlist cards, shared `ExplorationResults` (Api order, role badges, plain-text excerpts). The badge reuses `--va-note-bg`/`--va-note-fg`, an existing pair: no new colour pairs, no new contrast ratios | |
| VA-D-326 | The methodology page gets a short "Exploring further" paragraph under "How funds are matched"; it went into the docs commit with the baseline, as the brief's task 6 lists it there | |

### Real seed (dev database, ids only)
| Query | Result |
| --- | --- |
| Similar VOO (Balanced 6–10, shortlist) | VTI, VIG, VUG |
| Similar VOO (AggressiveGrowth GT20, shortlist) | VTI, VIG, VUG (1 eligible fund excluded: no current analysis) |
| Similar BND (Moderate 3–5, shortlist) | BSV, VCIT, VGSH |
| Similar VWINX (Moderate 3–5, shortlist) | VSCGX, VASIX, VTHRX |
| InterestRate, Balanced | BND, BNDX, BSV, VBIAX, VCIT |
| Currency, Balanced | BNDX, VTINX, VASIX, VSCGX, VASGX |
| InterestRate, AggressiveGrowth | VFIFX, VTTSX, BND, BNDX, BSV (1 excluded) |
| Currency, AggressiveGrowth | VWO, VXUS, VFIFX, VTTSX, BNDX (1 excluded) |

### Risks and flags
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-031 | Closed: every semantic result is filtered with `UsableChunks` (hash prefix and fingerprint) through the usable-chunk set | Brief #18 |
| VA-R-032 | The seed did not change in Brief #18, so it was not regenerated | Stays open for the next regeneration |
| VA-R-033 | Closed: the first real `images.yml` run after #17a succeeded (owner, 2026-12-08) | |
| VA-R-035 | A read that started before an ingestion committed can store the old usable-chunk set after the invalidation. Worst case: 15 minutes of stale exploration results after an ingestion (the absolute expiry). Never affects profiles, eligibility, ranking or stored recommendations | Owner accepted |
| VA-R-036 | `model` in the responses is read from the stored chunk rows; it is right because every seed import replaces all rows with one model | Revisit if vectors of two models ever coexist |

### Open questions
None.

### Next step
Owner: push `feat/semantic-exploration`, open the PR, merge. Then Phase 4, Brief #19 (template narrator).

## Delta 2026-12-08 (Brief #17a execution: release version, build once with smoke before publish, joint contract v5)

Brief #17a executed on `feat/release-verification`, inserted before Phase 3b's Brief #18 so FinGuard can start the
joint V1. Both images carry the full commit SHA; the api serves `GET /api/v1/version` and web `/version.json`;
`images.yml` builds each image once, smoke-tests those exact images and only then publishes them. VestAlign's copy of
the joint contract moves to v5 and its status answers rows 1–16. Mirrors FinGuard Brief #31 (PR #61) and its fix PR
#62: FinGuard D-481, D-482, D-486, D-487, D-488 as superseded by D-490, D-489. Tests: backend 852 (4 new), frontend
235 unchanged, E2E 26 twice, compose smoke green with the new checks.

### Planning decisions (brief)
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-294 | Version: both images receive the full 40-character commit SHA at build time. Api: MSBuild property `VestAlignSha` (default `dev`) compiled in as `AssemblyMetadata` (not `SourceRevisionId`, which SourceLink fills from git), the SDK's own revision label off (`ContainerGenerateLabelsImageRevision=false`) and `ContainerLabel` `org.opencontainers.image.revision`. Web: build argument `VESTALIGN_SHA` (default `dev`), the same label. Both builds refuse any value other than 40 lower-case hex or `dev` | FinGuard D-481 |
| VA-D-295 | Endpoints: `web` serves `/version.json`; the api serves `GET /api/v1/version`. Both anonymous, return only `{ "sha": "<40 chars or dev>" }`, `Cache-Control: no-store`; the api endpoint uses the `anonymous` rate-limit policy and is in the OpenAPI document with its 429 response | Contract v5 row 15 |
| VA-D-296 | Build once: `images.yml` builds each image once into the runner's engine, runs `scripts/compose-smoke.ps1` against those exact images (health, entry, both version endpoints and both labels equal the SHA), and only then pushes | FinGuard D-482; contract v5 row 16 |
| VA-D-297 | Tags: immutable full-SHA tag, never overwritten, plus the moving `main` tag. Existence check with `scripts/ghcr-tag-state.sh`: exists, missing (`not found` / `manifest unknown`) or any other error fails the job. Both tags exist: no build, `main` moved. Otherwise build, smoke, push only the missing full-SHA tags | FinGuard D-486, D-488 |
| VA-D-298 | Moving `main`: push the very image behind the full-SHA tag with `docker tag` + `docker push`; when the full-SHA tag already existed in GHCR, `docker pull` it first, never this run's rebuild. Never `docker buildx imagetools create` with a single source (it wraps the image in a new index and changes the digest). After pushing, the full-SHA tag and `main` must resolve to the same digest or the job fails. Digests go to the job summary | FinGuard D-490 (supersedes D-488's `imagetools create`) |
| VA-D-299 | Platform: `linux/amd64` only; the `platform` input of `workflow_dispatch` and `setup-qemu-action` are removed | FinGuard D-473, D-489 |

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-300 | The version endpoint lives in `VestAlign.Api/Versioning/VersionEndpoints.cs`, mapped on the `/api/v1` group. It reads a build fact of the composition root, so it does not go through the mediator (no use case); architecture tests stay green | AGENTS.md rule 3 covers use cases |
| VA-D-301 | `public/version.json` (`{"sha":"dev"}`) is committed so `ng serve` under local Aspire answers `dev`; the image build overwrites it with the build argument. `ng serve` sends `Cache-Control: no-cache` for it; `no-store` is the entry container's header (`default.conf`), checked by compose-smoke | Brief task 2 "Local Aspire reports dev" |
| VA-D-302 | `compose-smoke.ps1` takes `-Sha` (default `dev`, validated) and `-ApiImage` / `-WebImage` (both or neither; default: build locally as before). CI's `compose-smoke` job passes `github.sha`, so CI exercises the real-SHA path as `images.yml` does | FinGuard D-487 |
| VA-D-303 | The smoke's anonymous rate-limit override goes from 2 to 3 per minute: `/api/v1/version` uses one request before the spoofed `X-Forwarded-For` check, which still expects the third request of its own sequence to be 429 | FinGuard D-487 |
| VA-D-304 | compose-smoke checks the shape of `docker-compose.yaml` before starting the stack (`docker compose config --format json`): services exactly `api` and `web` (no database, no dashboard), no `ports` on any service, no `traefik` text, no `dokploy` network. Dokploy's Domains tab adds the Traefik labels and `dokploy-network` to `web` on the VPS | Contract v5 platform facts |
| VA-D-305 | `scripts/ghcr-tag-state.sh` and its test are copied from FinGuard (names adapted); CI's `hygiene` job runs the test next to `40-vestalign-config.test.sh` | |
| VA-D-306 | No ADR-0008 amendment: decision 7 (images built after CI and pushed with the SHA and `main`, never `latest`, `GITHUB_TOKEN`) still holds; the smoke before the push, the full SHA and the version endpoints add to it without contradicting it. `docs/ci-cd.md` describes the new flow | Brief task 5 |
| VA-D-307 | Contract v5: everything above the `---` line in `docs/vps-joint-deploy-contract.md` is FinGuard's v5 text verbatim (FinGuard `057c8fd`). VestAlign status: rows 12, 14, 15, 16 updated or added; VA-AR-001, VA-AR-003, VA-AR-004 accepted (FinGuard D-469, contract v4); VA-AR-002 accepted (FinGuard planning 2026-12-08; real 11 MB upload tested in V2, FinGuard R-74). The link to the deleted handoff file is gone | Supersedes VA-D-006's "contract v3 rows 1–14" with v5 rows 1–16 |

### Risks and flags
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-033 | The first real `images.yml` run after the merge is the only live test of the GHCR existence check, the push and the digest equality; the logic was dry-run locally (stubbed tag states, local build + smoke with a real SHA, no push). Owner watches it: both states `missing`, smoke green, both digests in the summary and equal | Owner's check after merge |
| VA-R-034 | When only one full-SHA tag exists, both images are rebuilt and smoke-tested, but `main` for the existing one moves to the registry's image (pulled), not to the image that was just smoke-tested. Same as FinGuard; the registry image was smoke-tested by the run that pushed it | Accepted |

### Open questions
None.

### Next step
Owner: push `feat/release-verification`, open the PR, merge, watch the first `images.yml` run (VA-R-033), then send
the "VestAlign status" table (rows 1–16) to the FinGuard planning project. Then Brief #18.

## Delta 2026-12-07 (Brief #17 execution: offline embeddings, chunking policy, local embedding tool, vector seed and startup import)

Brief #17 executed on `feat/offline-embeddings`. Prospectus sections become deterministic chunks; a development-only
tool embeds them and eight risk topics with a local model and writes a committed seed; the Api creates the pgvector
tables and imports the seed at startup. No model, key or extra memory in the deployed Api. Owner approved the plan and,
before the seed was generated, added chunk text fingerprints, strict policy versions and the `public` schema in
VA-AR-003. Tests: backend 848 (93 new), frontend unchanged. Phase 3b started.

### Planning decisions (brief and owner)
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-268 | Model `nomic-embed-text:v1.5` on Ollama, pinned by digest `0a109f422b47e3a30ba2b10eca18548e944e8a23073ee3f3e947efcf3c45e59f` (sha256 of its registry manifest, same as `latest`); 768 dimensions; task prefixes `search_document: ` / `search_query: ` added by the tool's adapter (`NomicEmbedder`), never stored | Re-checked 2026-12-07: registry manifest digest, model layer 274,290,656 bytes, 768 dimensions returned. Licence text not re-read |
| VA-D-269 | `ChunkingPolicies.V1` in Domain: `InvestmentObjective`, `PrincipalInvestmentStrategies`, `PrincipalRisks`; chunks of at most 1 000 characters cut at paragraph, sentence, then space boundaries, a single longer token every 1 000 characters; chunk id `<ticker>:<sha256 prefix 12>:<section>:<index>` (index from 0 per section). The seed holds no text; the Api recomputes chunk text from stored sections | ADR-0009 |
| VA-D-270 | `RiskTopics.V1` in Domain: `InterestRate`, `Credit`, `Inflation`, `Currency`, `EmergingMarkets`, `Concentration`, `StockMarketDeclines`, `Liquidity`, each with an English label and a query text written by VestAlign; their query vectors are in the seed | |
| VA-D-271 | Staleness is decided at query time. Each chunk vector is stored with its document hash prefix and a text fingerprint (first 16 hex characters of the SHA-256 of the UTF-8 chunk text). A vector counts only when its id and fingerprint both match a chunk the Api rebuilds from the current document with the current policy (`UsableChunks.Ids`, Domain). A later ingestion of the same document makes its vectors usable again without an import | Owner addition: a change of `ExcerptBuilder.Normalize` or the cut rules shifts boundaries without changing the document hash |
| VA-D-272 | The seed is committed: `samples/embeddings/prospectus-embeddings-2026-12-07.json`, 1,999,460 bytes (limit 3 MB), float32 little-endian, base64 per vector | Closes VA-R-007 |
| VA-D-273 | The migration runs `CREATE EXTENSION IF NOT EXISTS vector`; on the VPS a superuser creates it beforehand in schema `public` (VA-AR-003). A plain login role migrates when the extension exists; without it the start fails with a message naming VA-AR-003 (SQLSTATE 42501). Both are integration tests on the pgvector image | `vector` confirmed not trusted |
| VA-D-274 | The seed model is independent of the Phase 6 runtime AI provider: the tool embeds only public prospectus text and our own topic queries through `IEmbeddingGenerator`. A runtime feature that embeds a query must use the model in the seed header (and its query prefix) or regenerate the seed; the importer rejects a dimension other than the column's (768) | |
| VA-D-275 | VestAlign's position for the joint Phase 6: no model on the VPS; every AI output is precomputed offline. Proposed to FinGuard as VA-AR-004 with `docs/joint/finguard-handoff-2026-12-07-ai-and-vps-budget.md` | |
| VA-D-276 | The importer rejects a seed whose `chunkingPolicyVersion` or `riskTopicsVersion` differs from the code's current version (`Embeddings.VersionMismatch`), and a chunk fingerprint that is not 16 lower-case hex characters (`Embeddings.FingerprintInvalid`) | Owner addition |

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-277 | The chunker normalizes each paragraph with `ExcerptBuilder.Normalize` (now public, shared with citations). Stored sections contain no blank lines (the splitter drops them), so in practice chunks are cut at sentence ends. The pieces of an oversized paragraph form their own chunks and are not joined with neighbouring paragraphs | Golden test with a synthetic section |
| VA-D-278 | `ChunkId.Parse` accepts only the canonical form (`Ticker` rules, 12 lower-case hex characters, an exact `SectionKind` name, an index without sign or leading zeros) | |
| VA-D-279 | Seed JSON: `header` (`model`, `modelDigest`, `dimension`, `chunkingPolicyVersion`, `riskTopicsVersion`, `createdAt`, `catalogSnapshotDate`), `chunks` (`id`, `fingerprint`, `vector`), `topics` (`code`, `vector`). Strict reader as for the catalog manifest; every topic of the version must be present. The seed is validated even when its hash was imported before. Embedded resource `VestAlign.Embeddings.*`, newest by the date in the file name, which must equal the UTC date of `createdAt`. No embedded seed: a warning and the start continues | |
| VA-D-280 | Schema (migration `AddEmbeddings`): `vestalign.prospectus_chunk_embeddings` (`chunk_id` PK, `ticker`, `document_hash_prefix` char(12), `section`, `chunk_index`, `text_fingerprint` char(16), `model`, `embedding vector(768)`, HNSW `vector_cosine_ops` index, index on ticker + hash prefix); `vestalign.risk_topic_embeddings` (`code` PK, `model`, `embedding`); `vestalign.embedding_seed_imports` (`seed_file_hash` PK, `file_name`, `model`, `imported_at`, `chunk_count`, `topic_count`) | |
| VA-D-281 | The model declares `HasPostgresExtension("vector")` itself: `UseVector()` does not add the extension to the design-time model (the first migration lacked it), and a schema-qualified declaration conflicted with the plugin's annotation. The unqualified statement creates the extension in the first schema of the search path (`public` for `postgres` locally) | |
| VA-D-282 | `EmbeddingSeedRepository.ReplaceAllAsync` deletes and inserts in one transaction run through `CreateExecutionStrategy()`: the retrying strategy from `EnrichNpgsqlDbContext` refuses user-started transactions | |
| VA-D-283 | `IProspectusReadService.GetCurrentSectionsAsync(kinds)`: the current document of every instrument with its hash and the requested sections, ordered by ticker. Used by the tool; Brief #18 rebuilds chunks with it | |
| VA-D-284 | `tools/VestAlign.EmbeddingTool` (console, `/tools/` in the slnx, `IsPublishable=false`, rules of `src/backend/Directory.Build.props`). It references Infrastructure, builds the host without starting it (no migrator), checks the local model's digest through `/api/tags`, embeds in batches of 16, checks 768 dimensions, validates its output with `EmbeddingSeedImporter.Parse`, writes indented JSON with LF line endings, prints counts only and exits 1 over 3 MB | The first run wrote CRLF; fixed in `fix: write the embeddings seed with LF line endings` |
| VA-D-285 | AppHost: `VestAlign:Ai:Enabled=true` adds `ollama` (volume `vestalign-ollama-data`, `OLLAMA_KEEP_ALIVE=2m`), the model resource `embeddings` and `embedding-tool` (explicit start, waits for the database and the model, `EmbeddingTool__OutputDirectory` = `samples/embeddings`). `dev-session.ps1 -WithAi` sets `VestAlign__Ai__Enabled` for `aspire start` only and records `ai=` in the agent file | AppHost tests with and without the flag; script tests |
| VA-D-286 | Packages: `Pgvector` 0.3.2 and `Pgvector.EntityFrameworkCore` 0.3.0 (Infrastructure only); `CommunityToolkit.Aspire.Hosting.Ollama` 17.0.0 (= `AspireVersion`), `CommunityToolkit.Aspire.OllamaSharp` 13.6.1 (as FinGuard: 17.0.0 needs `Microsoft.Extensions.AI` 11.x), `Microsoft.Extensions.AI` 10.11.1 (FinGuard 10.11.0, held there by `Microsoft.Agents.AI`) | All latest stable on their lines on 2026-12-07 |
| VA-D-287 | Architecture tests: Pgvector types only in Infrastructure; the Api's `deps.json` has no `OllamaSharp`, `Microsoft.Extensions.AI*`, `CommunityToolkit.Aspire.*` or the tool; no project references the tool. Each shown failing with a temporary violation in the Api first | |
| VA-D-288 | Handoff file corrections: the memory figures read "after startup and smoke requests" (contract row 12) instead of "idle"; VA-AR-003 names schema `public` (owner). DigitalOcean prices were not re-checked | |
| VA-D-289 | ADR-0009 gets an `## Amendments` entry: extension created by a superuser on the shared server, query-time staleness with hash prefix and fingerprint, strict policy versions | Not a change of substance |
| VA-D-290 | Ingestion of all 37 prospectuses (one second apart): 34 Created, 3 Unchanged (VBIAX, VMFXX, VTI), no warnings, all three chunked sections found in every document. Only VMFXX and VUSXX miss `PortfolioTurnover`, which money market funds do not have: no heading variant added. `VHT` has its real document again (VA-R-025) | Closes VA-R-022 |
| VA-D-291 | Seed facts: 37 documents, 440 chunks (9 to 18 per fund), 8 topics, 1,999,460 bytes (LF), sha256 `71734c19decd…`. Two tool runs differ only in `createdAt`: all 448 vectors and 440 fingerprints are byte-identical (max absolute difference 0). No-text check: only the whitelisted keys, every value matches its pattern (chunk id regex, 16 hex, base64 of 3 072 bytes, known topic codes), no string value contains a space, the longest non-vector string has 64 characters (the digest) | |
| VA-D-292 | Import in the dev database after a full restart: "imported: 440 chunk vector(s), 8 topic vector(s)"; all 440 hash prefixes match current documents; extension in `public`; a second restart logs "Embeddings are current" and adds no import row | |
| VA-D-293 | Sanity check for Brief #18 (ids only, average pairwise cosine): VOO → VIG, VYM, VUG; BND → VBIAX, VGSH, VGLT; VWINX → VBIAX, VWELX, VSMGX. InterestRate → VTTSX, VTHRX, VFORX `PrincipalRisks:3`; Currency → VXUS `PrincipalRisks:3`, VWO `PrincipalRisks:3`, VTTSX `PrincipalRisks:9` | Smoke check, not an acceptance criterion |

### Risks and flags
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-007 | Closed: the seed is committed (VA-D-272) | |
| VA-R-022 | Closed: all 37 prospectuses split without heading warnings (VA-D-290) | |
| VA-R-030 | Every regeneration writes a new `createdAt`, so the file hash changes and the Api replaces identical vectors once | Harmless; accepted |
| VA-R-031 | `UsableChunks` is tested but not yet applied by a query; Brief #18 must filter every semantic result with it (hash prefix and fingerprint) | Brief #18 |
| VA-R-032 | The embedding tool has no automated tests of its own; it validates its output with the importer's rules and was run twice by hand. The LF writer was not re-run against the model | Regenerate once in Brief #18 if the seed changes |

### Open questions
None.

### Next step
Owner: push `feat/offline-embeddings`, open the PR, merge. Take `docs/joint/finguard-handoff-2026-12-07-ai-and-vps-budget.md`
(VA-AR-001, VA-AR-003, VA-AR-004 and the question "AI at runtime or precomputed?") to the FinGuard planning project.
Then Brief #18 (similar instruments and risk topics: queries, endpoints, UI).

## Delta 2026-12-07 (Brief #16 execution: recommendation UI, matching rules, catalog list state in the URL, Phase 3 close-out)

Brief #16 executed on `feat/recommendation-ui`. The SPA shows a recommendation (primary pick, numbered shortlist,
reasons, plain-text prospectus excerpts, "Why not other funds?"), the methodology page explains the matching rules from
`GET /api/v1/methodology`, and the catalog list keeps its state in the URL. Phase 3 is done. Owner approved the plan as
presented. Tests: backend 755 (2 new), Vitest 235, E2E 26 (green twice), README screenshots 3. Initial bundle
454.27 kB raw / 113.59 kB transfer (budget 500 kB); recommendation chunk 18.82 kB.

### Planning decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-253 | The methodology endpoint publishes the matching rules too (`matching`): the catalog policy version, every horizon class with its minimum years, the target-date rule as a code (`windowRule: "yearsToTargetWithinBand"`), the ranking order as criterion codes, the citation policy (version, sections, excerpt limit, statuses) and every recommendation reason code with its parameter names. The SPA's text catalog is checked against this list (same pattern as Brief #10) | Baseline 5 item 7 |
| VA-D-254 | Reason texts with parameters live in the SPA (`core/recommendations/reason-text.ts`). Numbers are formatted there: percentages with two decimals, years and levels as integers. An unknown code, a missing parameter or a non-numeric value renders the neutral fallback "An additional rule applied to this fund." | ADR-0002 |
| VA-D-255 | Excerpts are rendered as plain text (interpolation only) inside a `blockquote`, with "(shortened)" when truncated, a source line ("Summary prospectus, loaded {date}") and an external link to the PDF. Never as HTML (spec with `<b>` in the excerpt) | |
| VA-D-256 | The recommendation is requested explicitly by "See matching funds" on the result page (`POST`, `aria-disabled` while sending, then navigate). Opening `/assessments/:id/recommendation` directly calls `GET`; on 404 it offers the same button | |

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-257 | One source for the parameter names: `RecommendationReasonCodes.All` (code + parameter names, declaration order). A domain test checks every reason the golden cases emit against it; the integration test compares the endpoint with `All`, with the string constants of `RecommendationReasonCodes` and `Citation` found by reflection, and with the policies in code. No hand-written list in the tests | |
| VA-D-258 | Ranking criterion codes are declared next to the ordering code (`Ranker.PrimaryOrder`, `Ranker.ShortlistOrder`) and published with `shortlistSize`. Their wording and the target-date rule's wording are SPA texts (`CRITERION_TEXT`, `WINDOW_RULE_TEXT`), code shown as-is when unknown | |
| VA-D-259 | Placeholder check: every placeholder of the brief's texts matches the API's parameter names; no adjustment was needed. `Eligible.TargetDateInWindow` / `Ineligible.TargetDateOutsideWindow` also send `band`, which their texts do not use | Reported |
| VA-D-260 | History rows keep linking to the result page only: `AssessmentSummary` has no recommendation flag, and a call per row would be N+1. The Api is unchanged | Brief allowed this fallback |
| VA-D-261 | The 404 view reads "No recommendation found" for both cases (none created yet, or another user's assessment), so it never reveals which; another user pressing the button gets `404 Assessment.NotFound` (E2E: admin opening the investor's URL) | VA-D-236 |
| VA-D-262 | "Why not other funds?" lists every outcome that is neither the primary pick nor shortlisted, in the Api's ticker order; the ticker sort only reverses that order for display. Rows show "Eligible, not listed" or "Not eligible" and every reason of the outcome. Counts line: "{evaluated} evaluated, {eligible} eligible, {inactiveSkipped} inactive not evaluated" | ADR-0002: no re-ranking |
| VA-D-263 | Catalog list state is the URL: the page derives page, sort, asset class, maximum risk and "inactive only" from the query parameters and writes them with `router.navigate`; filters and sort replace the entry and reset the page, page changes push a new entry. Defaults are left out of the URL; invalid values fall back to the defaults. `maxRisk` is the URL name, `maxRiskLevel` the Api's | Closes VA-R-024 |
| VA-D-264 | Bug found while adding URL state: a native `select` bound with `[value]` before its options render shows the first option. The filters now mark the chosen `option` with `[selected]` | Unit test "reads the list state from the URL on load" |
| VA-D-265 | The unit test of back navigation re-opens the list URL after a detail page (the router testing harness does not replay `Location.back()`); the real browser back is checked in `catalog.e2e.ts` | |
| VA-D-266 | E2E helpers `P10`, `CONSERVATIVE_SHORT` (P03 with the lowest tolerance: Conservative, 1–2 years) and `recommend()` live in `e2e/support.ts`: Playwright does not let one test file import another | |
| VA-D-267 | No new colour pairs: the page uses `--mat-sys-on-surface-variant` on the surface and the existing `--va-note-*` pair; axe reports no serious or critical violations in both themes, panel closed and open | |

### ADR audit (Briefs #14–#16 deltas against the ADRs, VA-D-175)
| Decision | ADR | Outcome |
| --- | --- | --- |
| VA-D-224, VA-D-225 (recommendation on request, never recomputed) | ADR-0003 (consequence: derived data recomputed after a lost event) | Amended |
| VA-D-234 (insert-once write outside the unit of work), with VA-D-086 | ADR-0004 (writes through repository + `IUnitOfWork`) | Amended |
| VA-D-241 (citations built at creation and stored) | ADR-0007 | Already amended by Brief #15 |
| VA-D-226..233, VA-D-235, VA-D-236, VA-D-242..252 | ADR-0002, ADR-0006, ADR-0007 | Not amended: consistent with the decisions (codes only, owner filter, deterministic citations) |
| VA-D-253..267 | ADR-0002 (SPA renders codes, no rule in the SPA) | Not amended: consistent |

### Risks and flags
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-024 | Closed: the catalog list state is in the URL (VA-D-263) | |
| VA-R-029 | The in-page "Back to the catalog" link on a detail page goes to `/catalog` with no state; only the browser's back restores the list | Accepted; revisit in Brief #21 if needed |

### Open questions
None.

### Next step
Owner: push `feat/recommendation-ui`, open the PR, merge. Then Phase 3b, Brief #17 (offline chunk-embedding tool).

## Delta 2026-12-07 (Brief #15 execution: deterministic prospectus citations in the recommendation snapshot)

Brief #15 executed on `feat/citations`. Every recommended instrument (primary pick and shortlist) now carries two
citations, `Investment Objective` then `Principal Risks`, built by rule when the recommendation is created and stored in
its immutable snapshot. Owner approved the plan as presented. Tests: 753 (Domain 348, Application 144, Infrastructure
60, Api integration 177, Architecture 10, AppHost 14); 37 new.

### Planning decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-241 | Citations are built when a recommendation is created, from the prospectus document id captured in its snapshot (VA-D-227), and stored in the snapshot. A prospectus ingested later never changes an existing recommendation. Recommendations created before Brief #15 have no stored citations: `citations: null` per instrument and `Notice.CitationsUnavailable` (development data only) | ADR-0007 amendment |
| VA-D-242 | Citation policy v1 in code (`CitationPolicies.V1`, same pattern as the other policies): sections `InvestmentObjective` then `PrincipalRisks`; excerpt limit 500 characters; minimum 200 characters kept by a sentence-end cut. Its version is stored per recommendation (`citation_policy_version`, nullable for old rows) | Baseline 5 item 5 |
| VA-D-243 | Excerpt rule (pure, `ExcerptBuilder`): join a word hyphenated across a line break only when the hyphen ends a line, collapse whitespace; keep the text whole when it fits; else cut at the last `. ` / `? ` / `! ` at or before the limit when that keeps at least 200 characters, else at the last space before the limit, and append `…` with `truncated: true`. Never cut inside a word, except a single token longer than the limit, cut at the limit without splitting a surrogate pair | At most 501 characters |
| VA-D-244 | Missing data is a status code, not an error: no document captured → `Citation.ProspectusNotIngested` (only the summary prospectus link); section missing in the document → `Citation.SectionMissing`; otherwise `Citation.Included` | |
| VA-D-245 | Excerpts are public only through the owner's recommendation; the section text endpoint stays admin-only. A foreign assessment id answers 404 with no excerpt (tested) | VA-D-236 |

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-246 | `Recommendation.Create` is split in two: `Recommendation.Evaluate(...)` ranks and returns a `RecommendationDraft` that names the recommended instruments; `draft.Cite(policy, documents, summaryProspectusUrls)` builds the citations and returns the aggregate. Sections can only be read once the ranking is known, and the aggregate still has no mutators | Domain golden helper updated |
| VA-D-247 | `RankedInstrument` gains `citations` (nullable, so old jsonb rows read back as null); `Citation` is a record `{ section, status, excerpt, truncated, document: { id, hashPrefix, ingestedAt, pageCount, source }, summaryProspectusUrl }` with no dictionaries, so jsonb key reordering cannot change it and `POST` / `GET` return identical JSON (tested byte for byte). `source` is the fetched URL or `Uploaded` | |
| VA-D-248 | `citationPolicyVersion` is a top-level response field as the brief specifies, not part of `policyVersions`. `Notice.CitationsUnavailable` is added on read when the version is null and is never stored. The citation attribution sentence is always appended to `attribution` | |
| VA-D-249 | `IProspectusReadService.GetSectionsAsync(documentIds, kinds)` reads the given documents whether current or not (older documents are kept, VA-D-180), with only the requested section kinds, in one query; it skips the query for an empty id set. The handler calls it once, with the documents of the primary pick and the shortlist only. A captured document that the query does not return is a programming fault (`InvalidOperationException`), not a status | |
| VA-D-250 | The summary prospectus URL comes from the cached active catalog at creation and is stored in each citation; `InstrumentSnapshot` is unchanged | |
| VA-D-251 | Commit plan deviation: the response record changes (`citationPolicyVersion`, notice, attribution) went into commit 3 with the handler, because its unit tests read them; commit 4 updates the endpoint summaries only | |
| VA-D-252 | The citation integration tests run each on its own database (`TestDatabase.CreateAsync`), so their uploads do not reach the golden-case tests on the shared database. Synthetic prospectuses are built with PdfPig's builder from invented text | No Vanguard text |

### Risks and flags
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-028 | Excerpts are frozen at creation: a section boundary error of the splitter (VA-R-003) is kept in that recommendation permanently, even after a better ingestion | Accepted: immutability is the rule; a new assessment gets new citations |

### Open questions
None.

### Next step
Owner: push `feat/citations`, open the PR, merge. Then Brief #16 (recommendation UI, rendering the citations).

## Delta 2026-12-07 (Brief #14 execution: eligibility, ranking and recommendation snapshots)

Brief #14 executed on `feat/recommendation-engine`. It adds the pure eligibility evaluator and ranker
(`VestAlign.Domain/Recommendations/`), the immutable `Recommendation` aggregate stored in `vestalign.recommendations`,
and `POST` / `GET /api/v1/assessments/{id}/recommendation`. Owner approved the plan with two answers (VA-D-229,
VA-D-230). The five golden cases of baseline section 5 pass in the domain and through HTTP.

### Planning decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-224 | A recommendation is created on request, not by the `AssessmentCompleted` event: `POST /api/v1/assessments/{id}/recommendation` creates it once (201 + `Location`) and returns the existing one afterwards (200); `GET` only reads (404 `Recommendation.NotFound`). Same pattern as `POST /me`: a failure after the assessment commit cannot leave a half state. `AssessmentCompleted` stays available | Brief #14 |
| VA-D-225 | One recommendation per assessment, never recomputed; a new one needs a new assessment. The snapshot records the catalog snapshot date, both policy versions (suitability, catalog) and the evaluation year | |
| VA-D-226 | Every active instrument's outcome is stored (eligible flag and reason codes), so the UI can answer "why not X?". Inactive instruments are not evaluated; their count is stored (`counts.inactiveSkipped`) | |
| VA-D-227 | The snapshot copies the instrument attributes (ticker, name, vehicle, asset class, category, risk level, expense ratio and its date, horizon class, minimum horizon of the evaluated catalog policy, equity share, target year) and the current prospectus document id (nullable) for #15 | `InstrumentSnapshot` |
| VA-D-228 | The evaluation year comes from `TimeProvider` at creation (UTC year) and is stored; the domain receives it as a value | VA-R-027 |

### Owner decisions (plan review)
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-229 | No catalog snapshot imported yet → `409 Catalog.NotImported` and nothing stored; `catalog_snapshot_date` is `NOT NULL`. A snapshot with no active instrument is different: the recommendation is stored with no primary pick, an empty shortlist and `Notice.NoPrimaryPick` | `CatalogSnapshot.NotImported`. The Api always imports the seed at startup, so the 409 is covered by an Application test, not through HTTP |
| VA-D-230 | `Ranked.ShortlistFull` (no parameters) is added to every eligible instrument cut only because the shortlist already has five. With `Ranked.CategoryAlreadyRepresented` (checked first) every eligible instrument that is not recommended has a reason as the last entry of its outcome | Not in the brief's code list |

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-231 | The primary pick's `vanguardCategory` does not count against the shortlist's one-per-category rule. The baseline golden table only matches this way (dry run against the seed before coding): Balanced 6–10 y lists `VASGX` (Moderate Allocation) next to the primary `VBIAX` (Moderate Allocation) | Baseline 5.3 was silent on it |
| VA-D-232 | Reason parameters are named, invariant-culture strings: `{"code":"Eligible.RiskWithinProfile","parameters":{"max":"3","risk":"3"}}`; the band parameter of the target-date rule is the option code (`Y3_5`). Strings keep decimals exactly as stored (`0.07`, `60`). Keys are kept in ordinal order, because jsonb reorders object keys and a read must serialize exactly like the created response | `Reason` |
| VA-D-233 | Two read-port additions: `ICatalogReadService.CountInactiveAsync` (the inactive-skipped count) and `IProspectusReadService.GetCurrentDocumentIdsAsync(tickers)` (one query for every active instrument instead of one per ticker). The latter reads every current document id and filters in memory (a few dozen rows; a `shortcut:` comment says when to move the filter into SQL) | |
| VA-D-234 | The repository writes with one `INSERT … ON CONFLICT (assessment_id) DO NOTHING`, outside the unit of work, like `UserRepository`. A lost race reads the winner and answers 200 with it: two concurrent first `POST`s store one row (tested) | |
| VA-D-235 | Columns: `id`, `owner_id` (FK users, cascade), `assessment_id` (unique, FK assessments, cascade), `created_at`, `evaluation_year`, `suitability_policy_version`, `catalog_policy_version`, `catalog_snapshot_date`, the profile as `profile`, `horizon_band`, `max_instrument_risk` and `target_equity_share`, `primary_ticker` (nullable) and `details` jsonb (primary, shortlist, outcomes, counts, notices). The profile columns go beyond the brief's single `profile` column so the jsonb holds only the ranked result | Migration `AddRecommendations` |
| VA-D-236 | `POST` for an assessment that does not exist or belongs to someone else, or from a caller who is not provisioned → `404 Assessment.NotFound` (the owner-filtered assessment read finds nothing); never 403 | No existence leak |
| VA-D-237 | Outcomes are ordered by ticker; an outcome holds the risk rule, then the horizon or target-date rule, then (eligible but not recommended) the not-listed reason. Primary reasons: `Ranked.EquityShareMatch(share, target)`, `Ranked.LowCost(expenseRatio)`; shortlist reasons: `Ranked.Diversified` or `Ranked.Concentrated`, `Ranked.RiskDistance(distance)`, `Ranked.LowCost(expenseRatio)` | |
| VA-D-238 | The log line on creation carries the recommendation and assessment ids, the counts and the primary ticker only | |
| VA-D-239 | Architecture rule: types in `VestAlign.Domain.Recommendations` depend only on Domain types and `System.*` namespaces. Shown failing with a temporary type that took a `Microsoft.Win32.SafeHandles.SafeFileHandle` | `LayerRulesTests` |
| VA-D-240 | The Domain test project links the shipped seed (`samples/instruments/vanguard-sample-2026-12-05.json`) and computes the golden cases from it; the integration tests use the seed the Api imports at startup, with a `FakeTimeProvider` on 2026-12-06 | |

### Risks and flags
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-027 | The evaluation year is the UTC year: in the hours around New Year a user west of UTC gets next year's target-date window | Accepted for an educational demo |

### Open questions
None.

### Next step
Owner: push `feat/recommendation-engine`, open the PR, merge. Then Brief #15 (citations from the stored prospectus
document ids).

## Delta 2026-12-07 (Brief #13 execution: catalog UI, admin actions, bundle size, Phase 2 close-out)

Brief #13 executed on `feat/catalog-ui`. It adds the activate and deactivate actions with `ETag` / `If-Match`, the
catalog list and detail pages, the admin panel for instrument state and prospectus ingestion, the bundle-size fix,
catalog end-to-end tests and the Phase 2 close-out. Owner approved the plan as presented: a hand-written synthetic
PDF for the E2E upload, no "Fetch prospectus" click in E2E (Vitest covers its results with a mocked Api). Owner
review of the result asked for three changes (VA-D-220..223).

### Planning decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-203 | State changes are explicit actions, not a generic PATCH: `POST /api/v1/admin/instruments/{ticker}/activate` and `…/deactivate` (`CatalogAdmin`, rate policy `reads`). Instrument attributes are not editable; they come from the manifest | |
| VA-D-204 | The `ETag` is the instrument's `xmin` value, quoted, on `GET /api/v1/instruments/{ticker}`. Both actions require `If-Match`: missing is `428 Instrument.VersionRequired`, stale `412 Instrument.VersionMismatch`; success is `204` with the new `ETag` | ADR-0004 |
| VA-D-205 | Labels for enums live in the SPA (`core/catalog/labels.ts`: `Etf` → "ETF", `MutualFund` → "Mutual fund", asset, horizon and management classes, section kinds, ingestion statuses, `Prospectus.*` error texts), like the reason texts. `Record<Union, string>` makes a missing label a compile error; `labels.spec.ts` checks every code and fails on a missing or extra one | |
| VA-D-206 | The catalog stays sign-in only (VA-D-159); no public catalog page in this version | |

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-207 | Order of checks: unknown or malformed ticker → `404 Instrument.NotFound`; no version → 428; version other than the stored one → 412; already in the target state → `204` with the unchanged `ETag` and no write. The version is checked before the state, so two requests with the same `ETag` give one 204 and one 412 even when the second starts after the first finished (tested with parallel requests) | |
| VA-D-208 | One `InstrumentStateChange` service (Application) serves both command handlers. It saves inside the handler, to map a lost race to 412 and to return the new version. `VestAlignDbContext` turns `DbUpdateConcurrencyException` into `ConcurrencyConflictException` (Application), so Application needs no EF Core type. The pipeline's later `SaveChanges` finds no changes. A change invalidates `ICatalogCache` after the save | ADR-0003 amended (VA-D-220) |
| VA-D-209 | `If-Match` reading: a strong quoted value is the version. Any other form (weak, a list, `*`) is kept as sent and never matches: 412, not 428. `*` is not honoured: an admin action always names the version it saw | `EntityTags` (Api) |
| VA-D-210 | The version is an opaque string in Application (`VersionedInstrument(InstrumentDetail, Version)` from `ICatalogReadService.GetVersionedAsync`; `IInstrumentRepository.GetVersion`). The detail body is unchanged; the version travels only in the header | |
| VA-D-211 | The SPA reads the `ETag` from `httpResource().headers()`; `AdminCatalogApi` sends it in `If-Match` and returns the new `ETag` (`observe: 'response'`). After a change or a 412 the detail page reloads the instrument and the prospectus status | |
| VA-D-212 | List filters use native `<select matNativeControl>` inside `mat-form-field`: keyboard and screen-reader behaviour of the platform, no overlay in the chunk, fits 320 px. Filter, sort and page state are signals sent as Api query params; they are not mirrored in the browser URL | VA-R-024 |
| VA-D-213 | The "Inactive only" toggle (admins only) asks the Api for `active=false`, so it lists the inactive instruments only; the Api has no "both" filter. The caption says which list is shown | Named "Show inactive" in the brief; renamed by VA-D-221 |
| VA-D-214 | Admin buttons use `disabledInteractive` (`aria-disabled="true"`) while busy and are described by a "Working…" status. The deactivate button stays unavailable until the `ETag` is known | |
| VA-D-215 | Upload: `accept="application/pdf"` and a client check of 10 MiB (10 485 760 bytes) before sending; the server stays authoritative (VA-D-187). Ingestion errors show the text for the `Prospectus.*` code, otherwise `errorMessage` | |
| VA-D-216 | Bundle (VA-R-019): the header theme toggle used `MatTooltip`, which put the CDK overlay into the shell; esbuild then hoisted every overlay, a11y, list-key-manager, typeahead and common-module piece the lazy pages share with it into the initial chunk. The toggle now uses a native `title` (its `aria-label` is unchanged). Budget unchanged | Measured, table below |
| VA-D-217 | E2E: the upload uses a PDF written by a test helper (`e2e/synthetic-pdf.ts`, no dependency, invented text) with a per-run line, so each run sees `Created` then `Unchanged`. Admin flows use `VHT`, which no other flow opens; the deactivate flow re-activates first if an earlier run left it inactive. `switchTo` waits for running animations, so a contrast check never sees a form-field label mid-transition (the first a11y run failed on that) | |
| VA-D-218 | README screenshots of the catalog come from a second `@screenshots` test, run alone with `--grep "catalog list and a detail.*@screenshots"`, so the questionnaire and result images are not regenerated | |
| VA-D-219 | Contrast: the new pages use Material system tokens and existing `--va-*` tokens only; no new text pair. axe reports no serious or critical violation on the list, a detail page and the admin panel in both themes | |

### Owner decisions (review of the result)
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-220 | ADR-0003 is amended: handlers that need the commit outcome (concurrency → 412, new ETag) may call `SaveChanges` explicitly; the UnitOfWork behavior then has nothing to save, and domain events are dispatched once. `ExplicitSaveTests` runs a test-only command that raises `AssessmentCompleted` and saves in its handler through the real pipeline: two saves, one dispatched event (it reports two events when `TakeDomainEvents` does not clear, checked by a temporary change) | Replaces "Not amended" in the audit |
| VA-D-221 | The admin toggle is labelled "Inactive only", which says what it lists | |
| VA-D-222 | The theme toggle keeps its `aria-label`: a native `title` is not reliably announced. The `title` is only a hover hint | Already so in VA-D-216; `app.spec.ts` checks the label |
| VA-D-223 | VA-R-024 (list state in the URL) is scheduled for Brief #16 or #21 | |

### Bundle size (raw / estimated transfer, `pnpm build`)
| Build | Initial total | `main` |
| --- | --- | --- |
| `3f45691` (before Brief #10), built in a scratch worktree with its own `pnpm install`, removed after | 444.24 kB / 108.80 kB | 433.98 kB |
| `main` before this brief | 507.35 kB / 123.89 kB | 497.09 kB |
| This branch, catalog pages added, before the fix | 527.46 kB / 128.71 kB | 517.20 kB |
| This branch after the fix | 454.17 kB / 113.66 kB | 443.91 kB |

Tools: `ng build --stats-json` (esbuild metafile) and `esbuild-visualizer` 0.7.0 through `pnpm dlx`, plus a metafile
diff of the `main` chunk inputs. What moved into `main` between 444 kB and 507 kB (pre-minification bytes):
`@angular/core` debug-node +16.6 kB and core +11.9 kB, `@angular/common` common-module +13.0 kB and module +2.3 kB,
`@angular/cdk` overlay-module +10.9 kB, list-key-manager +5.3 kB, a11y-module +2.6 kB, portal +2.5 kB, typeahead
+1.5 kB, recycle-view-repeater +1.4 kB, Material ripple +2.6 kB, RxJS schedulers and `ReplaySubject` about +6 kB;
router −2.5 kB. All of it is code the Brief #10 pages share with the shell's tooltip, not an eager import.

### ADR audit (Briefs #11–#13 deltas against the ADRs, VA-D-175)
| ADR | Decision checked | VA-D | Action |
| --- | --- | --- | --- |
| 0007 | Catalog imported at startup, not by a seed command | 155 | None; amended in Brief #11 |
| 0007 | PDF not stored; one current document per instrument | 179, 180 | None; amended in Brief #12 |
| 0007 | Fetch follows no redirect at all (ADR: "no cross-host redirects"); every resolved address public | 182, 197 | Not amended: stricter than the decision, no contradiction |
| 0007 | Section text admin-only until citations; `Reinstated` status | 184, 192 | Not amended: details the ADR does not decide |
| 0004 | `xmin` as `ETag`, `If-Match` required, 412 stale, 428 missing | 204, 209 | None: as decided |
| 0004 | HybridCache holds the active catalog; admin changes invalidate it | 160, 208 | None; amended in Brief #11a |
| 0003 | "One `SaveChanges` per command": the state change saves inside the handler; the pipeline's call finds nothing to write | 208, 220 | Amended (owner); dispatch-once integration test |
| 0003 | Error types `Unprocessable` (422), `ContentTooLarge` (413) | 189 | Not amended (owner, Brief #12): additions |
| 0006 | Admin actions behind `CatalogAdmin`; catalog sign-in only | 159, 203, 206 | None: as decided |
| 0002 | The SPA shows labels and Api values only; it never sorts or filters itself | 205, 212 | None: as decided |
| 0001, 0005, 0008, 0009 | None found | | |

### Verified locally
- Backend: `dotnet build` with no warnings; `dotnet test` 621 passed, 0 failed (19 new: 9 Application unit,
  10 integration); `dotnet format --verify-no-changes` clean.
- Frontend: `pnpm test` 211 passed (23 files); `pnpm lint` clean; Prettier clean; `pnpm build` initial 454.17 kB,
  no budget warning.
- E2E with `-StartAspire -DevAuth`: the whole suite twice, 18 passed both times (9 existing, 9 new); axe reports no
  serious or critical violation.
- The CI append-only check on `docs/decisions.md` (deleted lines against `main`): 0. Not verified: CI on the PR.

### Deviations
- Filter, sort and page state are not mirrored in the browser URL (VA-D-212); "query params" in the brief are read as
  the Api request's query params, which the Vitest specs check.
- The brief's "Show inactive" toggle lists only inactive instruments and is labelled "Inactive only" (VA-D-213,
  VA-D-221).
- The baseline's "`409` / `412` on conflict" is corrected to 412 / 428 (VA-D-204); no 409 exists.

### Risks and flags
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-024 | Coming back from a detail page resets the list to page 1 with no filters | Scheduled for Brief #16 or #21 (VA-D-223) |
| VA-R-025 | The E2E run changes the development database: `VHT`'s current prospectus becomes the synthetic PDF, and an interrupted admin flow can leave `VHT` inactive until the next run | Re-fetch `VHT` with `scripts/ingest-prospectuses.ps1` when its real prospectus matters |
| VA-R-026 | The theme toggle's native `title` shows on hover only, not on keyboard focus; its `aria-label` names the action for assistive technology (VA-D-222) | Accepted for the bundle budget |

VA-R-019 is closed (baseline section 9). VA-R-021 (per-instance cache) stays open: one Api instance today.

### Open questions
None open.

### Next step
Owner: push `feat/catalog-ui`, open the PR, merge; re-upload `docs/decisions.md`, `docs/planning-baseline.md`,
`docs/adr/0003-custom-mediator-result-pattern.md` and `docs/adr/README.md` to the Claude project. Then Brief #14
(eligibility, ranking and snapshot).

## Delta 2026-12-07 (Brief #12 execution: prospectus ingestion)

Brief #12 executed on `feat/prospectus-ingestion`. It adds the prospectus document model and the N-1A section splitter,
the ingestion use cases, PdfPig extraction, the guarded Vanguard fetcher, the `prospectus_documents` and
`prospectus_sections` tables, the admin fetch and upload endpoints, the prospectus read endpoints and
`scripts/ingest-prospectuses.ps1`. Owner approved the plan, the new `VestAlign.Infrastructure.UnitTests` project, the
two new error types without an ADR-0003 amendment, and the agent running the manual check once for three tickers.

### Planning decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-179 | The PDF is not stored, only its SHA-256, page count, source (fetched URL or upload), ingestion time and the extracted sections. The file can be fetched again; the database stays small; fewer rights questions | ADR-0007 amendment |
| VA-D-180 | One current document per instrument. A new hash becomes current; older documents and their sections are kept and marked not current, because citations in recommendation snapshots may point to them | ADR-0007 amendment |
| VA-D-181 | The fetch URL always comes from the instrument (manifest), never from the request. The request names a ticker only; a URL in the body or query string is ignored (tested) | |
| VA-D-182 | SSRF defence in depth for the fetch: https only, host exactly `personal1.vanguard.com` on the default port, no user info, no redirects followed, every resolved IP public (checked at connect time), 30 s timeout, streamed with a 10 MB cap, `application/pdf` and the `%PDF-` signature required. Errors: `Prospectus.HostNotAllowed`, `Prospectus.RedirectRejected`, `Prospectus.TooLarge`, `Prospectus.NotPdf`, `Prospectus.SourceUnavailable`, all 422 | |
| VA-D-183 | Missing sections never fail an ingestion; they are reported. A missing `InvestmentObjective` or `PrincipalRisks` (the citation sections) is the warning `Prospectus.CitationSectionMissing` | |
| VA-D-184 | Section text is admin-only in this brief. Public excerpts arrive with citations (#15), with a length limit | |
| VA-D-185 | No bulk endpoint (a long request would hit proxy timeouts on the VPS). `scripts/ingest-prospectuses.ps1` calls the single fetch endpoint per ticker, one second apart | |

### Owner decisions (plan review)
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-186 | New test project `tests/VestAlign.Infrastructure.UnitTests` (Infrastructure without a database: PDF extraction, the fetcher with a fake handler, the address classifier). Added to `VestAlign.slnx`, the testing rule and the baseline layout | Pure tests stay out of the integration project, whose assembly fixture starts PostgreSQL |
| VA-D-187 | The upload limit is documented as "PDF up to about 10 MB": Kestrel's 10 MB body cap (VA-AR-002) counts the whole multipart body, so the largest file that fits is slightly under 10 MB | Kestrel limit unchanged |
| VA-D-188 | Prospectuses are catalog data, not user-owned. The integration authorization matrix (investor, signed-out and admin on every route) replaces the ownership-isolation test of the definition of done | Same reasoning as the catalog in Brief #11 |
| VA-D-189 | `ErrorType` gains `Unprocessable` (422) and `ContentTooLarge` (413). No ADR-0003 amendment: additions, no contradiction (as VA-D-065). 413 is only for an oversized upload (`Prospectus.FileTooLarge`); an oversized fetched file stays 422 `Prospectus.TooLarge` | |

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-190 | Extractor: PdfPig `ContentOrderTextExtractor` (namespace `UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor`, part of the `PdfPig` package), one string per page. It keeps the order the content stream draws text and breaks lines where the text moves to a new line: reading order for single-column summary prospectuses | `PdfPigTextExtractor`. Any PdfPig exception is `Prospectus.Unreadable` (422) |
| VA-D-191 | A PDF without any text (scanned, empty) is `Prospectus.Unreadable`, not a document with eleven missing sections | OCR is out of scope |
| VA-D-192 | Status `Reinstated` (200) besides `Created` (201) and `Unchanged` (200). It applies when the file matches an older, non-current document of the instrument: that document becomes current again and no rows are added. Without it the unique `(instrument_id, sha256)` index would reject the insert | Deviation from the brief's two statuses |
| VA-D-193 | One current document per instrument is enforced by a deferrable exclusion constraint `ex_prospectus_documents_one_current` (`EXCLUDE USING btree (instrument_id WITH =) WHERE (is_current) DEFERRABLE INITIALLY DEFERRED`), checked at commit. It replaces the brief's partial unique index: that index is checked per row, and EF Core does not guarantee the order of the two updates when the current document changes (the `Reinstated` test failed with 23505). Created in the migration with SQL; EF Core cannot model it | Deviation from the brief's wording, same rule |
| VA-D-194 | Splitter: a heading is a whole line equal to a variant in `SectionSplitter.Headings` (case-insensitive, whitespace collapsed, trailing colon or period ignored). A heading of a kind already found is body text (e.g. "Annual Total Returns" inside "Performance"). A heading with no text under it counts as missing. Blank lines and text before the first heading are dropped. Ordinals follow the document | No heading variant had to be added after the manual check |
| VA-D-195 | Sections are capped at 20 000 characters: longer text is truncated, flagged `isTruncated` and reported as the warning `Prospectus.SectionTruncated` | |
| VA-D-196 | The fetcher's typed `HttpClient` gets the standard resilience handler from the service defaults (30 s total, retries on transient errors). The fetcher adds its own 30 s limit over the whole fetch, body included. Primary handler: no redirects, no proxy (a proxy would bypass the address check), no cookies, a connect callback that resolves the host and connects only when every address is public | |
| VA-D-197 | Public addresses: IPv4 outside 0/8, 10/8, 100.64/10, 127/8, 169.254/16, 172.16/12, 192.0.0/24, 192.0.2/24, 192.88.99/24, 192.168/16, 198.18/15, 198.51.100/24, 203.0.113/24, 224/4 and 240/4. IPv4-mapped and 6to4 addresses are judged by their IPv4 address. Any other IPv6 address must be in 2000::/3 and not Teredo (2001::/32) or documentation (2001:db8::/32) | `IpAddressClassifier` |
| VA-D-198 | More codes: `Prospectus.FileRequired` (400, no `file` field), `Prospectus.NotIngested` (404), `Prospectus.SectionNotFound` (404, also for an unknown kind name; numbers are not accepted as kinds). An unknown or malformed ticker is 404 `Instrument.NotFound` | |
| VA-D-199 | Responses list sections in document order: a database load of the owned collection comes back in key order (found during the manual check; regression test added) | |
| VA-D-200 | Every prospectus response carries the attribution "Source: the fund's summary prospectus, ingested yyyy-MM-dd. VestAlign is not affiliated with or endorsed by The Vanguard Group." | `ProspectusAttribution` |
| VA-D-201 | Architecture rule: PdfPig and `System.Net.Http` types are used only by Infrastructure (shown failing with a temporary violation first) | `LayerRulesTests` |
| VA-D-202 | `ingest-prospectuses.ps1` disables positional binding: with it, an unquoted ticker list from another shell bound to `-Token` | Found during the manual check |

### Manual check against Vanguard (2026-12-07, `-StartAspire -DevAuth`)
| Ticker | Status | Pages | Sections found | Missing | Warnings |
| --- | --- | --- | --- | --- | --- |
| VTI | Created | 12 | 11 | none | none |
| VBIAX | Created | 8 | 11 | none | none |
| VMFXX | Created | 8 | 10 | `PortfolioTurnover` | none |

VMFXX is a money market fund; its summary prospectus has no portfolio turnover section. No section was truncated. The
longest sections were `PrincipalRisks` (6 203 to 8 350 characters).

### Deviations
- `Reinstated` status (VA-D-192) and the exclusion constraint instead of a partial unique index (VA-D-193).
- The manual check called Vanguard four times, not three: after the first run, VTI was fetched a second time to see
  `Unchanged` (it was). The owner had asked for one call per ticker.

### Risks and flags
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-022 | Only three of the 37 summary prospectuses were checked. Other layouts (target-date funds, bond ETFs) may use heading variants the table lacks; their sections would be reported missing, not misfiled | Check the warnings when the full catalog is first ingested; add variants with synthetic tests |
| VA-R-023 | `ContentOrderTextExtractor` follows drawing order. A two-column layout would interleave the columns | Vanguard summary prospectuses checked here are single-column |

### Open questions
None open.

### Next step
Owner: push `feat/prospectus-ingestion`, open the PR, merge. Then Brief #13 (catalog UI and admin screens).

## Delta 2026-12-06 (Brief #11a execution: documentation reconciliation)

Brief #11a executed on `docs/reconcile-adrs-and-baseline`: ADR amendments, ADR-0009, the planning baseline roadmap and
catalog sections, and the ADR amendment rule in `AGENTS.md` and the PR template. Documentation only. Owner approved
the plan, the ADR-0004 policy amendment, no ADR-0003 amendment, and two extra baseline edits (section 8 pgvector fact,
VA-R-005 row in section 9).

### Planning decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-173 | ADR convention (option C): an accepted ADR's sections are never rewritten. A deviation becomes a dated entry (`YYYY-MM-DD — VA-D-xxx: what is now true (Brief #n)`) in an `## Amendments` section at the end, in the same PR, with status `Accepted, amended`. A change of substance gets a new ADR; the old one becomes `Superseded by ADR-00xx` (whole) or gets an amendment pointing to it (part) | Extends VA-D-163. In `AGENTS.md`, the PR template, the ADR index and baseline section 2 |
| VA-D-174 | ADRs stay at decision level: HTTP verbs, mechanisms and file layouts belong in briefs and deltas | Owner |
| VA-D-175 | Phase close-out: the last brief of each phase reconciles the ADRs and the baseline (roadmap status, sections that changed). Phase 1 is reconciled by Brief #11a | Owner |

### Audit (deltas against ADR decisions)
| ADR | Decision in conflict | VA-D | Action |
| --- | --- | --- | --- |
| 0006 | User provisioned by `POST /me`, not on first `GET /me` | 084 | None; already amended in Brief #11 |
| 0007 | Catalog imported at startup, not by a seed command | 155 | None; already amended in Brief #11 |
| 0007 | Semantic search over prospectus chunks is in scope with offline embeddings, not optional | 025..031, 109 | Amended; superseded in part by ADR-0009 |
| 0004 | `vector` extension created by the Phase 3b migration, not by an optional phase | 012 → 025, 031 | Amended, refers to ADR-0009 |
| 0004 | Policies live in code; HybridCache holds only the catalog, not "catalog and policies" | 112, 158, 160 | Amended (owner) |
| 0003 | Error types gained `PreconditionRequired` (428) | 065 | Not amended (owner): an addition to the list, no contradiction; ADR-0004 already promises 428 |
| 0003 | `IRequest<T>` base interface; one `ValidationError` instead of an error list | 066, 067 | Not amended: implementation detail |
| 0005 | Local start through `dev-session.ps1`, not plain `aspire run`; images also tagged `main` | ADR-0008 §7 | Not amended: mechanisms; ADR-0008 already refines the image tags |
| 0001 | Application must not depend on `System.Security.Claims` or `System.Text.Json.Serialization` | 100, 168 | Not amended: enforces the existing decision |
| 0002, 0008 | None found | | |

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-176 | ADR-0009 "Semantic exploration with pgvector and offline embeddings" written from the brief; it supersedes ADR-0007's last decision bullet and records VA-D-025..031 | VA-D-109 numbering |
| VA-D-177 | `docs/adr/README.md` format paragraph mentions the `## Amendments` convention | Index is where readers look first |
| VA-D-178 | Baseline: section 2 gets ADR-0008/0009 rows and a "Documentation rules" paragraph; section 4 the startup import; section 7 the status table and cut order (intro sentence kept); section 8 the pgvector fact points to ADR-0009; section 9 marks VA-R-001 (by VA-R-005) and VA-R-004 (by VA-D-031) superseded and adds VA-R-005, VA-R-008, VA-R-019 | Section 8 and the VA-R-005 row are owner-approved exceptions to "nothing else in the baseline changes" |

### Verified locally
- `git diff main...HEAD -- docs/adr`: in existing ADRs only status lines and `## Amendments` sections changed; the
  README index and the new ADR-0009 otherwise.
- The CI append-only check on `docs/decisions.md` (deleted lines against `main`): 0. Not verified: CI on the PR.

### Deviations
- Two extra baseline edits (section 8, VA-R-005 row), approved by the owner.
- One sentence added to the ADR index format paragraph (VA-D-177).

### Risks and flags
None new.

### Open questions
None open.

### Next step
Owner: push `docs/reconcile-adrs-and-baseline`, open the PR, merge; re-upload `docs/planning-baseline.md`, the ADRs and
`AGENTS.md` to the Claude project. Then Brief #12 (prospectus ingestion).

## Delta 2026-12-06 (Brief #11 execution: instrument catalog)

Brief #11 executed on `feat/catalog-model`: catalog value objects, the `Instrument` aggregate and catalog policy v1,
the catalog importer, the `instruments` and `catalog_snapshots` tables, the startup import of the shipped Vanguard
manifest, and `GET /api/v1/instruments` and `GET /api/v1/instruments/{ticker}`. Phase 2 (instruments) started. Owner
approved the plan, the `ETF` mapping and the nine baseline horizon classes, and asked for an "Amendments" section in
ADR-0006 and ADR-0007.

### Planning decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-155 | The catalog is imported at startup, not by an admin call: after migrations, under the same advisory lock, the Api imports the newest manifest shipped with it when its snapshot date is newer than the last imported one. The manifest is an embedded resource of Infrastructure, linked from `samples/instruments/` | Amends ADR-0007 ("imported by a seed command"); recorded in its new "Amendments" section. No manual step on the VPS (contract row 5 spirit) |
| VA-D-156 | Import rules: upsert by ticker; Vanguard and VestAlign attributes come from the manifest; new instruments start active; an existing instrument keeps `IsActive`; an instrument missing from a newer snapshot is deactivated, never deleted; each import writes a `catalog_snapshots` row (snapshot date, source, imported at, added / updated / deactivated) | Recommendation snapshots may point to a deactivated instrument |
| VA-D-157 | An invalid manifest fails the start (it ships with the code). Checks: required fields, enum values, risk 1–5, expense ratio 0 ≤ x < 2, minimum ≥ 0, equity share 0–100 only for allocation classes, target year only (and always) for `TargetDate`, unique tickers, `summaryProspectusUrl` https on `personal1.vanguard.com`, other URLs https on `investor.vanguard.com` / `personal1.vanguard.com` | |
| VA-D-158 | `CatalogPolicies.V1` in code (same pattern as `SuitabilityPolicies`): `Cash` 0, `ShortTermBond` 1, `CoreBond` 3, `ConservativeAllocation` 3, `LongTermBond` 5, `ModerateAllocation` 5, `BroadEquity` 5, `ConcentratedEquity` 7 years; `TargetDate` null (window rule in Phase 3) | Nine baseline classes (owner) |
| VA-D-159 | The catalog API requires sign-in (fallback policy) for now; a public catalog page is a later UI choice | |
| VA-D-160 | HybridCache (in memory) holds the active catalog for Phase 3; the import invalidates it. Read endpoints use the database | |
| VA-D-161 | `AGENTS.md` (Conventions): never create a `git worktree` whose `node_modules` or other folders are links to the main checkout; measure and test in the normal checkout | Owner request from Brief #10's close-out |

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-162 | The manifest's `"ETF"` maps to `Vehicle.Etf`; the Api returns `Etf`, like every other enum (`JsonStringEnumConverter`, member names, confirmed in `Program.cs`). The SPA shows "ETF" as a label | Owner |
| VA-D-163 | ADRs changed by a later decision get an "Amendments" section at the end (`<date> — VA-D-xxx: <change> (Brief #n)`) and the status "Accepted, amended"; the ADR text is not rewritten. Applied to ADR-0006 (VA-D-084 moved there from its status line) and ADR-0007 (VA-D-155); the ADR index shows the new status | Owner |
| VA-D-164 | `InstrumentAttributes` (Domain) is a record of plain values (strings, enums, decimals, dates) built only through `Create`, which checks every field with the catalog value objects (`Ticker`, `VanguardFundId`, `ExpenseRatio`, `HttpsUrl`) and `RiskLevel` / `EquityShare`, returning all failures as one `ValidationError` with manifest field names. `Instrument` holds the ticker, the attributes (an EF complex property, one column each), `IsActive`, `LastSnapshotDate` and `xmin` (shadow property) | Same storage pattern as `ProfileSnapshot`; plain values keep filters and sorts translatable |
| VA-D-165 | `updated` counts instruments whose attributes changed (record equality), not every instrument listed again; `LastSnapshotDate` moves for every listed instrument. A same or older snapshot date is a no-op (no row written, nothing saved), but the manifest is still validated; `catalog_snapshots.snapshot_date` is unique | Restart changes nothing, not even `xmin` (tested) |
| VA-D-166 | `GET /api/v1/instruments` returns `InstrumentPage`: the `PagedResponse` fields plus `snapshotDate`, `attribution` and `disclaimer`, because `PagedResponse<T>` has no room for them. Filters `assetClass` (exact enum name), `maxRiskLevel` (1–5), `active` (default true; false lists inactive ones); sort `ticker` (default), `expenseRatio`, `riskLevel`, `-` for descending, ticker tie-breaker in the same direction (repo paging convention) | Brief said `PagedResponse<InstrumentSummary>` |
| VA-D-167 | `GET /api/v1/instruments/{ticker}` returns `InstrumentDetail`, active or not; `snapshotDate` and the attribution date are the instrument's last snapshot; `minimumHorizonYears` from `CatalogPolicies.Current`. A malformed or lower-case ticker is 404 `Instrument.NotFound` (no case folding) | |
| VA-D-168 | Manifest DTOs (`CatalogManifest`, `ManifestInstrument`) are plain records in Application with enums as strings, so an unknown value is a field error. `CatalogManifestReader` (Infrastructure) is strict by options only: exact camelCase, unknown properties rejected, numbers not from strings, nullable annotations and required constructor parameters respected; only `$comment` and `fieldNotes` are removed first. New architecture rule: Application does not depend on `System.Text.Json.Serialization` (shown failing with a temporary `JsonPropertyName`) | |
| VA-D-169 | Embedded resources are named `VestAlign.Catalog.<file name>`; the newest by the date in the name is loaded and its `snapshotDate` must equal that date. The import runs through `ICatalogManifestSource`, which tests replace with a synthetic manifest | |
| VA-D-170 | Startup log lines: `Catalog snapshot {SnapshotDate:yyyy-MM-dd} imported: {Added} added, {Updated} updated, {Deactivated} deactivated` or `Catalog is current at snapshot {SnapshotDate:yyyy-MM-dd}`; a failure throws with field names and codes only | ISO date fixed after the first live run printed `12/05/2026` |
| VA-D-171 | `HybridCatalogCache`: key `catalog:active:<snapshot date>`, tag `catalog`; `InvalidateAsync` removes the tag. Registered with `AddHybridCache()` in Infrastructure | |
| VA-D-172 | The catalog is shared reference data, not user-owned: no `owner_id`, no ownership-isolation test. The HTTP tests use a signed-in but unprovisioned user, since the catalog needs a token, not a user row | Definition of done adapted |

### Verified locally
- `dotnet build` 0 warnings; `dotnet format --verify-no-changes` clean; `dotnet test` 469 passed: Domain 219 (+57),
  Application 94 (+35), Architecture 8 (one rule extended), AppHost 14, Api integration 134 (+24: catalog HTTP 13,
  startup import 5, cache 1, manifest reader 5; the concurrent-start test also asserts one snapshot and 37
  instruments).
- `-StartAspire -DevAuth` on an empty volume: `Catalog snapshot 2026-12-05 imported: 37 added, 0 updated, 0
  deactivated` (date format from the test after the ISO fix); restart: `Database migrated: 0 pending migration(s)
  applied`, `Catalog is current at snapshot 2026-12-05`.
- Live calls with a dev token: `VBIAX` expense 0.07, risk 3, equity share 60, `ModerateAllocation`, minimum horizon 5;
  `VTHRX` target year 2030, minimum horizon null; `VTI` `Etf`, minimum investment 0, risk 4, minimum horizon 5; list
  total 37 with the attribution line; no token 401.
- No package changes (`Microsoft.Extensions.Caching.Hybrid` was already pinned in CPM). No frontend changes. Not
  verified: CI on the PR.

### Deviations
- The list response is `InstrumentPage`, not `PagedResponse<InstrumentSummary>` (VA-D-166).
- The Application read side (queries, handlers, validator, response records) went into the importer commit, not the
  endpoints commit.
- One extra commit: `fix: log the catalog snapshot date in ISO format` (VA-D-170).
- ADR-0006 and ADR-0007 got "Amendments" sections and the ADR index shows "Accepted, amended" (VA-D-163, owner).

### Risks and flags
- VA-R-020: an instrument the import deactivated (missing from a snapshot) stays inactive when a later snapshot lists
  it again, because the import cannot tell its own deactivation from an admin's. Brief #13 should either record who
  deactivated or let the admin reactivate it.
- VA-R-021: the HybridCache is per Api instance; an admin change in #13 invalidates only the instance that made it.
  Fine for one instance on the VPS; revisit if the Api is scaled out.
- Decimal columns return their scale (`numeric(6,4)`, `numeric(5,2)`), so JSON may carry `0.0700` and `60.00`; same
  values, the SPA formats them.

### Open questions
None open.

### Next step
Owner: push `feat/catalog-model`, open the PR, merge. Then Brief #12 (prospectus ingestion).

## Delta 2026-12-06 (Brief #10 execution: questionnaire, result, history and methodology pages)

Brief #10 executed on `feat/questionnaire-ui`: `GET /api/v1/methodology`, the `/meta` policy version fix, typed API
clients and reason texts, the questionnaire, result, history and public methodology pages, the home profile line and
header link, and Playwright end-to-end tests with axe checks. Phase 1 (risk profile) is done. Owner approved the plan
with option A for the methodology wording and asked for the `/meta` fix in this brief.

### Planning decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-139 | Methodology from the API: `GET /api/v1/methodology` (anonymous, rate policy `anonymous`, `Cache-Control: public, max-age=3600`) returns the current policy: questions with option codes and points, level bands, caps (reason code, question, option, maximum level), profile parameters, the scoring numbers and the disclaimer. The SPA renders it as-is; no rule is duplicated in the SPA | Integration test compares every value with `SuitabilityPolicies.Current` |
| VA-D-140 | Option A (owner): the methodology response also carries the wording (section titles, question texts, option labels) from `QuestionnaireText.V1`, because `GET /questionnaire` needs a signed-in user and the methodology page is public. The questionnaire still never returns points (VA-D-123 unchanged) | Brief #10 said "wording from the questionnaire endpoint"; that would 401 for signed-out visitors |
| VA-D-141 | Reason-code texts live in the SPA (`core/suitability/reason-text.ts`): the Brief #10 table, one sentence per profile, cap, notice and binding axis. An unknown code renders a neutral fallback (`Object.hasOwn`, so `toString` is unknown too) and never breaks a page. A spec fails when a code in the methodology fixture has no text; `methodology.e2e.ts` checks the live page shows no fallback | |
| VA-D-142 | One questionnaire page with two sections (no wizard) | |
| VA-D-143 | E2E runs locally against `-StartAspire -DevAuth`, not in CI (FinGuard D-99); CI keeps Vitest | `docs/dev-environment.md` |
| VA-D-144 | `/meta` fix (owner): `suitabilityPolicyVersion` is `SuitabilityPolicies.Current.Version` as an integer (was `string?` and always `null`); closes the Brief #9 flag | Unit and integration tests assert the version |

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-145 | Methodology `scoring`: `axisMaximumPoints` 20, `scoreMultiplier` 5 (`RiskScore.Max / AxisMaximumPoints`), `scoreMaximum` 100, `noticeLevelGap` 2 (`SuitabilityScorer.NoticeLevelGap`), so the "how scores are computed" text takes its numbers from the API | |
| VA-D-146 | API clients use `httpResource` for reads (`questionnaire()`, `assessment(id)`, `current(enabled)`, `list(params)`, `methodology()`) and a promise for `submit`. `current` sends nothing while signed out, so home never triggers a 401 sign-out | |
| VA-D-147 | Questionnaire form: a `FormRecord<FormControl<string \| null>>` rebuilt from each loaded questionnaire, keeping answers whose option codes still exist. The error summary (`role="alert"`, focused, `tabindex="-1"`) appears on submit and updates as questions are answered; each link focuses the selected or first radio of its question; each unanswered question has a "Select an answer." text referenced by `aria-describedby`. Submit uses `disabledInteractive` (`aria-disabled`) while sending and ignores clicks then. 409 `Assessment.PolicyOutdated` reloads the questionnaire and shows "The questionnaire was updated. Please review your answers." | |
| VA-D-148 | Result page: native `<meter>` per axis with a `label`, `aria-valuetext` "85 of 100, Aggressive growth" and the same text visible ("85 of 100 · Aggressive growth"). "Highest fund risk level: N of 5" uses the fixed 1–5 Vanguard scale; the target share is shown as returned (`40%`). "Your answers" is a `mat-expansion-panel` with wording from the questionnaire (codes shown if a wording is missing). 404 shows "Assessment not found" | |
| VA-D-149 | History: `mat-table` with server paging (`page`, `pageSize` 20, `hidePageSize`) and server sort on the date only (`-completedAt` default, `completedAt` ascending; a sort change goes back to page 1). Row links open `/assessments/:id` | VA-D-129 |
| VA-D-150 | Routes: `/assessment`, `/assessments`, `/assessments/:id` add `authGuard` under the existing `provisionedGuard` parent (signed-out visitors go to `/login?returnUrl=…`); `/methodology` is public. The footer's placeholder anchor became a router link; the header shows "My assessments" when signed in and wraps at 320 px | |
| VA-D-151 | Playwright: `playwright.config.ts` adapted from FinGuard (no `webServer`, `E2E_BASE_URL`, `@screenshots` excluded unless `E2E_SCREENSHOTS`), one worker because the flows share two development users and one database. `e2e/support.ts` fixtures fail a test on a request to another origin or on any app line in the browser console (Vite's client, Angular's dev banner and the browser's own line for an expected 4xx are ignored), so answers can never be logged there | |
| VA-D-152 | axe (`@axe-core/playwright`, tags `wcag2a`, `wcag2aa`, `wcag21a`, `wcag21aa`, `wcag22aa`) runs in light and dark on methodology, home, the questionnaire, the questionnaire with errors and a result; serious or critical violations fail. It found the error-summary links below the WCAG 2.2 24 px target size; fixed by giving each link a 24 px line box with row spacing | `fix:` commit |
| VA-D-153 | Colour: no new tokens. New text pairs use existing ones: `--mat-sys-error` on the surface (field errors, error summary), `--mat-sys-on-surface-variant` (secondary text) and `--va-note-fg` on `--va-note-bg` (notice, disclaimer; ratios in the Brief #3 delta). axe `color-contrast` passed for all of them in both themes, the error state included; individual ratios were not computed | |
| VA-D-154 | Test data for specs lives in `src/testing/suitability-fixtures.ts` (methodology v1, questionnaire v1, P03 answers and result), not a spec file, so Vitest does not treat it as a suite | |

### Verified locally
- `dotnet build` 0 warnings; `dotnet format --verify-no-changes` clean; `dotnet test` 353 passed: Domain 162,
  Application 59 (`/meta` test updated), Architecture 8, AppHost 14, Api integration 110 (3 new: methodology content,
  anonymous 200 with `Cache-Control`, OpenAPI; `/meta` test updated).
- Vitest 161 passed (127 before; 34 new: reason texts 5, questionnaire 6, result 6, history 5, methodology 4, home 3
  with the "Available soon" case removed, routes 4, header 1, footer 1); `pnpm lint` clean (now also `e2e/` and `playwright.config.ts`);
  `pnpm build` passes with one budget warning (below).
- `-StartAspire -DevAuth`, `E2E_BASE_URL=http://localhost:4200`: `pnpm e2e` 9 passed, twice in a row after the last
  change (11.9 s and 13.8 s): questionnaire 3 (P03 incl. cap and notice sentences, error summary, keyboard only), history
  2, ownership 1, methodology 1, a11y 2 (axe in both themes with no serious or critical violations; 320 px without
  horizontal overflow for the questionnaire and a result). Screenshots run: 1 passed, four images in `docs/images/`.
- Live checks: `GET /api/v1/methodology` 200 with `cache-control: public, max-age=3600`; `GET /api/v1/meta` returns
  `"suitabilityPolicyVersion":1`.
- Resolved versions: `@playwright/test` 1.65.2 (already pinned, latest stable), `@axe-core/playwright` 4.14.1 (new,
  exact). No NuGet changes. Not verified: CI on the PR.

### Deviations
- Two extra commits beyond the brief's plan: `fix: report the current suitability policy version in /meta` (owner
  request) and `fix: give the error summary links a 24 px target size` (found by axe). Docs got their own commit
  before this delta.
- The methodology response carries the wording (VA-D-140) instead of the SPA reading the questionnaire endpoint.
- A local tooling slip while measuring the bundle: removing a temporary `git worktree` whose `node_modules` was a
  junction deleted files in the real `node_modules`; `pnpm install --frozen-lockfile --force` restored it and every
  check was rerun afterwards. Nothing in the repo was affected.

### Risks and flags
- VA-R-019: the initial bundle is 507.35 kB raw (124 kB transfer), over the 500 kB warning budget (error at 1 MB); it
  was 444 kB on `main`. The growth is spread over Angular core, common, CDK overlay and RxJS modules that the new lazy
  pages share with the shell, not one import. Options: raise the warning budget, or trim later (Phase 5).
- The development database keeps the E2E assessments of `investor` and `admin`; assertions only look at the newest
  rows, so reruns stay green.

### Open questions
None open.

### Next step
Owner: push `feat/questionnaire-ui`, open the PR, merge. Then Phase 2 (instrument catalog).

## Delta 2026-12-06 (Brief #9 execution: assessments API)

Brief #9 executed on `feat/assessments-api`: the `Assessment` aggregate, questionnaire wording v1, paging building
blocks, the submit/current/detail/history use cases, migration `AddAssessments`, the questionnaire and assessment
endpoints, and the DbContext domain event hook test (closes VA-D-071). Owner approved the plan and both open choices
(VA-D-129, VA-D-130), adding the stable tie-breaker.

### Planning decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-122 | Wording lives in Application: `Features/Questionnaire/QuestionnaireText.V1`, keyed by policy version and codes, with section titles per `Axis`. A unit test fails when a policy code has no text or a text has no code | VA-D-113 |
| VA-D-123 | `GET /api/v1/questionnaire` never returns points. The rules are published on the methodology page (#10), so users answer what is true rather than what scores higher | Integration test: no property name contains "point" |
| VA-D-124 | Submission is one request with all answers; no drafts, no edits. A new submission creates a new immutable assessment; the latest one is the current profile | Baseline 3.3 |
| VA-D-125 | The request carries `policyVersion`; any version other than the current one is 409 `Assessment.PolicyOutdated` (the client reloads the questionnaire) | |
| VA-D-126 | Responses carry codes, not sentences: profile, level, axis and horizon names, cap and notice reason codes; the SPA renders them (#10). Every assessment response includes `disclaimer` | Enums serialized as names by one `JsonStringEnumConverter` in `ConfigureHttpJsonOptions` |
| VA-D-127 | Another user's assessment is 404 `Assessment.NotFound`, never 403 (no existence leak) | Ownership integration test |
| VA-D-128 | Submitting as a user who is not provisioned is 403 `User.NotProvisioned`: same code and message as the 404 of `GET /me`, type `Forbidden` (`SubmitAssessmentCommandHandler.NotProvisioned`) | The SPA always calls `POST /me` first |

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-129 | History sort whitelist: `completedAt` (oldest first) and `-completedAt` (newest first, the default); a leading `-` means descending. Every list orders by the sort field, then by id in the same direction, so pages never repeat or skip items when timestamps are equal. Anything else is 400 `Paging.SortInvalid` | Owner decision. Tested with a frozen clock: 12 assessments with one `completedAt` page by id without repeats or gaps, ascending is the exact reverse |
| VA-D-130 | Reads by a user who is not provisioned return no data instead of 403: `current` is 404 `Assessment.NoneCompleted`, `{id}` is 404 `Assessment.NotFound`, the list is an empty page. Only `POST /assessments` is 403 | Owner decision |
| VA-D-131 | The policy version check wins over answer validation: the validator skips the answer checks for another version, so the handler answers 409 instead of 400 | |
| VA-D-132 | Request validation: a question answered more than once is one `Answers.Duplicate` on `answers.<code>`; a malformed question code is `Answers.UnknownQuestion` on `answers[<index>].questionCode` (field names never echo a malformed code); a malformed option is `Answers.UnknownOption` on its question, not also `Answers.Missing`; then the `AnswerSet` checks (VA-D-119). A missing `answers` array counts as empty | |
| VA-D-133 | `Assessment` (`VestAlign.Domain/Assessments/`): `AssessmentId` (v7 GUID), `OwnerId`, `PolicyVersion`, `Answers` (`AnswerSnapshot(QuestionCode, OptionCode)` strings in policy order), `Profile` (`ProfileSnapshot`: profile, scores, binding axis, horizon band, plus `ProfileDetails`: the three levels, applied caps, notices, max instrument risk, target equity share), `CompletedAt`. `Complete` raises `AssessmentCompleted(AssessmentId, OwnerId)`; no mutators | |
| VA-D-134 | Table `vestalign.assessments`: `profile`, `binding_axis`, `horizon_band` as `varchar(32)` enum names; `capacity_score`, `tolerance_score` integers; `answers` and `result_details` jsonb through System.Text.Json value converters (web defaults, enum names) with reference comparers, the aggregate being immutable; `owner_id` FK to `users` with `ON DELETE CASCADE` (ready for data deletion, #21); index `ix_assessments_owner_id_completed_at (owner_id, completed_at DESC)` | Converters over EF complex JSON mapping: predictable on EF 10 + Npgsql |
| VA-D-135 | `completedAt` is truncated to whole microseconds before it is stored, so the submit response and every later read agree (PostgreSQL keeps microseconds) | Found by the detail-equals-submit integration test |
| VA-D-136 | `PagedRequest(page = 1, pageSize = 20, sort)`: page 1 to `int.MaxValue / 50` (so `Skip` cannot overflow), page size 1 to 50; codes `Paging.PageInvalid`, `Paging.PageSizeInvalid`, `Paging.SortInvalid`. `PagedResponse<T>(items, page, pageSize, totalCount)` | |
| VA-D-137 | Log capture test: an in-memory logger (`AddFakeLogging`) at `Trace` for every category records one full flow (questionnaire, valid and invalid submission, current); no question or option code of four or more characters may appear. Shorter codes (`A`, `NO`, `LT1`) cannot be searched without false hits | |
| VA-D-138 | Event hook (VA-D-071 closed): a test-only `IDomainEventHandler<AssessmentCompleted>` registered by the test factory counts the row over its own connection, proving dispatch happens after the commit; it receives exactly one event per 201 and none on 400 | |

### Verified locally
- `dotnet build` 0 warnings; `dotnet format --verify-no-changes` clean; `dotnet test` 350 passed: Domain 162 (3 new),
  Application 59 (38 new: wording 4, paging 18, submit validator and handler 16), Architecture 8, AppHost 14, Api
  integration 107 (38 new: questionnaire 3, assessments 32 incl. the 12 golden personas, event hook 2, log capture 1).
- `-StartAspire -DevAuth`: dev token, then `POST /me` 200, `GET /questionnaire` 200 (v1, 5 + 5 questions),
  `POST /assessments` 201 with `Location`, `GET current` 200, `GET {id}` 200, `GET ?page=1&pageSize=20&sort=-completedAt`
  200, `policyVersion: 2` 409, the admin dev user reading the investor's id 404. `/scalar` served and the OpenAPI
  document lists the four new routes. The migration applied on startup on the existing development database.
- New package references (versions from CPM, none added): `Microsoft.Extensions.Diagnostics.Testing` and
  `Microsoft.Extensions.TimeProvider.Testing` in `VestAlign.Api.IntegrationTests`. Not verified: CI on the PR.

### Deviations
- Extra commit `fix: store completedAt at database precision` (VA-D-135), between the endpoints and the tests.
- The Scalar flow was exercised with `curl` against the same endpoints and a dev token, not by clicking in Scalar.

### Risks and flags
- `GET /api/v1/meta` still returns `suitabilityPolicyVersion: null` although policy v1 now serves assessments; left
  unchanged (out of scope, its test asserts null). Candidate for Brief #10.

### Open questions
None open.

### Next step
Owner: push `feat/assessments-api`, open the PR, merge. Then Brief #10 (questionnaire and result UI, methodology page).

## Delta 2026-12-06 (chore: Dependabot ignores Node majors)

- VA-D-121: the Dependabot `docker` entry ignores `node` semver-major updates (Node 25 is not LTS; LTS moves are adopted in a dedicated brief, like Angular and .NET); digest, minor and patch updates of `node:24-alpine` still arrive, and the owner closes the Node 25 PR with `@dependabot ignore this major version`.

## Delta 2026-12-06 (Brief #8 execution: suitability domain)

Brief #8 executed on `feat/suitability-domain`: value objects, the policy model, `SuitabilityPolicies.V1`, `AnswerSet`
and `SuitabilityScorer` in `VestAlign.Domain/Suitability/`, with golden personas, boundary tables and property tests.
Phase 1 started. Owner approved the plan and decided the duplicate-answer question (VA-D-116).

### Planning decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-112 | Policies live in code, not in the database: `SuitabilityPolicies.V1` is an immutable object identified by its integer version, which results store. A new version is a new object next to the old one, never an edit | Old assessments stay reproducible; reviewable in PRs, testable, no admin UI. The V1 snapshot test fails on any edit |
| VA-D-113 | The domain holds codes and numbers only. Question and option wording is UI copy outside the domain (Brief #9: English catalog in Application keyed by policy version and codes) | `.claude/rules/suitability-domain.md` |
| VA-D-114 | Applied caps = the triggered caps whose maximum level is below the uncapped capacity level; a triggered cap that changes nothing is not listed. Order: the baseline table order | Two caps with the same maximum below capacity are both listed |
| VA-D-115 | Binding axis: `Capacity` when the capped capacity level is below tolerance, `Tolerance` when tolerance is below it, `Both` when equal | |

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-116 | `AnswerSet.Create` takes `IReadOnlyDictionary<QuestionCode, OptionCode>`, which cannot hold a question twice, so the domain has no duplicate check. Duplicate detection (`Answers.Duplicate`) belongs to the API request validation in Brief #9 | Owner decision; "duplicate" dropped from this brief's acceptance. A null option counts as `Answers.Missing` |
| VA-D-117 | `SuitabilityPolicy.Create` returns `Result<SuitabilityPolicy>` with one `ValidationError` and `Policy.*` field codes: `VersionInvalid`, `DuplicateQuestion`, `DuplicateOption`, `NoOptions`, `PointsOutOfRange`, `QuestionCount`, `AxisMaximum`, `HorizonQuestionInvalid`, `BandsInvalid`, `CapInvalid`, `DuplicateCap`, `ParametersInvalid`. A policy needs a capacity question `C1_HORIZON` whose option codes are `HorizonBand` names; a cap must name a capacity question and one of its options and a `Cap.*` reason code | `V1` throws `InvalidOperationException` if invalid (a programming fault). The policy copies the caller's lists |
| VA-D-118 | `SuitabilityPolicies.Get(version)` fails with `SuitabilityPolicy.NotFound` (`ErrorType.NotFound`); value objects fail with `Suitability.*OutOfRange` / `Suitability.*CodeInvalid` (`ErrorType.Validation`). Codes: upper-case ASCII letters, digits and `_`, starting with a letter, at most 64 characters | Brief #9 decides how an unknown version in a request maps to HTTP |
| VA-D-119 | `AnswerSet` fields are `answers.<question code>`; errors are reported in policy question order, then unknown questions sorted by code. `SuitabilityScorer.Evaluate` throws `ArgumentException` when the answers were validated against another policy version. `SuitabilityResult` compares its lists by value | Determinism test compares two results built from separately created answer sets |
| VA-D-120 | `HorizonBand` is an enum whose members are the `C1_HORIZON` option codes; `LowerBoundYears`/`UpperBoundYears` are C# 14 extension properties (`UpperBoundYears` is `null` for `GT20`). `EquityShare` holds a `decimal` percent | Suitability-domain rule: `decimal` for shares |

### Verified locally
- `dotnet build` 0 warnings; `dotnet format --verify-no-changes` clean; `dotnet test` 271 passed (126 new in
  `VestAlign.Domain.UnitTests/Suitability/`: value objects 32, policy validation 23, V1 snapshot 8, `AnswerSet` 9,
  scorer boundaries and caps 39, golden personas 13, properties 2). Architecture tests 8 passed.
- All 12 golden personas match the brief table. The property test evaluates 10 000 answer sets (seed `20261206`).
- Mutation check: dropping the "cap below capacity" condition fails 7 tests; changing the notice to `>` fails 5.
- No new packages. Not verified: CI on the PR.

### Deviations
- VA-D-116 (owner): no duplicate-answer check in the domain.
- Unit tests for value objects, the policy and `AnswerSet` are in their feature commits; the test commit holds the
  personas, boundary tables and property tests.

### Risks and flags
None new.

### Open questions
None open.

### Next step
Owner: push `feat/suitability-domain`, open the PR, merge. Then `chore/dependabot-node-majors` (ignore Node majors in
the `docker` ecosystem; owner closes the Node 25 PR with `@dependabot ignore this major version`) and Brief #9.

## Delta 2026-12-06 (Brief #7 execution: Compose readiness)

Brief #7 executed on `feat/compose-readiness`: `Deploy:Target`, the Compose publish, the api SDK container, the nginx
web entry container, `deploy/compose/`, compose-smoke, actionlint, `images.yml` and ADR-0008. Phase 0 is done. Owner
approved the plan and decided the two conflicts found in preflight (VA-D-101, VA-D-102).

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-101 | Api base image `mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra@sha256:34effe1dcde0312696c4d45bcb8782f8b3f8dbc7b05510e4c80b3d7ba23252b6` (as FinGuard), not `aspnet:10.0`; no shell, so container health is checked through web or the smoke script | Owner decision; deviation from the brief. Image 176 MB, uid 1654 |
| VA-D-102 | `AspireVersion` back to 17.0.0: Dependabot PR #5 had moved it to 17.0.1 against VA-D-033. Dependabot ignores `Aspire.*` until the coordinated bump of VestAlign, FinGuard and the CLI before the joint V1 brief (comment in `dependabot.yml`) | Owner decision; VA-R-008. `-StartAspire` checked after the revert: `/health`, `/alive` and web 200 |
| VA-D-103 | `Deploy:Target` is trimmed and case-insensitive; unset or empty = `local`; `compose` only in publish mode; anything else fails with "Deploy:Target must be 'local' or 'compose'". In `compose` the Entra parameters are always added; PostgreSQL and the Angular dev server exist only in `local` | ADR-0008. FinGuard requires the value in publish mode; VestAlign keeps `local` as the default the brief asks for |
| VA-D-104 | The generated `docker-compose.yaml` publishes no host port for either service (`expose: 8080` only); `compose.local.yml` adds `${WEB_PORT:-8080}:8080` to web | Brief task 4. FinGuard D-462 publishes web's port in the generated file |
| VA-D-105 | Web entry: `AUTH_MODE` accepts `entra` only; `ENTRA_REDIRECT_URI` is required (the SPA requires `redirectUri`, VA-D-095); `index.html` and the SPA fallback `no-store` (FinGuard: `no-cache`); no HSTS; `VESTALIGN_CONFIG_DIR`/`VESTALIGN_NGINX_CONF_DIR` move the script's outputs for its test only | Images: `node:24-alpine@sha256:c20202e3…` (build), `nginxinc/nginx-unprivileged:stable-alpine@sha256:f5116ed4…` (nginx 1.30.6, runtime). Web image 61 MB, uid 101 |
| VA-D-106 | Kestrel's 10 MB body limit is set in code (`builder.WebHost.ConfigureKestrel`): `Kestrel:Limits:MaxRequestBodySize` in `appsettings.json` is not bound (the 413 test failed with it). The test runs real Kestrel (`WebApplicationFactory.UseKestrel(0)`) against a test-only `/test/body` route; 10 MB → 204, 10 MB + 1 → 413 | TestServer does not enforce the limit |
| VA-D-107 | "`VESTALIGN_DB_CONNECTION_STRING` maps to the connection" is tested on the committed `docker-compose.yaml` (AppHost test: `ConnectionStrings__vestalign: "${VESTALIGN_DB_CONNECTION_STRING}"`, no `ports:`, no PostgreSQL) and end to end by compose-smoke (`/health` checks the database) | The mapping lives in the Compose file, not in the Api; the brief listed it under integration tests |
| VA-D-108 | compose-smoke's spoofing check: with `RateLimiting__AnonymousPerMinute=2` the global limiter allows two anonymous requests per client address; `GET /api/v1/meta` (200) and `GET /api/v1/me` (401) use them, and a third request with a spoofed `X-Forwarded-For` is 429 | `/health` and `/alive` are exempt; static files are served by nginx |
| VA-D-109 | The semantic search ADR (VA-D-025..031) becomes ADR-0009; ADR-0008 is the Compose deployment shape | Supersedes the ADR number in the session 2 delta |
| VA-D-111 | The body limit test sends `Expect: 100-continue` with a known `Content-Length`, so Kestrel rejects an oversized body from its headers before the client uploads it; the 413 case also asserts the ProblemDetails body; the at-limit case (10 485 760 bytes → 204) stays | Cause of the first CI failure: Kestrel answered 413 and closed the connection while the client was still uploading 10 MB + 1, so on Linux the client failed with `HttpRequestException` → `IOException: Broken pipe` before it read the response. The Api was correct; the test was racy. Amends VA-D-106's test |
| VA-D-110 | CI: `hygiene` runs actionlint (`rhysd/actionlint@sha256:b1934ee5…`, 1.7.12) and `40-vestalign-config.test.sh`; new `compose-smoke` job; `ci-gate` needs it. `images.yml` is FinGuard's with the names changed (guards unchanged). Dependabot `docker` ecosystem for `src/frontend/vestalign-web`, monthly, group `web-base-images` | VA-D-036 |

### Verified locally
- `dotnet format --verify-no-changes`; `dotnet build -c Release` 0 warnings; `dotnet test -c Release` 145 passed
  (5 new AppHost tests, 2 new integration tests).
- First CI run: `backend` failed on the 413 case with a broken pipe (VA-D-111). After the fix, `BodyLimitTests` passed
  20 of 20 runs on Windows and 20 of 20 in a Linux SDK container (`mcr.microsoft.com/dotnet/sdk:10.0`, WSL2 kernel),
  where the old test failed 5 of 5 with `Broken pipe`. CI on `ubuntu-latest` is the real check.
- `scripts/compose-publish.ps1` run twice: no diff; no PostgreSQL service and no `ports:` in the output.
- `scripts/compose-smoke.ps1`: green four times (nine checks each), `compose stack down: yes` each time. Api memory
  (`docker stats`) 58.84, 58.11 and 58.62 MiB in three runs (the fourth run's figure was not captured).
- `docker image inspect`: `vestalign-web:smoke` user 101, 60.9 MB; `vestalign-api:smoke` user 1654, 175.8 MB.
- Web container without `ENTRA_CLIENT_ID`: exits 1 with `vestalign-web: ENTRA_CLIENT_ID is required.`
- `40-vestalign-config.test.sh`: 10 passed. actionlint: clean.
- No tenant id, client id or secret in the diff (placeholder `00000000-…` ids only). Not verified: CI on the PR and
  `images.yml` (runs after the merge).

### Deviations
- VA-D-101 (owner), VA-D-102 (owner), VA-D-103, VA-D-104 (as the brief, unlike FinGuard), VA-D-105, VA-D-106, VA-D-107,
  VA-D-111.
- The Aspire revert and the Dependabot ignore rule are in the "select the publish target" commit.

### Risks and flags
| ID | Risk | Mitigation |
| --- | --- | --- |
| VA-R-016 | The api trusts forwarded headers from the whole Compose subnet `10.90.0.0/24`. If the shared proxy joins that network it can reach the api directly with headers the api trusts (automated security review finding) | Joint V1 brief: attach the proxy to web only through a separate network, or narrow the api to web's fixed address (`KnownProxies`). ADR-0008 consequences |
| VA-R-017 | Dependabot does not update the api's `ContainerBaseImage` or the PostgreSQL digest in `PostgresImage.cs`/`compose.local.yml` | Manual refresh, `docs/dev-environment.md` |
| VA-R-018 | `images.yml` has only been linted; its first run is after the merge | Owner checks both GHCR packages and links them to the repository |

### Open questions
None open.

### Next step
Owner: push `feat/compose-readiness`, open the PR, merge; check the two GHCR packages after `images` runs. Then Phase 1.

## Delta 2026-12-06 (Brief #6 execution: identity)

Brief #6 executed on `feat/identity`: Entra External ID authentication, the development token issuer, the `users`
table, `POST`/`GET /api/v1/me`, per-user rate limiting, and sign-in with MSAL + PKCE or the dev provider in the SPA.
Owner approved the plan, answered that the `Catalog.Admin` role and the default Application ID URI are in place, and
asked for VA-D-084 plus an amendment line under ADR-0006's status.

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-084 | The user row is created by an idempotent `POST /api/v1/me` (201 with `Location` when created, 200 when it exists); `GET /api/v1/me` only reads and answers 404 `User.NotProvisioned` before that | Amends ADR-0006 ("created on first `GET /api/v1/me`"); a line under its status points here. A GET with side effects was the alternative |
| VA-D-085 | `User` aggregate (`VestAlign.Domain/Users`): `UserId` (record struct over a Version 7 Guid), `ExternalIdentity(Issuer, Subject)` with `Subject` = the token's `oid`, `CreatedAt`. `ExternalIdentity.Create` rejects blank values, whitespace or control characters and more than 256 characters (`User.IssuerInvalid`, `User.SubjectInvalid`). No name, email or other claim is stored; no domain events | Mapped as an owned type into `vestalign.users (id, issuer, subject, created_at)`, unique index `ux_users_issuer_subject`; migration `AddUsers` |
| VA-D-086 | First sign-in races are handled with `INSERT ... ON CONFLICT (issuer, subject) DO NOTHING` (`IUserRepository.AddIfAbsentAsync`, written at once, outside the unit of work); "not inserted" re-reads the winning row | The brief said "unique violation → read the existing row"; ON CONFLICT gives the same outcome without an exception escaping `SaveChanges`. Tested with 8 concurrent first calls: one 201, one row |
| VA-D-087 | `ICurrentUser` = `IsAuthenticated`, `ExternalIdentity?`, `IsCatalogAdmin` and `Task<UserId?> GetUserIdAsync(ct)` (looked up once per request, a found id is cached). Implemented by `HttpCurrentUser` in Infrastructure from `iss`, `oid`, `roles` (`MapInboundClaims = false`) | The brief named a lazy `UserId` property; a property cannot await the lookup. The old `Guid Id` had no callers |
| VA-D-088 | `IUserReadService.GetCurrentAsync()` takes the owner from `ICurrentUser` (no id parameter), like every read service (backend rule) | The brief wrote "by id"; same result, owner never from the caller |
| VA-D-089 | Authentication copied from FinGuard (D-370, D-379): JwtBearer with `Authentication:Schemes:Bearer:Authority`/`Audience`, audience set explicitly, whitespace in either fails the start, `access_as_user` fixed in code in the fallback policy `ApiUser`; `CatalogAdmin` = `ApiUser` + claim `roles` = `Catalog.Admin`. Without an authority: Development runs the development issuer, every other environment refuses to start | `VestAlign.Api/Authentication/`. Middleware order: authentication, rate limiter, authorization |
| VA-D-090 | Development issuer: HMAC key per process, users `investor` (`oid` `…d001`) and `admin` (`oid` `…d002`, role `Catalog.Admin`) with fixed object ids so restarts reuse the rows; tokens carry `sub`, `oid`, `scp`, `roles`. `POST /dev/token` is anonymous, policy `anonymous`, mapped only while the issuer runs; the dev proxy forwards `/dev/token` | |
| VA-D-091 | `UnmatchedRouteResultHandler` (`IAuthorizationMiddlewareResultHandler`): a request that matched no endpoint, or routing's metadata-less 405 endpoint, skips the fallback policy's challenge, so unknown paths stay 404 and wrong methods 405, and `/dev/token` outside Development is 404 as the brief's acceptance asks | FinGuard answered 401 there. Every mapped endpoint is authorized as before; the Api serves nothing outside endpoints |
| VA-D-092 | AppHost: Entra parameters (`entra-tenant-id`, `entra-tenant-subdomain`, `entra-api-client-id` from `Entra:*`, trimmed) and the Api's `Authentication__Schemes__Bearer__*` variables only when `Entra:TenantId` is non-blank; a blank one (as `-DevAuth` sets) means dev auth. Compose/publish requirements stay for Brief #7 | Values live in the Aspire secret store (`aspire secret set`), never in the repo |
| VA-D-093 | Rate limiting per `RequestPartition`: signed-in requests are charged to `user:` + SHA-256 of `iss` + `oid` (or `sub`), anonymous ones to `ip:` + client IP. The global limiter uses `ReadsPerMinute` for users and `AnonymousPerMinute` for IPs; `reads`, `assessments`, `uploads` partition per user; `anonymous` stays per IP. The key is never logged | Replaces the `shortcut:` in `RateLimitingSetup` (VA-D-079). Tested: user A at its limit does not limit user B on the same IP |
| VA-D-094 | OpenAPI: `Bearer` HTTP scheme in components; an operation transformer adds the requirement to every operation not marked anonymous. Scalar: call `POST /dev/token`, paste `accessToken` (AGENTS.md) | |
| VA-D-095 | SPA: `runtime-config.json` requires `auth` (`{ "mode": "dev" }` committed; `entra` with `clientId`, `authority`, `apiScope`, `redirectUri`, all required, https or http://localhost, no whitespace; unknown keys at any level fail the start). `core/auth`, `core/http`, `core/api/api-base.ts` copied from FinGuard (D-376, D-390, D-394); MSAL is a lazy chunk loaded only in entra mode | `redirectUri` is required instead of FinGuard's page-origin default (D-397): one less code path; Brief #7 writes it |
| VA-D-096 | `provisionedGuard` runs as `canActivateChild` on the public pages: signed out → pass; signed in → `MeApi.provision()` (GET, then POST on `User.NotProvisioned`), cached in a signal until sign-out; 401 → `/login`, other errors → `/error`. Home stays public | The brief did not say where it runs; on the public parent route the first page after sign-in provisions the user, which the acceptance needs |
| VA-D-097 | Header: "Sign in" link or "Sign out" button, and a "Catalog admin" text badge from `MeApi.current().isCatalogAdmin`. Badge colours `--mat-sys-on-secondary-container` on `--mat-sys-secondary-container`: 7.25:1 in dark and in light (measured in Chrome) | Text, not colour alone |
| VA-D-098 | Packages: `@azure/msal-browser` 5.31.0 (npm `latest`, exact pin); `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.15 (already in CPM) referenced by the Api; `Microsoft.Extensions.TimeProvider.Testing` (already in CPM) added to Application.UnitTests; Infrastructure gets the `Microsoft.AspNetCore.App` framework reference for `IHttpContextAccessor` | |
| VA-D-099 | Test-only endpoints for the auth tests (`/test/auth/user`, `/test/auth/admin` with `CatalogAdmin`) run in their own routing branch added by an `IStartupFilter` ahead of the Api pipeline, with the Api's scheme and policies | Minimal hosting does not expose its route builder to startup filters |
| VA-D-100 | Architecture: Application must not depend on `System.Security.Claims` (added to the layer rule); `ICurrentUser` implementations must live in Infrastructure. Both shown failing with a temporary `ApiCurrentUser` in the Api and a `ClaimsPrincipal` helper in Application, then removed | |

### Verified locally
- `dotnet format --verify-no-changes`, `dotnet build -c Release` (0 warnings), `dotnet test -c Release`: 138 passed
  (Docker Desktop). SPA: `pnpm lint`, `pnpm test` 127 passed, `pnpm build` (MSAL in the lazy `entra-auth-provider`
  chunk).
- `-StartAspire -DevAuth`: `/health`, `/alive`, `/api/v1/meta` 200; `/api/v1/me` without a token 401; unknown route
  404; dev token → `GET /api/v1/me` 404 `User.NotProvisioned`. In Chrome: signed out shows "Sign in"; investor →
  "Sign out", no badge, one `users` row; sign out, admin → "Catalog admin" badge.
- `-StartAspire` with the Entra values in the Aspire secret store: `/dev/token` 404, `/api/v1/me` 401; "Sign in"
  redirects to `vestalignid.ciamlogin.com` with the web client id, scope `api://<api-client-id>/access_as_user` and
  PKCE (S256). No code was entered.
- `git grep` for the tenant id, both client ids and the subdomain host: no match in the diff.
- Owner verified: real sign-in with email OTP at `http://localhost:4200`; after assigning `Catalog.Admin` to the end
  user the sign-up created (GUID-shaped UPN, name `unknown`, not the admin-center account) and signing in again, the
  token carries `roles: ["Catalog.Admin"]` and `/api/v1/me` returns `isCatalogAdmin: true`. Runbook Part A step 7
  records both notes. Not verified: CI on the PR.
- First CI run failed: `pnpm test` reported 127 passed and 1 unhandled error (NG04002, no route `login`) from
  `app.spec.ts`, where the sign-out test navigates to `/login` on an empty router. Fixed in the spec with a `login`
  stub route and an awaited navigation; reproduced and fixed locally with `CI=true pnpm test` (exit 0). Other
  `provideRouter([])` specs stub `navigateByUrl` or never navigate.

### Deviations
- VA-D-084 (approved), VA-D-086, VA-D-087, VA-D-088, VA-D-091, VA-D-095 (`redirectUri` required), VA-D-096, VA-D-099.
- The Infrastructure part (migration, repository, read service, `HttpCurrentUser`) is in the "user aggregate" commit;
  the brief's commit plan had no separate infrastructure commit.

### Risks and flags
| ID | Risk | Mitigation |
| --- | --- | --- |
| VA-R-014 | `AddIfAbsentAsync` writes outside the unit of work: if a later step of the same command failed, the user row would stay | `EnsureCurrentUser` has no later step; a future command that provisions and does more must not reuse it |
| VA-R-015 | A newly assigned `Catalog.Admin` role shows only after a new token, and `MeApi` caches `/me` per session | Runbook: sign out and in again |

### Open questions
| ID | Question | Default if unanswered |
| --- | --- | --- |
| VA-Q-001 | Closed: the `Catalog.Admin` role exists; it must be assigned to the end user created by the first email-OTP sign-in, not to the admin-center account (owner check, runbook Part A step 7) | |

### Next step
Owner: push `feat/identity`, open the PR, merge; then Brief #7.

## Delta 2026-12-06 (Brief #5 execution: building blocks)

Brief #5 executed on `feat/building-blocks`: `Result`/`Error`, the custom mediator with logging, validation and
unit-of-work behaviors, domain events, startup migrations under an advisory lock, ProblemDetails for results,
exceptions and status codes, forwarded headers, rate limiting and `GET /api/v1/meta`. Owner approved the plan with
changes (no migration switch, forwarded-headers test under the platform switch, one connection for the lock, rule 7 by
inheritance only, VA-D-066 and VA-D-071 recorded here).

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-065 | `Result`, `Result<T>`, `Error(Code, Message, Type)` and `ErrorType` (Validation, NotFound, Conflict, Unauthorized, Forbidden, PreconditionFailed, PreconditionRequired) in `VestAlign.Domain/Common`, copied from FinGuard's BuildingBlocks with its implicit conversions | `Error` is an unsealed record so `ValidationError` can derive from it |
| VA-D-066 | Validation failures are one `ValidationError : Error` (code `Validation.Failed`) carrying `IReadOnlyList<FieldError(Field, Code, Message)>`; `Result` exposes a single `Error`, not an `Errors` list | Deviation from the brief ("`Errors` list for validation"), approved: one error channel. Equality compares the field errors |
| VA-D-067 | Mediator: `IRequest<T>` (base of `ICommand<T>`/`IQuery<T>`, every `T : Result`), `ISender.Send`, `Sender` with one closed dispatcher per request type built by `MakeGenericType` and cached. Behaviors registered in order Logging, Validation, UnitOfWork; the first registered runs outermost. The pipeline delegate is `PipelineStep<T>` (parameter `nextStep`) | CA1711 and CA1716 reject `RequestHandlerDelegate` and `next`. `IRequest<T>` is not in ADR-0003's list; it lets `ISender` take one parameter type |
| VA-D-068 | `ValidationBehavior` builds the failed `TResponse` through the response type's own static `Failure(Error)`, bound once per type; `UnitOfWorkBehavior` saves only when the request is an `ICommand<T>` and the result succeeded | Runtime check instead of a generic constraint, so one open-generic registration covers both |
| VA-D-069 | `AddApplication()` scans the Application assembly for `ICommandHandler<,>`, `IQueryHandler<,>`, `IValidator<>` and `IDomainEventHandler<>` (scoped). Application references only `Microsoft.Extensions.DependencyInjection.Abstractions` and `Microsoft.Extensions.Logging.Abstractions` 10.0.15 | `IDomainEventHandler` keeps its name with a justified CA1711 suppression |
| VA-D-070 | Domain events: `AggregateRoot` (event list, `TakeDomainEvents`) and `IDomainEvent` in Domain; `IDomainEventDispatcher` port and `DomainEventDispatcher` in Application; `VestAlignDbContext.SaveChangesAsync` takes the events of tracked aggregates after a successful save and dispatches them | Events stay on the aggregates when the save fails |
| VA-D-071 | The DbContext save-then-dispatch hook has no integration test yet: it gets one with the first aggregate (Phase 1). `AggregateRoot` and the dispatcher are unit-tested | Approved deviation. A test-only entity would change the model, and EF Core 9+ `Migrate` throws on pending model changes |
| VA-D-072 | `VestAlignDbContext` is registered with `AddDbContext` + `EnrichNpgsqlDbContext` (health check, retries, telemetry) instead of Aspire's pooled `AddNpgsqlDbContext`; options shared with the design-time factory (`DependencyInjection.ConfigureDbContext`); history table `vestalign.__ef_migrations_history`; the context implements `IUnitOfWork` | A pooled context cannot take the scoped dispatcher. A missing connection string fails the start |
| VA-D-073 | `DatabaseMigrator` (public `IHostedService`, starts before Kestrel) opens one connection, takes `pg_advisory_lock(0x56455354414C4947)` ("VESTALIG" in ASCII), runs `MigrateAsync` and `pg_advisory_unlock` on it, then closes it. No `Database:MigrateOnStartup` switch: migrations always run (contract row 5) | Owner decision. The database-down health test removes the hosted service in its factory (`VestAlignApiFactory.WithoutStartupMigration`) |
| VA-D-074 | The parallel-start test holds the advisory lock itself, starts two hosts, waits until `pg_locks` shows both waiting on the key, releases it, then asserts one history row per migration and no lock left | Proves real overlap (owner request) |
| VA-D-075 | `ResultExtensions.ToHttpResult()`: 204 for `Result`, 200 for `Result<T>`, or a caller-chosen success (`onSuccess`); failures as ProblemDetails with `code`; `ValidationError` as 400 `ValidationProblem` with `errors` = field to codes (messages stay out). `AddProblemDetails` adds `traceId` to every problem; `UseStatusCodePages` covers 404/405 | |
| VA-D-076 | `GlobalExceptionHandler` copied from FinGuard: generic 500 in every environment, `BadHttpRequestException` keeps its status, logs exception type and trace id only (never the exception object) | |
| VA-D-077 | Error-mapping tests use test-only middleware routes (`/test/errors/{type}`, `/test/throw`) added by the test factory with an `IStartupFilter` after the Api pipeline, so the exception handler and status-code pages wrap them | The brief said "test-only endpoints"; middleware avoids a second routing setup |
| VA-D-078 | Forwarded headers always on (no `Enabled` or trust-all switch): `ForwardedHeaders:KnownNetworks` CIDR list or loopback only; options set in full after the platform's, so they also govern ASP.NET Core's middleware under `ASPNETCORE_FORWARDEDHEADERS_ENABLED`, in which case the Api skips its own. A bare address without `/prefix` fails the start | Owner condition met and tested (variable on, no networks, non-loopback peer: header ignored) |
| VA-D-079 | Rate limiting: global fixed window per client IP at `AnonymousPerMinute`; policies `reads`, `anonymous`, `assessments` (fixed window) and `uploads` (token bucket), all per client IP until Brief #6 adds the user partition. Production 120/20/10/10, Development 1200/300/120/120. Options validated on start; 429 ProblemDetails `RateLimit.Exceeded` with `Retry-After`; rejection log carries the policy name only. `/health` and `/alive` `.DisableRateLimiting()` | `shortcut:` comment in `RateLimitingSetup` for the user partition |
| VA-D-080 | `GET /api/v1/meta` (`Features/Meta/GetMeta`, `Endpoints/MetaEndpoints.cs`): `apiVersion` v1, `buildVersion` = informational version of the Application assembly, `disclaimer` = `Disclaimer.Text` (Domain, word for word from the baseline), `suitabilityPolicyVersion` null; anonymous, policy `anonymous` | Added to the anonymous list in `.claude/rules/backend.md` |
| VA-D-081 | Architecture rules 5–7 (`BuildingBlockRulesTests`): 5 with ArchUnitNET (endpoint namespaces do not depend on `VestAlignDbContext`, `IUnitOfWork`, `*Repository`, `*ReadService`); 6 and 7 with reflection (open generics). Rule 7 checks inheritance and implementation only, against an explicit list of mediator interfaces; `IDomainEventDispatcher` is a port Infrastructure may implement | "Depends on `ISender`" is not asserted: compiler-generated closure types would make it fragile; rule 5 covers the intent |
| VA-D-082 | Each rule shown failing with a temporary violation, then removed: `TempLeak` in `VestAlign.Api.Endpoints` with a `VestAlignDbContext` property (rule 5); `TempHandler` in `VestAlign.Application.Messaging` (rule 6); `TempValidator : IValidator<GetMetaQuery>` in the Api (rule 7) | Failure messages in the PR body |
| VA-D-083 | Test packages added: `Microsoft.Extensions.Diagnostics.Testing` 10.11.1 (`FakeLogger`) and `Microsoft.Extensions.DependencyInjection` 10.0.15 (a real `ServiceProvider` for the mediator tests) | The second was not named in the brief |

### Verified locally
- `dotnet format VestAlign.slnx --verify-no-changes`, `dotnet build -c Release` (0 warnings),
  `dotnet test --solution VestAlign.slnx -c Release`: 81 passed (Domain.UnitTests 19, Application.UnitTests 14,
  ArchitectureTests 7, AppHost.Tests 7, Api.IntegrationTests 34), Docker Desktop 29.2.0.
- `-StartAspire`: the api applied `20261206020829_Initial` (history in `vestalign.__ef_migrations_history`);
  `/api/v1/meta` returned the exact disclaimer; an unknown route returned 404. After `-Stop` and a second
  `-StartAspire` the log shows "Database migrated: 0 pending migration(s) applied" and the history still has one row.
  `-Stop`: "Nothing of this repo is running."
- Not verified: CI on the PR (needs push).

### Deviations
- VA-D-066, VA-D-071 (approved), VA-D-072, VA-D-077, VA-D-083.
- `Disclaimer.Text` and its test landed in the request-protection commit instead of the meta commit.

### Risks and flags
| ID | Risk | Mitigation |
| --- | --- | --- |
| VA-R-013 | Rate-limit counters are in process memory: a second Api replica doubles the effective limit | One replica in the joint deployment (ADR-0005); revisit only if VestAlign scales out |

### Open questions
None new.

### Next step
Owner: push, open the PR, merge; then Brief #6 (authentication, `ICurrentUser`, per-user rate-limit partition).

## Delta 2026-12-05 (Brief #4 execution: test stack)

Brief #4 executed on `test/test-stack`: five backend test projects, integration tests for health and the API docs on
PostgreSQL in Testcontainers, ArchUnitNET layer rules, AppHost model tests, and the CI test guard removed.

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-055 | Test projects: `VestAlign.Domain.UnitTests` (Domain only), `VestAlign.Application.UnitTests` (Application, Domain), `VestAlign.Api.IntegrationTests`, `VestAlign.ArchitectureTests`, `VestAlign.AppHost.Tests`, under `/tests/` in `VestAlign.slnx`. `tests/Directory.Build.props` copied from FinGuard (parent import, `IsTestProject`, `OutputType Exe`, global `using Xunit`) | No new packages: all from the Brief #1 CPM entries |
| VA-D-056 | The PostgreSQL image lives in one file, `src/backend/Shared/PostgresImage.cs` (`internal static class PostgresImage`: `Image`, `Tag`, `Sha256`, `Reference`), compiled into the AppHost, the integration tests and the AppHost tests through `<Compile Include … Link>` | Chosen over an MSBuild property: plain C# constants, checked by the compiler. The AppHost test asserts the model carries the same digest |
| VA-D-057 | Aspire's `WithImageSHA256` clears the tag, so the AppHost pulls `pgvector/pgvector@sha256:<digest>`; Testcontainers pulls `PostgresImage.Reference` (`pgvector/pgvector:pg18-trixie@sha256:<digest>`), where the digest wins. Same image either way | Found by the AppHost test (`Tag` is null in `ContainerImageAnnotation`) |
| VA-D-058 | Integration fixture: `PostgresFixture` is an xUnit v3 **assembly fixture** (`[assembly: AssemblyFixture]`, `IAsyncLifetime`), one container per test assembly. Each test creates its own `VestAlignApiFactory(connectionString, docsEnabled)`, which sets `ConnectionStrings:vestalign` and always sets `Api:Docs:Enabled` explicitly (`appsettings.Development.json` turns it on) | The brief said "collection fixture"; the assembly fixture gives the same one-container scope without a collection attribute on every class (FinGuard D-52) |
| VA-D-059 | `Health_DatabaseDown_Returns503` points the factory at a loopback port the OS bound and released, with `Timeout=2`; the per-check health timeout from Brief #2 keeps the answer fast | |
| VA-D-060 | Architecture rules are asserted with xUnit's `Assert` over `IArchRule.Evaluate(architecture)` (a small `Check` helper), not with the `ArchUnitNET.xUnit` adapter, which is not in CPM. External namespaces are matched with `Types(true)` (referenced types included) and a `^<root>(\..*)?$` namespace regex. Every rule ends with `WithoutRequiringPositiveResults()` | Domain and Application have no types yet; without it the empty-set rules fail |
| VA-D-061 | Each rule was shown failing with a temporary violation, then removed: Domain `[JsonPropertyName]`; Application using `Microsoft.AspNetCore.Http.Results` (temporary `FrameworkReference`); Infrastructure using `typeof(Program)` (temporary binary reference to the built Api dll, `GenerateDependencyFile=false`, because a project reference would be a cycle); Api using `DbContext` | Failure messages in the PR body |
| VA-D-062 | AppHost tests build the model with `DistributedApplicationTestingBuilder` and `--operation publish` (FinGuard pattern), never start it. Ports and references are read from `EndpointAnnotation` and `ResourceRelationshipAnnotation` (`Type == "Reference"`) | |
| VA-D-063 | CI `backend` runs `dotnet test --no-build -c Release` unconditionally; with no test project MTP prints "No test projects were found." and exits 1 (VA-D-040), so the job fails. `ubuntu-latest` provides Docker for Testcontainers, as in FinGuard | Closes VA-R-009 |
| VA-D-064 | `.claude/rules/testing.md` gains a Backend section and the `**/*.e2e.ts` path; `AGENTS.md` Commands shows one-project (`--project`) and one-test (`-- --filter-method`) runs | |

### Verified locally
- `dotnet format --verify-no-changes`, `dotnet build -c Release` (0 warnings), `dotnet test --solution VestAlign.slnx
  -c Release`: 20 passed (Domain.UnitTests 1, Application.UnitTests 1, ArchitectureTests 4, AppHost.Tests 7,
  Api.IntegrationTests 7), Docker Desktop 29.2.0.
- actionlint 1.7.12 on the workflows: clean.
- Not verified: CI on the PR (needs push).

### Deviations
- Brief #4 itself was already on `main` (squashed into #6), so the commit `docs: add Brief #4` was skipped.

### Risks and flags
None new. VA-R-009 closed by VA-D-063.

### Open questions
None new.

### Next step
Owner: push, open the PR, merge; then Brief #5 (building blocks: Result, mediator, ProblemDetails, migrations).

## Delta 2026-12-05 (Brief #3a execution: two-state theme toggle)

Brief #3a executed on `fix/theme-toggle`: the three-state theme selector of Brief #3 is replaced by FinGuard's
two-state toggle (FinGuard D-319). Owner feedback after the Brief #3 merge.

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-053 | One icon button toggles light and dark. With no stored choice `color-scheme` on `<html>` is `light dark` and the app follows the OS live; a click stores the opposite of what is on screen as `vestalign.theme`. A stored `system` (Brief #3) or unknown value counts as no choice. The button shows the target theme's icon (sun while dark, moon while light) and is labelled "Switch to light theme" / "Switch to dark theme"; the `system_mode` icon is removed | Supersedes VA-D-046. Accepted limitation, as FinGuard: no way back to "follow the system" except clearing storage |
| VA-D-054 | `.claude/rules/frontend.md` theme rule updated from "cycle system → light → dark" to the two-state toggle | Kept the rule in step with VA-D-053 |

### Verified locally
- `pnpm lint` (0 problems), `CI=true pnpm test` (7 files, 42 tests), `pnpm build`.
- Aspire, Chrome with the OS in dark mode: fresh storage shows dark, `color-scheme: light dark`, sun icon, label
  "Switch to light theme"; after a click and a reload the light theme stays (`vestalign.theme` = `light`), moon icon,
  focus ring visible on the button.
- Not verified in a browser: the OS change event and blocked storage (covered by `ThemeService` unit tests only); CI on
  the PR (needs push).

### Risks and flags
None new.

### Open questions
None new.

### Next step
Owner: push, open the PR, merge; then Brief #4 (test stack).

## Delta 2026-12-05 (Brief #3 execution: Angular web app)

Brief #3 executed on `feat/angular-web-app`: `src/frontend/vestalign-web` (Angular 22 SPA, pnpm only) with
`runtime-config.json` loaded before bootstrap, the VestAlign shell (VA brand mark, system/light/dark theme, persistent
educational disclaimer, footer), a home page with the `/alive` status, the Aspire `web` resource on port 4200 and the dev
proxy. CI's `frontend` job switches on.

### Resolved versions (registry, 2026-12-05, stable only)
| Package | Version | Notes |
| --- | --- | --- |
| pnpm | 11.29.0 | `packageManager` field (latest 11.x; latest overall is 12.26.0, not used: two-document lockfile) |
| Node | 24.16.0 local, `engines` `^24.15.0` | Angular 22.3 requires `^22.22.3 \|\| ^24.15.0 \|\| >=26.0.0` |
| @angular/cli, @angular/build | 22.3.0 | Scaffold: zoneless, Vitest, no SSR, `--ai-config none` |
| @angular/core and framework packages | 22.3.2 | |
| @angular/material, @angular/cdk | 22.3.2 | |
| angular-eslint, @angular-eslint/builder | 22.8.0 | Flat config, identical to FinGuard's `eslint.config.js` |
| eslint / typescript-eslint | 10.16.0 / 8.72.2 | Chosen by the angular-eslint schematic |
| TypeScript | 6.0.3 | `~6.0.2` (Angular 22 range) |
| Vitest / jsdom | 5.1.2 / 31.0.1 | |
| @playwright/test | 1.65.2 | Only for `scripts/render-favicons.mjs` until E2E (Brief #10); same version as FinGuard |

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-043 | pnpm 11.29.0 through the legacy `packageManager` field; `pnpm-workspace.yaml` with `shellEmulator: true` and `allowBuilds` denying `@parcel/watcher`, `esbuild`, `lmdb`, `msgpackr-extract` (prebuilt binaries) | As FinGuard. Lockfile is single-document (`lockfileVersion: '9.0'` on line 1) |
| VA-D-044 | Brand tokens in `src/styles.css`: `--va-brand` `light-dark(oklch(48% 0.11 175), oklch(75% 0.12 175))`, `--va-brand-hover`, `--va-on-brand`, `--va-note-bg`, `--va-note-fg`. Material is themed with `mat.theme` (cyan primary, spring-green tertiary as the closest palettes) and `mat.theme-overrides` maps `primary`/`on-primary` to `--va-brand`/`--va-on-brand`; `mat.strong-focus-indicators` in the brand color | Contrast ratios below |
| VA-D-045 | Runtime config: `{ "apiBaseUrl": "" }` only; unknown keys, invalid JSON and a missing file stop the start with the startup error page. `apiBaseUrl` is empty or an `https` origin without a path. Exposed as the frozen `RUNTIME_CONFIG` injection token | Brief #6 adds `auth` to the known keys |
| VA-D-046 | Theme modes cycle system → light → dark, stored as `vestalign.theme` (`system` stored too); `color-scheme` on `<html>` is `light dark` for system | FinGuard stores only light/dark; VestAlign has the explicit system mode the brief asked for |
| VA-D-047 | "Start assessment" is a Material button with `disabled` + `disabledInteractive`: it renders `aria-disabled="true"` without the `disabled` attribute, stays focusable, has no click handler and is described by "Available soon" (`aria-describedby`) | Owner's review of the plan |
| VA-D-048 | `HealthApi.alive()` is an `httpResource.text` on `${apiBaseUrl}/alive` with a 5 s `timeout` | With the `api` resource stopped, Aspire's endpoint proxy accepted the connection and never answered (`curl` timed out after 90 s), so the page stayed on "Checking the API…" |
| VA-D-049 | Dev proxy forwards `/api`, `/health` and `/alive` to `API_HTTPS \|\| API_HTTP` and throws without them; `web` resource `AddJavaScriptApp(..., runScriptName: "start").WithPnpm(["--frozen-lockfile"]).WithHttpEndpoint(port: 4200, env: "PORT").WithReference(api).WaitFor(api)` | Same paths the nginx entry container forwards (Brief #7) |
| VA-D-050 | Brand mark: "VA" monogram whose V right stroke and A left stroke rise in parallel (the alignment motif), strokes on a brand tile; `public/favicon.svg` uses the light-theme colors (`#00715a`, white); ICO and apple-touch PNG rendered by `scripts/render-favicons.mjs` (adapted from FinGuard) | |
| VA-D-051 | The footer's "Methodology" link is a placeholder anchor `#methodology` until a methodology page exists | As the brief; replace in Phase 1 |
| VA-D-052 | `.claude/rules/testing.md` created with a frontend section only; backend testing rules arrive with Brief #4 | VestAlign had no `testing.md` |

### Measured contrast (WCAG 2, sRGB; surface from the compiled `--mat-sys-surface`: `#f7faf9` light, `#101414` dark)
| Pair | Light | Dark |
| --- | --- | --- |
| `--va-on-brand` on `--va-brand` | 6.00:1 | 8.52:1 |
| `--va-brand` text on surface | 5.71:1 | 8.80:1 |
| `--va-brand-hover` text on surface | 7.42:1 | 11.08:1 |
| `--va-on-brand` on `--va-brand-hover` | 7.79:1 | 10.73:1 |
| `--va-note-fg` on `--va-note-bg` (disclaimer) | 11.66:1 | 11.46:1 |
| `--va-brand` on `--va-note-bg` | 5.24:1 | 6.81:1 |

### Verified locally
- `pnpm install --frozen-lockfile`, `pnpm lint` (0 problems), `CI=true pnpm test` (7 files, 40 tests), `pnpm build`;
  `dotnet build -c Release` 0 warnings, `dotnet format --verify-no-changes` clean.
- Aspire: `postgres`, `vestalign`, `api`, `web` running and healthy; `http://localhost:4200/alive` → `Healthy` through the
  proxy; home says "API online"; with `aspire resource api stop` it says "API unreachable" (no console errors).
- Disclaimer on every route in light and dark, at 320 px (no horizontal scroll) and 1280 px; theme choice survives a
  reload; invalid `runtime-config.json` shows "VestAlign cannot start"; `/does-not-exist` redirects to `/`.
- `pnpm start` without `API_HTTPS`/`API_HTTP` fails fast with the proxy error.
- Not verified in a browser: blocked storage (covered by the `ThemeService` unit test only); CI on the PR (needs push).

### Risks and flags
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-011 | pnpm 12 is `latest`; staying on 11.x until Dependabot reads two-document lockfiles. The local pnpm 12.18.0 switches to 11.29.0 through Corepack | Re-check quarterly (FinGuard R-11) |
| VA-R-012 | `@playwright/test` is installed before E2E exists only to render favicons; Dependabot will update it | Brief #10 takes it over |

## Delta 2026-12-05 (Brief #2 execution: solution skeleton)

Brief #2 executed on `feat/solution-skeleton`: `VestAlign.slnx`, the four Clean Architecture layers, ServiceDefaults,
the Aspire AppHost with PostgreSQL 18 + pgvector, `/health` and `/alive`, OpenAPI + Scalar behind `Api:Docs:Enabled`.
No packages added to CPM.

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-037 | The AppHost registers the Api with `AddDotnetProject("api", "../VestAlign.Api/VestAlign.Api.csproj")` from `Aspire.Hosting.Dotnet` and has no `ProjectReference` to the Api | Deviation from the brief table: `AddProject<TProject>` is obsolete in Aspire 17.0.0 (CS0618, an error under warnings as errors). Same as FinGuard D-222 |
| VA-D-038 | Local PostgreSQL image `pgvector/pgvector:pg18-trixie` pinned with `WithImageSHA256` to the multi-arch OCI index digest `sha256:ab49524d18df7200b74ac9a475e1db6297fc1eb57da4c214c63d10ecc4b754fa` (PostgreSQL 18.7, pgvector 0.8.7, resolved 2026-12-05); data volume `vestalign-postgres-data` | VA-R-005. Refresh the digest deliberately |
| VA-D-039 | ServiceDefaults gives every health check registration without its own timeout a 5 s timeout | Without it `/health` hung for more than 120 s with the database stopped: Aspire's EF Core check runs `CanConnectAsync` through the retrying execution strategy. VA-R-010 |
| VA-D-040 | CI runs `dotnet test` only when `tests/**/*.csproj` exists (`hashFiles` guard, commented as temporary) | With zero test projects the Microsoft.Testing.Platform runner prints "No test projects were found." and exits 1. VA-R-009 |
| VA-D-041 | `src/backend/BannedSymbols.txt` bans `DateTime`/`DateTimeOffset` `Now`/`UtcNow` and `EnableSensitiveDataLogging`; FinGuard's `IgnoreQueryFilters` entries are not taken | VestAlign filters by owner in repositories and read services, not with global query filters |
| VA-D-042 | `ApiRoutes.V1()` maps the empty `/api/v1` group; each class library has a `public static class AssemblyMarker` | For Brief #5+ endpoints and Brief #4 architecture tests |

### Risks and flags
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-009 | The CI `dotnet test` guard hides a missing test project. Brief #4 **must** remove it | VA-D-040 |
| VA-R-010 | With the database down `/health` returns 503 after about 15 s, not 5 s: the Npgsql connect timeout (default 15 s) does not honour the check's cancellation. A probe with a shorter timeout sees a timeout instead of a 503. Revisit in Brief #7 (for example `Timeout=` in the connection string) | VA-D-039 |

## Delta 2026-12-05 (Brief #1 execution: repo hygiene)

Brief #1 executed on `chore/repo-hygiene`: editor and line-ending settings, Central Package Management, the local
`dotnet-ef` tool, the dev session script, base CI and docs. Versions resolved on NuGet on 2026-12-05, stable only.

### Execution decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-032 | Central Package Management with `CentralPackageTransitivePinningEnabled`; `PackageVersion` entries only until the projects exist. `Microsoft.*` packages stay on the 10.x lines (EF Core and ASP.NET Core 10.0.15, `Microsoft.Extensions.*` 10.11.1): the 11.x lines pull .NET 11 abstractions into `net10.0`. Every deviation from FinGuard is commented in `Directory.Packages.props` | Same rule as FinGuard |
| VA-D-033 | `AspireVersion` stays 17.0.0 although `Aspire.Hosting.*` 17.0.1 is stable: it matches the one Aspire CLI on the machine, shared with FinGuard. `Aspire.Npgsql.EntityFrameworkCore.PostgreSQL` stays 17.0.1, as in FinGuard (17.0.0 never shipped stable) | Owner decision; deviation from the brief's "newer stable on the same line" rule; VA-R-008 |
| VA-D-034 | The PDF library is NuGet `PdfPig` 0.1.16 (author UglyToad, Apache-2.0; namespace `UglyToad.PdfPig`). The NuGet id `UglyToad.PdfPig` named in the brief has no stable version | ADR-0007 |
| VA-D-035 | Base CI: `hygiene` (append-only `docs/decisions.md`, pnpm lockfile only), `detect` (`*.slnx`, `src/frontend/vestalign-web/package.json`), `backend`, `frontend`, `ci-gate` (`if: always()`, the only required check). Actions pinned by SHA, read-only token, superseded runs cancelled. `dev-session.ps1` keeps `-Snapshot`, `-StartAspire`, `-DevAuth`, `-Report`, `-Stop`, `-WhatIf`; `-WithAi` returns with the context narrator | |
| VA-D-036 | actionlint runs in CI from Brief #7, in the job that adds `compose-smoke` and `images.yml`; until then it runs locally (pinned image digest, command in `docs/ci-cd.md`) | |

### Risks and flags
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-008 | The Aspire version is held back at 17.0.0. Move VestAlign, FinGuard and the shared Aspire CLI to 17.0.1 or later together, before the joint V1 brief | VA-D-033 |

### Open questions
None open.

### Next step
Brief #2, solution skeleton: its first `*.slnx` turns on the `backend` CI job.

## Delta 2026-12-05 (session 2: open questions closed, pgvector in scope)

Owner answers to VA-Q-001..003 and a scope change for pgvector. Supersedes VA-D-012, VA-R-001, VA-R-004 and the
"Optional" row of the baseline roadmap (section 7). ADR-0008 is written with the brief that starts the semantic
search phase; it supersedes the last decision bullet of ADR-0007.

### Planning decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-022 | The `Catalog.Admin` app role does not exist yet; Brief #6 adds it to the `VestAlign API` registration and documents the assignment in the Entra runbook | Closes VA-Q-001 |
| VA-D-023 | Wellington (VWELX) and Wellesley (VWINX) stay in the universe | Closes VA-Q-002 |
| VA-D-024 | Brief #1 clones FinGuard read-only into `$env:TEMP\finguard-ref` (`--depth 1`); nothing in the repo refers to it | Closes VA-Q-003 |
| VA-D-025 | **pgvector is in the final scope** (not optional). Order unchanged: deterministic section citations first (Phase 3), semantic features after them. Supersedes VA-D-012 | Owner decision |
| VA-D-026 | **Embeddings are computed offline, never at runtime.** A local tool (Aspire + Ollama in development only, as FinGuard ADR-0015) embeds the prospectus chunks once and writes a seed file; the VPS app only loads vectors and runs pgvector queries. No model, no API key, no extra memory in production | Owner proposal, accepted |
| VA-D-027 | Because a free-text query would need a query embedding at runtime, v1 offers only features whose vectors all exist offline: **"Similar instruments"** (nearest neighbours of a recommended fund, filtered by the user's eligibility rules) and **"Explore by risk topic"** (a curated list of topics such as interest-rate, credit, currency or concentration risk; their query embeddings are precomputed with the same model). Free-text semantic search waits for the joint Phase 6 AI decision | Planner evaluation |
| VA-D-028 | Semantic results never change the profile, eligibility or ranking (ADR-0002): they are an exploration aid shown below the recommendation, with the same citation format | ADR-0002 |
| VA-D-029 | Chunks: one or more per N-1A section, deterministic id `<ticker>:<document sha256 prefix>:<section>:<index>`; the seed stores id, model name, model digest, dimension and vector, never the text. At import, vectors whose document SHA differs from the ingested prospectus are skipped and reported as stale | VA-R-006 |
| VA-D-030 | The embedding model (license, dimension, size) is chosen and pinned in the brief that builds the offline tool; HNSW index with cosine distance; `Pgvector.EntityFrameworkCore` only in `Infrastructure` | Version check at brief time |
| VA-D-031 | Roadmap: new Phase 3b "Semantic exploration" after Phase 3: #17 offline chunk embedding tool + seed import (`CREATE EXTENSION vector` migration), #18 similar instruments + risk topics API and UI. Narrative becomes #19–#20, readiness #21. Cut order if time runs short: the context narrator first, then the risk-topic explorer | Supersedes VA-R-004 |

### Risks and flags
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-005 | The shared VPS PostgreSQL **must** run `pgvector/pgvector:pg18-*` (pinned by digest). Amendment request VA-AR-001 is now required, not conditional; take it to the FinGuard planning project | Supersedes VA-R-001 |
| VA-R-006 | A refreshed prospectus changes its SHA and invalidates its vectors until the offline tool runs again; the UI hides semantic results for that fund instead of showing stale ones | |
| VA-R-007 | The committed seed holds vectors derived from Vanguard prospectus text (no text). Low risk; if the owner prefers, publish the seed as a release asset instead of committing it | Decide in #17 |

### Open questions
None open.

### Next step
Owner: create the repository and the planning commit (`docs/github-setup.md` steps 1–5), then run Brief #1.

## Delta 2026-12-05 (session 1: kickoff planning)

Inputs: the owner's draft blueprint, the kickoff notes, `vps-joint-deploy-contract.md` v3, FinGuard's repository
(`main` after Brief #29). Outputs: `docs/planning-baseline.md`, ADR-0001 to ADR-0007, `AGENTS.md`, `CLAUDE.md`,
`.claude/`, `docs/github-setup.md`, the instrument sample, Brief #1.

### Planning decisions
| ID | Decision | Notes |
| --- | --- | --- |
| VA-D-001 | Layered monolith with Clean Architecture: `Domain`, `Application`, `Infrastructure`, `Api` | ADR-0001 |
| VA-D-002 | Profile, eligibility, ranking and citations are deterministic; the template writes the narrative; an optional model adds one validated context paragraph | ADR-0002, FinGuard ADR-0015 lesson |
| VA-D-003 | Custom mediator with logging, validation and unit-of-work behaviors; own `IValidator<T>`, no FluentValidation; no MediatR, no Wolverine | ADR-0003 |
| VA-D-004 | EF Core for writes (aggregate repositories) and reads (read services with `AsNoTracking`); `Application` has no EF Core reference; no Dapper | ADR-0004. Replaces the draft's "EF Core in Application" ambiguity |
| VA-D-005 | Ownership by `owner_id` filtered explicitly in every repository and read service; no tenants | ADR-0004, ADR-0006 |
| VA-D-006 | Local first, then the joint VPS deployment; contract v3 rows 1–14 are acceptance criteria; naming from the kickoff notes (subnet `10.90.0.0/24`, `vestalign` database and role, GHCR `vestalign-api` / `vestalign-web`) | ADR-0005 |
| VA-D-007 | Entra External ID, own tenant `vestalignid`; scope `access_as_user`; app role `Catalog.Admin`; dev token issuer in Development only | ADR-0006 |
| VA-D-008 | Questionnaire v1 (5 capacity + 5 tolerance questions, 0–4 points), levels at 25/50/75, capacity caps, final = min(capacity, tolerance), consistency notice | Baseline 3 |
| VA-D-009 | Profile parameters: max Vanguard risk level 2/3/4/5 and target equity share 20/40/60/80 % for Conservative/Moderate/Balanced/AggressiveGrowth | Baseline 3.2 |
| VA-D-010 | Instrument universe: dated manifest of 37 Vanguard funds and ETFs (snapshot 2026-12-05); tax-exempt funds and duplicate share classes excluded | Baseline 4, `samples/instruments/` |
| VA-D-011 | Prospectus ingestion by upload or fetch from the allow-listed host `personal1.vanguard.com`; N-1A section split; citations by section, no retrieval model | ADR-0007. Replaces the draft's embeddings-first RAG |
| VA-D-012 | pgvector: local image `pgvector/pgvector:pg18-*` from day one; extension and semantic search only in the optional phase | ADR-0004, ADR-0007 |
| VA-D-013 | Recommendation = primary pick by target equity share + shortlist (diversified before concentrated, risk distance, cost, ticker, one per category); golden cases in baseline 5; immutable snapshot | Baseline 5 |
| VA-D-014 | Angular 22 SPA only (no SSR): contract row 10 serves a static build with `runtime-config.json` | Replaces the draft's "SSR/SPA compatible" |
| VA-D-015 | API versioning with a `/api/v1` route group (FinGuard D-302 style); `Asp.Versioning.Http` only when a second version exists | Over-engineering call-out on the draft |
| VA-D-016 | HTTP resilience only for outbound `HttpClient`s (prospectus fetch, model); JWKS retrieval stays with the JWT bearer handler | Draft listed Entra JWKS |
| VA-D-017 | No `Money` value object (no amounts are collected); value objects: `RiskScore`, `RiskLevel`, `HorizonBand`, `ExpenseRatio`, `EquityShare` | Draft listed `Money` |
| VA-D-018 | Architecture tests with ArchUnitNET (same as FinGuard); `NetArchTest.Rules` has had no release since 2021 | Draft listed NetArchTest |
| VA-D-019 | Workflow copied from FinGuard: one brief = one branch = one PR, squash merge, PR title = Conventional Commit, `ci-gate` required, `decisions.md` append-only checked by CI, `scripts/dev-session.ps1` and Close-out block | `docs/github-setup.md` |
| VA-D-020 | Repository public (`marco-soria/vestalign`), MIT license, like FinGuard: rulesets work on GitHub Free for public repositories | FinGuard D-26 |
| VA-D-021 | Claude Code only (no Cursor rules) unless the owner adds Cursor later | Assumption |

### Risks and flags
| ID | Risk | Notes |
| --- | --- | --- |
| VA-R-001 | The shared VPS PostgreSQL must run a pgvector-enabled image if the optional search ships. Raise as a contract amendment request in the FinGuard project (superset of `postgres:18`, no effect on FinGuard) | Baseline 9 |
| VA-R-002 | Vanguard names, URLs and expense ratios change; the seed is a dated snapshot; ingestion handles 404 | |
| VA-R-003 | PDF section splitting depends on headings; test two layouts (ETF and mutual fund) and tolerate missing sections | |
| VA-R-004 | About one month to readiness; cut order: optional pgvector search, then the context narrator | |

### Open questions
| ID | Question | Default if unanswered |
| --- | --- | --- |
| VA-Q-001 | Does the Entra setup "completed through Step 7" already include the `Catalog.Admin` app role? | Add it in Brief #6 |
| VA-Q-002 | Keep Wellington and Wellesley (active, no fixed equity share) in the universe? | Keep: they show that the shortlist mixes index and active funds |
| VA-Q-003 | Is FinGuard cloned locally (for copying files)? | Brief #1 clones it read-only into `$env:TEMP\finguard-ref` |

### Next step
Owner: create the GitHub repository (`docs/github-setup.md`, steps 1–6), commit these planning files as the initial
commit, then run Brief #1 (`docs/briefs/brief-01-repo-hygiene.md`) in Claude Code.

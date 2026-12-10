# Brief #23 — Phase 6 close-out: deployment record, final contract status, README live demo, v1.0.0 notes draft

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`):
1. `git switch main; git pull --ff-only`.
2. `claude` → `Read docs/briefs/brief-23-phase-6-closeout.md and execute it. Present your plan first and wait for my approval.`

| Item | Value |
| --- | --- |
| Branch | `docs/phase-6-closeout` |
| PR title (exact, becomes the squash commit) | `docs: record the VPS deployment close-out and draft the v1.0.0 release notes` |
| Phase | 6 Joint VPS (VestAlign close-out; docs only) |

---

## Goal
The repository states, with evidence, that VestAlign runs on the VPS deployed from `main` by CI, how it is operated
and what is still open; the README shows the live demo; the v1.0.0 release notes exist as a draft with a Videos TODO.
The tag and release wait for the videos (Step 2, a later docs PR).

## Context
- FinGuard planning, V3 close-out (2026-12-09): V3 is closed for both apps (FinGuard D-510 to D-513; INF delta in
  `marcosoria-infra`). Cite them as "FinGuard D-510" and "INF delta"; never copy them as VA IDs.
- Facts to record (from FinGuard planning; verify what you can read in this repo, `gh` read-only, and the job
  summaries; never print secrets, ids or IPs):
  - CI deploy through Tailscale and Dokploy verified 8/8 at `9e022e0c…` (VestAlign `main`); `IMAGE_TAG=main` in
    Dokploy; rollback by full SHA (proven on FinGuard; the same procedure applies to VestAlign, `docs/runbooks/vps-deploy.md`).
  - Backups: daily dump of the `vestalign` database to R2 `ms-prod-backups` (7-day lock), freshness 3/3; restore of the
    `vestalign` database proven into `vestalign_verify` (tables present; the count comparison is still open).
  - UptimeRobot on `https://vestalign.marcosoria.dev/health` every 5 minutes.
  - FinGuard R-74 closed: a 9.0 MB prospectus upload went through Traefik in 1.96 s (VA-AR-002 verified).
  - Open: count-comparison restore drill; UptimeRobot DOWN/UP test alerts; credential expiry 2027-12-09 (reminder
    2027-11-09), tracked in `marcosoria-infra` `docs/operating-state.md`.

## Rules
Docs only. No secrets, tenant or client ids, IPs or tokens anywhere. Do not use `pnpm dlx` or `npx`. Never push.
`-Snapshot` first, `-Stop` last (nothing should need to start).

## Tasks
1. **Branch** `docs/phase-6-closeout`; commit this brief (`docs: add Brief #23`).
2. **`docs/decisions.md`:** VestAlign's own close-out delta (VA IDs), with the facts above, each citing its source
   (FinGuard D-510..D-513, INF delta, the `images.yml` run of `9e022e0c…`). Close the VA risks this resolves (for
   example VA-R-016 by the real `TRUSTED_PROXY_CIDR`, if the evidence is in the repo or the run; otherwise keep it open
   and say why). List the open items as VA-R or VA-Q.
3. **`docs/vps-joint-deploy-contract.md`:** header note "v5, final for Phase 6" (above-the-line text unchanged
   otherwise); VestAlign status heading "after V3"; a row becomes **Met** only with evidence (name it), otherwise it
   stays **Partly** with the reason.
4. **`docs/testing/manual-smoke.md`:** record the VPS section V1–V8 as passed only where there is evidence (the 8/8
   verification receipt, R-74, owner-confirmed steps such as Entra sign-in on the real URL — ask me in the plan which
   ones I ran); leave the rest pending with the reason.
5. **README:**
   - Status: Phase 6 row Done (link the runbook).
   - Under the description: `Live demo: https://vestalign.marcosoria.dev (VPS, deployed from main by CI)`.
   - A **Deployment** section: one paragraph (build once, smoke, publish, deploy through Tailscale and Dokploy, release
     verification, rollback by full SHA, backups, uptime monitor) linking `docs/runbooks/vps-deploy.md` and naming the
     `marcosoria-infra` runbooks (link to the repository only if it is public; otherwise name it).
   - A **Videos** line commented out (`<!-- Videos: Product demo · Technical deep dive -->`) until the links exist.
6. **Baseline:** Phase 6 Done; roadmap and verified-facts date.
7. **Release notes draft** `.github/release-notes/v1.0.0.md`: what VestAlign is (two sentences and the disclaimer),
   live URL, highlights (deterministic suitability engine with golden personas, eligibility and ranking snapshots,
   prospectus citations, offline embeddings with pgvector, template narrative plus a reviewed precomputed AI paragraph,
   data deletion), architecture summary with links to the ADRs and the overview, how it is deployed and operated (links),
   quality (test counts from the README), open items, and `## Videos` with `TODO`.
8. **Delta** last.

## Acceptance criteria
- [ ] Every "Met" or "passed" names its evidence; nothing is marked done without it.
- [ ] No secret, id, IP or token in any changed file (show the grep you ran).
- [ ] README renders; links resolve (local check, nothing added to the repo).
- [ ] Release notes draft present with the Videos TODO; no tag or release created.

## Commit plan (no push)
1. `docs: add Brief #23`
2. `docs: record the VPS deployment in the contract status and the manual smoke`
3. `docs: add the live demo and deployment sections to the README`
4. `docs: draft the v1.0.0 release notes`
5. `docs: add Brief #23 decisions delta` (last)

## Pull request and report back
Body in `.git/vestalign-pr-body.md`; title exactly as in the header. Report the evidence table, anything you could not
verify, the Close-out block with the owner's commands (push, `gh pr create` with the exact title and body file, then
`git switch main; git pull --ff-only; git branch -D docs/phase-6-closeout`) and the Decisions delta already committed.
Remind the owner that the tag and release wait for the videos.

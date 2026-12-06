# Brief #3a — Two-state theme toggle (sun / moon), as FinGuard

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`):
1. `git switch main; git pull --ff-only`. This file is in `docs/briefs/` (committed on the branch).
2. `claude` → `Read docs/briefs/brief-03a-theme-toggle.md and execute it. Present your plan first and wait for my approval.`

| Item | Value |
| --- | --- |
| Branch | `fix/theme-toggle` |
| PR title (exact, becomes the squash commit) | `fix: use a two-state light and dark theme toggle` |
| Phase | 0 Foundations |

---

## Goal
Replace the three-state theme selector from Brief #3 (system / light / dark) with FinGuard's two-state toggle: one
icon button that switches between light and dark. Owner feedback after the Brief #3 merge.

## Context
- Reference: FinGuard `src/frontend/finguard-web/src/app/core/theme/theme.service.ts`, `theme-icons.ts` and the
  button in `app.html` (FinGuard D-319, D-331), in `$env:TEMP\finguard-ref` (refresh it with `git pull --ff-only`).
- Behaviour to copy:
  - `Theme = 'light' | 'dark'`. With no stored choice, `color-scheme` on `<html>` is `light dark`, so the app follows
    the operating system live (`matchMedia('(prefers-color-scheme: dark)')` with a change listener).
  - `effective()` = stored choice, otherwise the OS theme. `toggle()` stores the opposite of what is on screen
    (`localStorage`, behind try/catch).
  - A stored value that is not `light` or `dark` (for example `system` from Brief #3) counts as no choice.
  - The button shows the icon of the theme a click switches to: **sun** (`light_mode`) while dark, **moon**
    (`dark_mode`) while light; `aria-label` and tooltip "Switch to light theme" / "Switch to dark theme".
  - Accepted limitation, as FinGuard: no way back to "follow the system" except clearing storage.
- Storage key: `vestalign.theme`.

## Tasks
1. `git switch -c fix/theme-toggle`; commit this brief (`docs: add Brief #3a`).
2. Rewrite `core/theme/theme.service.ts` and the header button as above; keep the Material icon registration pattern
   (SVG icons from Material Symbols, as FinGuard `theme-icons.ts`).
3. Update the Vitest specs: no stored choice follows the OS (and its change event); toggle from light stores `dark`
   and vice versa; stored `system` or junk is ignored; storage throwing still toggles for the page; the icon and
   `aria-label` match the target theme.
4. Screenshots light and dark for the PR.
5. Decisions delta as the last commit.

## Acceptance criteria
- [ ] One button, two icons; keyboard focus visible; label announces the target theme.
- [ ] Fresh browser follows the OS theme; after a click the choice survives a reload.
- [ ] `pnpm lint`, `pnpm test` (CI mode), `pnpm build` green; `ci-gate` green after push.

## Out of scope
Anything else in the UI.

## Commit plan (no push)
1. `docs: add Brief #3a`
2. `fix: use a two-state light and dark theme toggle`
3. `docs: add Brief #3a decisions delta`

## Report back
Plan versus result, Close-out block with the owner's commands (push, `gh pr create` with the exact title and
`.git/vestalign-pr-body.md`, then `git switch main; git pull --ff-only; git branch -D fix/theme-toggle`).

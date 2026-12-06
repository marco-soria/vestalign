# Brief #3 — Angular 22 SPA with pnpm, runtime config, theme and disclaimer, orchestrated by Aspire

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`; Docker Desktop running):
1. `git switch main; git pull --ff-only`. This file is in `docs/briefs/` (committed on the branch).
2. Start Claude Code: `claude`
3. Prompt: `Read docs/briefs/brief-03-angular-web-app.md and execute it. Present your plan first and wait for my approval.`

| Item | Value |
| --- | --- |
| Branch | `feat/angular-web-app` |
| PR title (exact, becomes the squash commit) | `feat: add the Angular web app with runtime config, theme and disclaimer` |
| Phase | 0 Foundations |

---

## Goal
Add the Angular 22 single-page app at `src/frontend/vestalign-web`, managed only with pnpm, run by the Aspire AppHost
next to the Api and PostgreSQL. It loads `runtime-config.json` before bootstrap (contract row 10), has the VestAlign
shell (brand mark, light/dark/system theme, persistent educational disclaimer, footer) and a home page. The dev server
proxies `/api`, `/health` and `/alive` to the Api, so the browser never needs CORS. CI's `frontend` job turns on.

## Context
- Binding: `AGENTS.md`, `CLAUDE.md`, `docs/planning-baseline.md` (sections 1 and 2), ADR-0005, `docs/decisions.md`
  (newest delta first), `docs/vps-joint-deploy-contract.md` row 10, VA-D-014 (SPA only, no SSR).
- Reference: FinGuard in `$env:TEMP\finguard-ref` (copy and adapt, never reference). FinGuard's
  `docs/briefs/brief-03-angular-web-app.md` solved the same problems (pnpm `packageManager`, `shellEmulator`,
  `$PORT` on Windows, proxy, `allowBuilds`, Vitest in CI): read it and follow its solutions unless a version changed.
  Files to copy and adapt: `pnpm-workspace.yaml`, `proxy.conf.js`, `eslint.config.js`, `.prettierrc`,
  `src/material-theme.scss`, `src/app/core/theme/*` (theme service and icons), `src/app/core/config/runtime-config.ts`
  and `startup-error.ts`, `src/app/shared/site-footer/*`, and `.claude/rules/frontend.md` / `testing.md` (frontend
  parts). Leave out everything about auth, tenancy, submissions, advisory and USD formatting.
- UI library: **Angular Material + CDK**, as FinGuard (accessible tables and form controls; components copied later
  stay compatible). Themed with VestAlign tokens.
- **Brand: VestAlign is not FinGuard.** The owner's draft listed `--fg-brand` (FinGuard's indigo). VestAlign uses its
  own prefix `--va-` and a teal brand hue around OKLCH hue 175 (for example `--va-brand: light-dark(oklch(48% 0.11
  175), oklch(75% 0.12 175))`), tuned so text on the brand color and brand text on the background reach **WCAG AA
  4.5:1** in light and dark; record the measured ratios in the decisions delta.
- The AppHost has `postgres` and `api` (Brief #2). `Aspire.Hosting.JavaScript` is already in CPM.

## Environment rules
Never `npm`, `yarn` or `npx`; no `package-lock.json`/`yarn.lock`. Never push. Resolve every version from the registry
at execution time (`pnpm view <pkg> dist-tags --json`), stable only, and record it. Do not use
`devEngines.packageManager`. Start with `pwsh scripts/dev-session.ps1 -Snapshot`, run Aspire only with `-StartAspire`,
finish with `-Stop`.

## Preflight (report, stop if something fails)
```powershell
pwsh scripts/dev-session.ps1 -Snapshot
git -C "$env:TEMP\finguard-ref" pull --ff-only
git status --short; node --version; pnpm --version; aspire --version
pnpm view pnpm dist-tags --json            # latest 11.x stable (FinGuard: 11.28.9)
pnpm view @angular/cli dist-tags --json    # latest 22.x stable
pnpm view @angular/material dist-tags --json
pnpm view angular-eslint dist-tags --json  # latest 22.x stable
```
Stop if the latest `@angular/cli` stable is not 22.x or Node does not satisfy Angular 22's range
(https://angular.dev/reference/versions).

## Tasks

### 1. Branch
`git switch -c feat/angular-web-app`; first commit: this brief (`docs: add Brief #3`).

### 2. Scaffold
`pnpm dlx @angular/cli@<22.x> new vestalign-web --directory src/frontend/vestalign-web --package-manager pnpm
--skip-git --routing --style css --ssr false` (no zone.js, Vitest, no AI config; follow FinGuard Brief #3 task 3 to
clean the generated workspace). Add Angular Material (`pnpm exec ng add @angular/material` or the manual equivalent),
then replace its theme with FinGuard's `material-theme.scss` approach driven by the `--va-*` tokens.

### 3. `package.json` and pnpm
`"name": "vestalign-web"`, `"packageManager": "pnpm@<11.x>"`, `"engines": { "node": "^24.15.0" }` (or Angular 22's
current range), scripts `start` (`ng serve --port $PORT --proxy-config proxy.conf.js`), `build`, `test`, `lint`.
`pnpm-workspace.yaml` with `shellEmulator: true` and `allowBuilds` as FinGuard. `pnpm test` runs once and exits when
`CI` is set.

### 4. Runtime config (contract row 10)
- `public/runtime-config.json` committed as `{ "apiBaseUrl": "" }` (empty = same origin). The `auth` section arrives
  in Brief #6.
- `core/config/runtime-config.ts`: fetched before bootstrap (`provideAppInitializer` or `main.ts`, as FinGuard),
  validated (unknown or invalid values → the startup error page, no partial start), exposed as a read-only signal or
  injection token. `runtime-config.local.json` is ignored by git and, when present in development, overrides the file.

### 5. Shell and pages (all text English)
```
src/app/
  app.ts|html|css                header (VA monogram SVG + "VestAlign"), theme toggle, disclaimer banner, <router-outlet>, footer
  app.config.ts                  provideRouter, provideHttpClient(withFetch()), runtime config
  app.routes.ts                  '' → home (lazy), '**' → ''
  core/config/                   runtime-config.ts, startup-error.ts
  core/theme/                    theme.service.ts (light / dark / system, stored in localStorage behind try/catch), icons
  shared/disclaimer-banner/      persistent, not dismissible, role="note"; exact text from baseline section 1
  shared/site-footer/            copyright years, links to the repository and the methodology (placeholder anchor)
  shared/brand-mark/             inline SVG monogram "VA" with an upward alignment motif; decorative (aria-hidden) beside the visible name
  features/home/                 heading "Find investments that match your risk profile", three short steps
                                 (questionnaire → profile → recommendation), a disabled "Start assessment" button
                                 with "Available soon", and an API status line from GET /alive ("API online"/"API unreachable")
```
- Standalone components, `OnPush`, signals, built-in control flow, semantic HTML, keyboard focus visible.
- Favicon set from the brand mark (FinGuard has `scripts/render-favicons.mjs`; copy and adapt it, run with `pnpm exec`).

### 6. Dev proxy
`proxy.conf.js` adapted from FinGuard: target from `API_HTTPS || API_HTTP` (throws if missing), forwards `/api`,
`/health`, `/alive`. Same paths the nginx entry container will forward in Brief #7.

### 7. AppHost
`AddJavaScriptApp("web", "../../frontend/vestalign-web", runScriptName: "start")`, `.WithPnpm(installArgs:
["--frozen-lockfile"])`, `.WithHttpEndpoint(port: 4200, env: "PORT")` (4200 is the SPA redirect URI in Entra,
ADR-0006), `.WithReference(api)`, `.WaitFor(api)`.

### 8. Repo plumbing
- `.github/dependabot.yml`: add the `npm` ecosystem for `/src/frontend/vestalign-web` exactly as FinGuard (monthly,
  grouped minor/patch, majors ignored, `cooldown: default-days: 3`). The `docker` ecosystem comes with Brief #7.
- `.claude/rules/frontend.md` (paths `src/frontend/**`) adapted from FinGuard: pnpm only, Angular practices, English
  UI, no business rules in the SPA (profile, eligibility and ranking come from the API as-is), HTTP only through typed
  services in `core/api/`, `--va-*` tokens, never colour alone, disclaimer always visible. Drop FinGuard-specific lines
  (tenancy, USD, statuses). Add the frontend section of `testing.md` if FinGuard has one.
- **`AGENTS.md`, "Closing a work session"**: the Close-out block must also give the owner's after-merge commands:
  `git switch main; git pull --ff-only; git branch -D <branch>`. (Owner request; applies to every brief from now on.)
- `README.md`: Phase 0 status; `docs/vps-joint-deploy-contract.md` "VestAlign status" row 10 → `Partly` (file served by
  the dev server; container start-up write in Brief #7).

## Acceptance criteria
- [ ] `pnpm install --frozen-lockfile`, `pnpm lint`, `pnpm test` (CI mode), `pnpm build` all pass; no npm/yarn lockfile.
- [ ] `-StartAspire`: dashboard shows `postgres`, `api` and `web` running; `http://localhost:4200` shows the shell;
      the home page says "API online"; with the `api` resource stopped it says "API unreachable" without a crash.
- [ ] Disclaimer visible on every route, in light and dark, at 320 px width and on desktop; not dismissible.
- [ ] Theme toggle cycles system / light / dark; the choice survives a reload; with storage blocked it still works.
- [ ] A broken `runtime-config.json` (invalid JSON) shows the startup error page, not a blank screen.
- [ ] Brand contrast ratios ≥ 4.5:1 in both themes, reported.
- [ ] CI on the PR: `frontend` runs (no longer skipped), `backend` still green, `ci-gate` green.
- [ ] `-Stop` → "Still running: none".

## Tests (Vitest)
- `runtime-config`: valid file → typed config; invalid JSON, missing file and unknown properties → startup error.
- `ThemeService`: initial mode from storage, toggle order, `color-scheme` set on `<html>`, storage throwing.
- `DisclaimerBanner`: renders the exact baseline text and `role="note"`.
- `Home`: "API online" when `/alive` answers 200, "API unreachable" on error (HttpTestingController).
- `app.routes`: unknown path redirects to `''`.
No E2E yet (Playwright arrives with the questionnaire, Brief #10).

## Rules to respect
`AGENTS.md`, `.claude/rules/frontend.md` (new), ADR-0005, contract row 10. English everywhere.

## Out of scope
Authentication, MSAL, guards and `/me` (#6); questionnaire and any business screen (Phase 1); nginx entry container,
Dockerfile and security headers (#7); E2E (#10).

## Commit plan (no push)
1. `docs: add Brief #3`
2. `feat: scaffold the Angular 22 workspace with pnpm and Material`
3. `feat: load runtime config before bootstrap`
4. `feat: add the app shell with theme, brand mark and disclaimer`
5. `feat: run the web app from the Aspire AppHost with a dev proxy`
6. `chore: add npm dependabot updates, frontend rules and close-out commands`
7. `docs: add Brief #3 decisions delta` (last commit; the PR must carry it)

## Pull request
Body in `.git/vestalign-pr-body.md` following `.github/pull_request_template.md`, screenshots light and dark (home,
320 px). Title exactly as in the header.

## Report back (final message)
- Plan versus result, deviations, resolved versions (pnpm, Angular, Material, angular-eslint, TypeScript, Vitest).
- Measured brand contrast ratios.
- Close-out block, including the owner's commands in order:
  `git push -u origin feat/angular-web-app`;
  `gh pr create --base main --head feat/angular-web-app --title "<exact title>" --body-file .git/vestalign-pr-body.md`;
  after the merge: `git switch main; git pull --ff-only; git branch -D feat/angular-web-app`.
- The Decisions delta (next free VA-D / VA-R / VA-Q numbers), already committed as the last commit.

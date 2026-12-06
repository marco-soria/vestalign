---
paths:
  - "src/frontend/**"
---

# Frontend rules (Angular)

- Package manager is **pnpm** only. Never run `npm`, `yarn` or `npx`; use `pnpm`, `pnpm exec`, `pnpm dlx`.
  Respect the `packageManager` field in `package.json` (pnpm 11.x, not `devEngines`), commit `pnpm-lock.yaml`, and use
  `pnpm install --frozen-lockfile` in CI and Dockerfiles.
- Follow current Angular practices: standalone components, signals for local state, `OnPush`, typed reactive forms,
  built-in control flow, lazy-loaded routes. No zone.js, no SSR (VA-D-014).
- UI text and error messages are in English.
- No business rules in the frontend. Profile, score, level, eligibility, ranking and citations come from the API as-is;
  the SPA never computes or re-sorts them (ADR-0002).
- All HTTP goes through typed API services in `core/api/`. URLs start from the runtime config's `apiBaseUrl` (empty =
  same origin); never hard-code an Api host.
- `public/runtime-config.json` is loaded and validated before bootstrap (contract row 10); unknown keys fail the start.
  Never commit `runtime-config.local.json`.
- The educational disclaimer (`shared/disclaimer-banner`, text verbatim from `docs/planning-baseline.md` section 1) is
  visible on every view, in both themes and at 320 px. It is never dismissible and never hidden by a route.
- UI library: Angular Material + CDK. Use its components before writing custom ones; buttons use the `matButton`
  attribute API. No third-party font or icon CDNs (system font stack).
- Component CSS uses `--mat-sys-*` and the app's `--va-*` tokens (`src/styles.css`) only, never literal colors, so light
  and dark both work. Every text pair meets WCAG AA 4.5:1 in both themes; record new ratios in the decisions delta.
- `ThemeService` (`core/theme/`) owns `color-scheme` on <html>; nothing else sets it. One button toggles light and dark
  (no stored choice follows the OS); the choice is stored in `localStorage` behind try/catch.
- Never colour alone: a state shows as text (plus colour if useful).
- Icons are inline SVGs registered once at startup with `MatIconRegistry.addSvgIconLiteral` from constant strings
  (attribution in `THIRD-PARTY-NOTICES.md`). No icon font, no `bypassSecurityTrust*` on anything but those constants.
- Semantic HTML, labelled inputs, keyboard-accessible controls with visible focus. A control that is not available yet
  stays focusable (`disabledInteractive`, `aria-disabled="true"`) and is described by its reason (`aria-describedby`).
- No inline scripts or event handlers, no `eval`, no third-party origins (CSP with the entry container, Brief #7).

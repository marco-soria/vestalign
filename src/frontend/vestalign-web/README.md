# vestalign-web

The VestAlign single-page app (Angular 22, pnpm only). Run it through Aspire from the repository root:
`pwsh scripts/dev-session.ps1 -StartAspire`. The `web` resource serves it on http://localhost:4200 and proxies `/api`,
`/health` and `/alive` to the Api (`proxy.conf.js`).

From this folder:

```powershell
pnpm install --frozen-lockfile
pnpm lint
pnpm test          # watch mode; runs once when CI is set
pnpm build
```

Never use `npm`, `yarn` or `npx`. The rules are in `.claude/rules/frontend.md`.

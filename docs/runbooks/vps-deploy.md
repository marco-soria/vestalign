# VPS deploy (`ms-prod-1`)

How VestAlign reaches the VPS after a merge to `main`, and how to roll back (VA-D-401; FinGuard D-504, D-505). Server
setup, the Tailscale ACL, backups and the monthly checklist live in `marcosoria-infra` (`docs/runbooks/`).

## How a deploy runs
1. A push to `main` runs `ci.yml`. When it succeeds, `images.yml` builds both images once, smoke-tests them, pushes the
   full-SHA tags and moves `main` to the same digests.
2. The `deploy` job in `images.yml` starts after the `images` job, in the GitHub environment `production`, in the
   concurrency group `ms-prod-vestalign` (runs queue, never cancel each other). By hand: run `images` with
   `deploy: true`.
3. **Gate.** The first step reads `DEPLOY_ENABLED` and asks the GitHub API for the head of `main`. It writes one line to
   the job summary and stops the deploy unless both hold:
   - `Skipped: disabled` when `DEPLOY_ENABLED` is not `true`;
   - `Skipped: stale commit` when the commit is no longer the head of `main` (the newer run deploys);
   - `Deploying <sha>` otherwise.
   The variable is read in a step because environment variables are not available to a job-level `if`.
4. **Tailscale.** `tailscale/github-action` joins the tailnet with the OAuth client (secrets `TS_OAUTH_CLIENT_ID`,
   `TS_OAUTH_SECRET`) as an ephemeral, preauthorized node tagged `tag:ci`. The ACL allows `tag:ci` only
   `ms-prod-1:3000`. The node is removed when the job ends.
5. **Dokploy.** `POST http://<DOKPLOY_HOST>:3000/api/compose.deploy` with `{"composeId": <DOKPLOY_COMPOSE_ID>}` and the
   `x-api-key` header (secret `DOKPLOY_API_KEY`). `curl --fail-with-body` fails the job on any non-2xx answer. Dokploy
   keeps `IMAGE_TAG=main` with `pull_policy: always`, so it pulls the images just moved to this SHA.
6. **Verification.** The job checks out `marco-soria/marcosoria-infra` at a pinned commit and runs
   `scripts/verify-release.ps1 -Url <APP_URL> -Sha <full sha> -WaitSeconds 300`: it polls `/version.json`,
   `/api/v1/version` and `/health` until they serve the SHA, then runs the eight checks. The receipt goes to the job
   summary; a non-zero exit fails the job. "Dokploy accepted" alone is never a success.

Configuration (environment `production`; no values in the repository): secrets `TS_OAUTH_CLIENT_ID`,
`TS_OAUTH_SECRET`, `DOKPLOY_API_KEY`; variables `DEPLOY_ENABLED`, `DOKPLOY_HOST` (`ms-prod-1`), `DOKPLOY_COMPOSE_ID`,
`APP_URL` (`https://vestalign.marcosoria.dev`). The Dokploy API key has an expiry: renew it before that date.

To move the verification script, change the pinned `ref` of the `marcosoria-infra` checkout in `images.yml` in a PR.

## Data bootstrap after the first deploy
A new database has the catalog and the embeddings seed (both imported at startup) but no prospectuses: citations read
"not loaded yet" and exploration finds nothing. Ingest them once, by hand, after the first deploy has been verified
(VA-R-048):

1. Copy your admin bearer token (an account with the `Catalog.Admin` role, for example from the browser's network tab).
   Do not paste it on the command line: the PowerShell history would keep it.
2. From the repository root:
   ```powershell
   $t = Read-Host -MaskInput 'Admin bearer token'
   pwsh scripts/ingest-prospectuses.ps1 -BaseUrl https://vestalign.marcosoria.dev -Token $t `
     -PauseSeconds 7 -SeedFile samples/embeddings/prospectus-embeddings-2026-12-07.json
   Remove-Variable t
   ```
   The fetch endpoint uses the `uploads` rate limit (10 per minute per user), so `-PauseSeconds 7` keeps the run under
   the limit; it takes about five minutes for 37 funds. Use the newest seed file in `samples/embeddings/`. The script
   prints a table (ticker, status, pages, sections, warnings, hash) and never prints the token.
3. Read the result:
   - `Created`, `Unchanged` or `Reinstated` rows are done. A rerun is safe: an unchanged PDF answers `Unchanged`.
   - A `422 Prospectus.*` row means Vanguard did not serve a PDF to the VPS. List those tickers and stop; do not retry
     in a loop. Citations for them link to the source instead.
   - A `429 RateLimit.Exceeded` row: wait a minute and rerun with `-Tickers` for those funds only.
   - The last lines list the funds "Excluded from exploration (PDF changed since the seed)", or `none`. Their vectors
     no longer match the stored document, so similar-fund and risk-topic exploration skips them. Citations still work.
4. If any fund is excluded, regenerate the seed locally after ingesting the same PDFs (VA-R-032;
   `docs/dev-environment.md`, "Regenerate the embeddings seed") and ship it in its own PR. The deploy imports the new
   seed at startup; no rerun on the VPS is needed while the PDFs stay the same.

## Roll back
Rollback is by full SHA in Dokploy, never by editing the workflow:
1. Find the last good full SHA (an earlier green `deploy` receipt, or the GHCR full-SHA tags).
2. Set `DEPLOY_ENABLED=false` in the `production` environment. While Dokploy's `IMAGE_TAG` holds a rollback SHA, every
   CI deploy redeploys that SHA and its verification fails.
3. In Dokploy, open the VestAlign compose service, set `IMAGE_TAG` to that full SHA and click **Deploy**.
4. Verify: `pwsh scripts/verify-release.ps1 -Url https://vestalign.marcosoria.dev -Sha <that sha> -WaitSeconds 300`
   from `marcosoria-infra`.
5. Fix forward on `main`. Then set `IMAGE_TAG` back to `main` and click **Deploy**. Only after `IMAGE_TAG` is back to
   `main`, set `DEPLOY_ENABLED=true` again.

## Troubleshooting
- The Dokploy call fails with "could not resolve host ms-prod-1": MagicDNS was not active in the runner. Check the
  Tailscale action's DNS setting (no `--accept-dns=false` in `args`) and that MagicDNS is on for the tailnet.
- The Dokploy call times out or is refused: check the ACL test for `tag:ci` to `ms-prod-1:3000` and that the node
  joined with `tag:ci` (Tailscale admin console, Machines).
- `401` or `403` from Dokploy: the API key expired or belongs to another repository; create a new one and update the
  `DOKPLOY_API_KEY` secret.
- Verification times out on the SHA: Dokploy did not pull the new images. Check `IMAGE_TAG=main` on the service and the
  deployment log in Dokploy.

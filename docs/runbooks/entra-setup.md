# Runbook: Entra External ID setup (ADR-0006)

Owner steps in the Microsoft Entra admin center (entra.microsoft.com), plus a local check. The values you write down
are identifiers, not passwords. Still, keep them out of the repo, of published screenshots and of shared
transcripts. This runbook uses placeholders only: `<tenant-id>`, `<subdomain>`, `<api-client-id>`, `<web-client-id>`.

## Part A: the identity setup

### What exists (done by the owner before Brief #6)

1. **External tenant** `vestalignid` (subdomain `<subdomain>`), linked to the owner's Azure subscription for billing.
   Every step below happens in this tenant (settings icon, Directories + subscriptions).
2. **`VestAlign API` registration**, accounts in this directory only, no redirect URI (`<api-client-id>`):
   - Expose an API: Application ID URI `api://<api-client-id>` (the default).
   - Scope `access_as_user`, who can consent "Admins only", state Enabled.
   - Manifest: `"accessTokenAcceptedVersion": 2` (v2 access tokens; without them key retrieval fails, IDX20804).
3. **`VestAlign Web` registration**, this directory only, platform **Single-page application**, redirect URI
   `http://localhost:4200` (`<web-client-id>`):
   - API permissions: `VestAlign API` → Delegated → `access_as_user`, admin consent granted.
   - Authentication: no implicit grant box ticked (MSAL uses the authorization code flow with PKCE).
4. **Email one-time passcode** enabled (External Identities, All identity providers).
5. **User flow `SignUpSignIn`**: identity provider "Email accounts: Email one-time passcode", no user attributes
   collected, application `VestAlign Web` added.

### The `Catalog.Admin` app role

6. App registrations → `VestAlign API` → App roles → Create app role:
   - Display name `Catalog administrator`, allowed member types **Users/Groups**, value `Catalog.Admin`,
     description "Manages the instrument catalog", enabled. Apply.
7. Enterprise applications → `VestAlign API` → Users and groups → Add user/group: pick your test user (it exists after
   its first sign-in, Part B step 4) and the role `Catalog administrator`. Assign.
   - **Assign the end user, not your admin account.** The email one-time passcode sign-up creates a separate end user
     in the tenant, with a GUID-shaped user principal name and the display name `unknown`. It is not the account you
     use for the admin center. Find it in Users after the first sign-in and assign the role to that user.
   - **Sign out, then sign in again.** The role reaches the Api as the `roles` claim of the access token, and the
     token cached before the assignment has no such claim. After the new sign-in, `GET /api/v1/me` returns
     `"isCatalogAdmin": true`.

## Part B: local configuration and sign-in check

1. Put the Api's identifiers in the AppHost secret store. Each command prompts for the value, so it stays out of the
   shell history:
   ```powershell
   aspire secret set Entra:TenantId --apphost src/backend/VestAlign.AppHost/VestAlign.AppHost.csproj
   aspire secret set Entra:TenantSubdomain --apphost src/backend/VestAlign.AppHost/VestAlign.AppHost.csproj
   aspire secret set Entra:ApiClientId --apphost src/backend/VestAlign.AppHost/VestAlign.AppHost.csproj
   ```
   With `Entra:TenantId` set, the AppHost gives the Api `Authentication__Schemes__Bearer__Authority`
   (`https://<subdomain>.ciamlogin.com/<tenant-id>/v2.0`) and `Authentication__Schemes__Bearer__Audience`
   (`<api-client-id>`), and the development sign-in is off.
2. Create `src/frontend/vestalign-web/public/runtime-config.local.json`. It is gitignored; never commit it.
   ```json
   {
     "apiBaseUrl": "",
     "auth": {
       "mode": "entra",
       "clientId": "<web-client-id>",
       "authority": "https://<subdomain>.ciamlogin.com/<tenant-id>",
       "apiScope": "api://<api-client-id>/access_as_user",
       "redirectUri": "http://localhost:4200"
     }
   }
   ```
   Create it before starting Aspire: the dev server reads `public/` when it starts.
3. Start: `pwsh scripts/dev-session.ps1 -StartAspire`. Open `http://localhost:4200`.
4. Click **Sign in**, then sign up with a real email address and enter the code from the email. The header shows
   **Sign out**. The first sign-in provisions your user (`POST /api/v1/me`).
5. Assign the role (Part A, step 7), sign out and sign in again: the header shows the **Catalog admin** badge.
6. Stop: `pwsh scripts/dev-session.ps1 -Stop`.

To use the development sign-in on this machine without deleting anything, start with
`pwsh scripts/dev-session.ps1 -StartAspire -DevAuth`: it blanks `Entra__TenantId` for that run and moves
`runtime-config.local.json` aside until `-Stop` puts it back.

### Troubleshooting sign-in

- **Sign-in completes, then every call answers 401.** The Api rejects the token. `apiScope` must use the API
  registration's client id, not the web app's, and the `Entra:ApiClientId` secret must hold the same id. Then compare
  the token's `iss` with the issuer in
  `https://<subdomain>.ciamlogin.com/<tenant-id>/v2.0/.well-known/openid-configuration`, and check that `aud` is
  `<api-client-id>` and `scp` contains `access_as_user` (browser developer tools; never paste a token into a website).
- **403 on every call.** The token has no `access_as_user` scope: check the web app's API permission and its admin
  consent (Part A, step 3).
- **`AADSTS500011` and the authorize URL's `scope` contains `%0d%0a`.** A pasted value has a trailing newline. Set
  the secret again; the Api refuses whitespace in its authority and audience at startup.
- **No admin badge after assigning the role.** Sign out and in again: roles are read from a new token.

## Part C: the VPS origin (Phase 6)

1. App registrations → `VestAlign Web` → Authentication → Single-page application → Add URI: `https://<vps-origin>`
   (exactly the origin the joint deployment serves, no trailing slash). Save.
2. The deployed web app's `runtime-config.json` uses that origin as `redirectUri`; the Api's environment carries
   `Authentication__Schemes__Bearer__Authority` and `Authentication__Schemes__Bearer__Audience` (contract row 9).
3. Sign in on the VPS origin and repeat Part B steps 4–5.

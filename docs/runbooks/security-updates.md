# Monthly security update (.NET servicing)

Run once a month after Patch Tuesday (Microsoft ships .NET servicing then), and whenever CI's NuGet audit or
`pnpm audit` fails. Same routine as FinGuard D-519, adapted to VestAlign. One PR per run, branch
`fix/<month>-<year>-security-update`.

## 1. Read the release metadata
```powershell
$rel = Invoke-RestMethod https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json
$rel.'latest-release'; $rel.'latest-sdk'
$rel.releases[0] | Select-Object release-version, release-date, security
```
Note the runtime (`10.0.N`) and the SDK in the band `global.json` uses (4xx today).

## 2. Compare and bump what is behind
| Where | What to check |
| --- | --- |
| `global.json` | `sdk.version` is the latest SDK of the band. CI installs from this file |
| `Directory.Packages.props` | `MicrosoftNet10Version` equals the runtime. `MicrosoftExtensions10Version` is a separate train: bump only to a newer 10.x |
| Advisory pins in `Directory.Packages.props` | For each transitive pin (comment names the advisory), remove it, restore, and run the vulnerable check. Keep the pin only if the check fails without it |
| `ContainerBaseImage` in `src/backend/VestAlign.Api/VestAlign.Api.csproj` | Tag names the exact runtime (`aspnet:10.0.N-noble-chiseled-extra`), digest is that tag's index digest |
| `src/frontend/vestalign-web/Dockerfile` | Dependabot covers it; refresh by hand only if an advisory needs it |

Resolve the base image digest:
```powershell
docker buildx imagetools inspect mcr.microsoft.com/dotnet/aspnet:10.0.N-noble-chiseled-extra   # "Digest:" line
```
Never take a digest from a moving tag without checking that the exact servicing tag returns the same one.

## 3. Verify
```powershell
dotnet --version                                                  # the SDK from global.json
dotnet list VestAlign.slnx package --vulnerable --include-transitive
cd src/frontend/vestalign-web; pnpm audit --audit-level high; cd ../../..
dotnet format --verify-no-changes
dotnet build -c Release
dotnet test --solution VestAlign.slnx                             # Docker running
dotnet publish src/backend/VestAlign.Api -c Release -t:PublishContainer -p:ContainerImageTag=secupdate
docker run --rm --entrypoint dotnet vestalign-api:secupdate --list-runtimes   # expect 10.0.N
pwsh scripts/compose-smoke.ps1
```
Check the decisions guard before the PR: `git diff --numstat main...HEAD -- docs/decisions.md` shows 0 deletions.

## 4. Record and ship
- `docs/decisions.md`: a new delta with the next free `VA-D-###` / `VA-R-###` IDs (versions, digest, results).
- `docs/dev-environment.md`: the SDK and runtime in "Prerequisites".
- PR title `fix: apply the <Month> <year> .NET servicing release (10.0.N)`. After merge, check that the CI `deploy`
  job verifies the new SHA on the VPS.

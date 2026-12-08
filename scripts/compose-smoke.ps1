#!/usr/bin/env pwsh
# Compose smoke test (ADR-0008, adapted from FinGuard D-466): builds both images, starts deploy/compose/docker-compose.yaml
# with compose.local.yml (PostgreSQL 18 in tmpfs, host port for web) and checks the entry container from the host.
# Always ends with `docker compose down`, without -v: the stack creates no volume. Runs on Windows and on Linux CI
# runners. Placeholder Entra ids only.
# images.yml passes -ApiImage, -WebImage and -Sha: it smoke-tests the exact images it then publishes (build once).
[CmdletBinding()]
param(
    # Reuse vestalign-api:smoke and vestalign-web:smoke from an earlier run.
    [switch] $SkipBuild,
    [int] $WebPort = 18080,
    # The commit SHA baked into the images and expected from both version endpoints and labels; "dev" for local builds.
    [ValidatePattern('^([0-9a-f]{40}|dev)$')]
    [string] $Sha = 'dev',
    # Existing local images to test instead of building (both or neither).
    [string] $ApiImage,
    [string] $WebImage
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = Split-Path -Parent $PSScriptRoot
$compose = Join-Path $root 'deploy/compose'
$project = 'vestalign-smoke'
$base = "http://localhost:$WebPort"
$webClientId = '00000000-0000-4000-8000-0000000000b1'
$failures = [System.Collections.Generic.List[string]]::new()

function Invoke-Native([string] $what, [scriptblock] $command) {
    & $command
    if ($LASTEXITCODE -ne 0) { throw "$what failed with exit code $LASTEXITCODE." }
}

function Check([string] $name, [bool] $passed, [string] $detail = '') {
    if ($passed) { Write-Host "PASS $name" } else { Write-Host "FAIL $name $detail"; $failures.Add($name) }
}

# One request; never throws on 4xx/5xx.
function Get-Url([string] $path, [hashtable] $headers = @{}) {
    Invoke-WebRequest -Uri "$base$path" -Headers $headers -SkipHttpErrorCheck -TimeoutSec 15
}

if ([bool]$ApiImage -ne [bool]$WebImage) { throw 'Pass both -ApiImage and -WebImage, or neither.' }
$given = [bool]$ApiImage
if (-not $given) {
    $ApiImage = 'vestalign-api:smoke'
    $WebImage = 'vestalign-web:smoke'
}
if (-not $given -and -not $SkipBuild) {
    Invoke-Native 'web image build' {
        docker build --build-arg "VESTALIGN_SHA=$Sha" --tag $WebImage (Join-Path $root 'src/frontend/vestalign-web')
    }
    Invoke-Native 'api image build' {
        dotnet publish (Join-Path $root 'src/backend/VestAlign.Api/VestAlign.Api.csproj') -c Release -t:PublishContainer `
            -p:ContainerRuntimeIdentifier=linux-x64 -p:ContainerImageTags=smoke "-p:VestAlignSha=$Sha"
    }
}

# Static shape of the VPS compose file (contract v5): Dokploy's Domains tab adds the Traefik labels and dokploy-network
# to web, the shared PostgreSQL is a separate Dokploy service and the Aspire dashboard stays off the VPS. So: no Traefik
# labels, no dokploy-network, no database or dashboard service and no published ports on any service.
$shapeVariables = @{ API_IMAGE = 'api'; WEB_IMAGE = 'web'; VESTALIGN_DB_CONNECTION_STRING = 'x'; ENTRA_TENANT_ID = 'x'
    ENTRA_TENANT_SUBDOMAIN = 'x'; ENTRA_API_CLIENT_ID = 'x'; ENTRA_WEB_CLIENT_ID = 'x'; ENTRA_REDIRECT_URI = 'x'
    TRUSTED_PROXY_CIDR = '' }
$shapeSaved = @{}
foreach ($key in $shapeVariables.Keys) {
    $shapeSaved[$key] = [Environment]::GetEnvironmentVariable($key)
    [Environment]::SetEnvironmentVariable($key, $shapeVariables[$key])
}
try {
    $rendered = docker compose --project-name vestalign-shape -f (Join-Path $compose 'docker-compose.yaml') config --format json
    if ($LASTEXITCODE -ne 0) { throw "docker compose config failed with exit code $LASTEXITCODE." }
}
finally {
    foreach ($key in $shapeSaved.Keys) { [Environment]::SetEnvironmentVariable($key, $shapeSaved[$key]) }
}
$shape = ($rendered -join "`n") | ConvertFrom-Json -AsHashtable
$serviceNames = @($shape['services'].Keys)
Check 'docker-compose.yaml has only the api and web services' (
    ($serviceNames | Sort-Object) -join ',' -eq 'api,web') "($($serviceNames -join ','))"
Check 'docker-compose.yaml publishes no ports' (
    -not ($shape['services'].Values | Where-Object { $_['ports'] })) ''
Check 'docker-compose.yaml has no Traefik labels' (-not ($rendered -match 'traefik')) ''
Check 'docker-compose.yaml has no dokploy-network' (-not ($rendered -match 'dokploy')) ''

# Smoke-only override: three anonymous requests per minute per client address (the version check uses one), so the
# fourth shows which address the api saw.
$override = Join-Path ([System.IO.Path]::GetTempPath()) "vestalign-smoke-$([guid]::NewGuid().ToString('N')).yml"
Set-Content -Path $override -Value @"
services:
  api:
    environment:
      RateLimiting__AnonymousPerMinute: "3"
"@

$password = [guid]::NewGuid().ToString('N')
$variables = @{
    API_IMAGE                      = $ApiImage
    WEB_IMAGE                      = $WebImage
    WEB_PORT                       = "$WebPort"
    LOCAL_POSTGRES_PASSWORD        = $password
    VESTALIGN_DB_CONNECTION_STRING = "Host=postgres;Database=vestalign;Username=vestalign;Password=$password"
    ENTRA_TENANT_ID                = '00000000-0000-4000-8000-0000000000e1'
    ENTRA_TENANT_SUBDOMAIN         = 'example'
    ENTRA_API_CLIENT_ID            = '00000000-0000-4000-8000-0000000000a1'
    ENTRA_WEB_CLIENT_ID            = $webClientId
    ENTRA_REDIRECT_URI             = $base
    TRUSTED_PROXY_CIDR             = ''
}
$saved = @{}
foreach ($key in $variables.Keys) {
    $saved[$key] = [Environment]::GetEnvironmentVariable($key)
    [Environment]::SetEnvironmentVariable($key, $variables[$key])
}

$files = @('-f', (Join-Path $compose 'docker-compose.yaml'), '-f', (Join-Path $compose 'compose.local.yml'), '-f', $override)
$stackDown = $false
try {
    Invoke-Native 'docker compose up' { docker compose --project-name $project @files up --detach }

    # The api applies its migrations at start; /health through the entry container answers once it is ready.
    $health = $null
    foreach ($attempt in 1..60) {
        try { $health = Get-Url '/health' } catch { $health = $null }
        if ($health -and $health.StatusCode -eq 200) { break }
        Start-Sleep -Seconds 2
    }
    Check 'GET /health through web is 200' ($health -and $health.StatusCode -eq 200)

    $index = Get-Url '/'
    $csp = [string]$index.Headers['Content-Security-Policy']
    Check 'GET / serves the SPA' ($index.StatusCode -eq 200 -and $index.Content -match '<app-root')
    Check 'GET / has the CSP header' ($csp -match "frame-ancestors 'none'" -and $csp -match "connect-src 'self' https://\*\.ciamlogin\.com;")
    Check 'GET / is not cached' ([string]$index.Headers['Cache-Control'] -eq 'no-store')

    $route = Get-Url '/profile/some-client-route'
    Check 'A client-side route falls back to index.html' ($route.StatusCode -eq 200 -and $route.Content -match '<app-root')

    $configResponse = Get-Url '/runtime-config.json'
    $config = $configResponse.Content | ConvertFrom-Json
    Check 'runtime-config.json reflects the environment' (
        [string]$configResponse.Headers['Cache-Control'] -eq 'no-store' -and
        $config.apiBaseUrl -eq '' -and $config.auth.mode -eq 'entra' -and $config.auth.clientId -eq $webClientId -and
        $config.auth.authority -eq 'https://example.ciamlogin.com/00000000-0000-4000-8000-0000000000e1' -and
        $config.auth.apiScope -eq 'api://00000000-0000-4000-8000-0000000000a1/access_as_user' -and
        $config.auth.redirectUri -eq $base)

    # Release verification (contract rows 15-16): both version endpoints and both image labels carry the build's SHA.
    $webVersion = Get-Url '/version.json'
    Check "GET /version.json is $Sha, no-store" (
        $webVersion.StatusCode -eq 200 -and ($webVersion.Content | ConvertFrom-Json).sha -ceq $Sha -and
        [string]$webVersion.Headers['Cache-Control'] -eq 'no-store') "($($webVersion.StatusCode))"
    $apiVersion = Get-Url '/api/v1/version'
    Check "GET /api/v1/version is $Sha, no-store" (
        $apiVersion.StatusCode -eq 200 -and ($apiVersion.Content | ConvertFrom-Json).sha -ceq $Sha -and
        [string]$apiVersion.Headers['Cache-Control'] -eq 'no-store') "($($apiVersion.StatusCode))"
    foreach ($image in $ApiImage, $WebImage) {
        $revision = docker image inspect --format '{{ index .Config.Labels "org.opencontainers.image.revision" }}' $image
        Check "$image has revision label $Sha" ($LASTEXITCODE -eq 0 -and $revision -ceq $Sha) "($revision)"
    }

    # Anonymous limit 3 per minute per client address, one already used by /api/v1/version (/health and /alive are
    # exempt). With TRUSTED_PROXY_CIDR empty the entry container replaces X-Forwarded-For with the TCP peer, so a
    # spoofed value still lands in the same partition: the third request here is 429 (contract row 7).
    $meta = Get-Url '/api/v1/meta'
    Check 'GET /api/v1/meta is 200 with the disclaimer' (
        $meta.StatusCode -eq 200 -and ($meta.Content | ConvertFrom-Json).disclaimer -match 'educational') "($($meta.StatusCode))"
    $me = Get-Url '/api/v1/me'
    Check 'GET /api/v1/me without a token is 401' ($me.StatusCode -eq 401) "($($me.StatusCode))"
    $spoofed = Get-Url '/api/v1/me' @{ 'X-Forwarded-For' = '203.0.113.10' }
    Check 'A spoofed X-Forwarded-For does not change the rate-limit partition' ($spoofed.StatusCode -eq 429) "($($spoofed.StatusCode))"

    # The precomputed context catalog (ADR-0010): the smoke cannot sign in to read a recommendation, so the Api's startup
    # line stands in for it. A draft, an old prompt version or a missing key would show fewer entries or some dropped.
    # Contract row 8: outside Development every api log line is one JSON object (ServiceDefaults' JSON console).
    $apiLines = @(docker compose --project-name $project @files logs --no-color --no-log-prefix api |
        Where-Object { $_.Trim() })
    $notJson = @($apiLines | Where-Object { try { $null = $_ | ConvertFrom-Json; $false } catch { $true } })
    Check "Every api log line is a JSON object ($($apiLines.Count) lines)" (
        $apiLines.Count -gt 0 -and $notJson.Count -eq 0) "($($notJson.Count) not JSON, first: $($notJson | Select-Object -First 1))"
    $messages = @($apiLines | ForEach-Object { try { ($_ | ConvertFrom-Json).Message } catch { } }) -join "`n"
    Check 'The Api logged its migrations at startup' ($messages -match 'Database migrated: \d+ pending migration')
    Check 'The Api logged its catalog import at startup' ($messages -match 'Catalog (snapshot \S+ imported|is current at snapshot)')
    Check 'The Api logged its embeddings import at startup' ($messages -match 'Embeddings (seed \S+ imported|are current with seed)')
    Check 'The Api loaded the reviewed context catalog (5 entries, none dropped)' (
        $messages -match 'Context catalog: version \d+, 5 entries, 0 dropped, reviewed \d{4}-\d{2}-\d{2}')

    # Memory of the contract's row 12: informational, no threshold yet.
    $apiContainer = docker compose --project-name $project @files ps --quiet api
    docker stats --no-stream --format 'table {{.Name}}\t{{.MemUsage}}\t{{.CPUPerc}}' $apiContainer
}
finally {
    if ($failures.Count -gt 0) {
        docker compose --project-name $project @files logs --no-color --tail 80
    }

    docker compose --project-name $project @files down --remove-orphans
    $stackDown = $LASTEXITCODE -eq 0
    Write-Host "compose stack down: $(if ($stackDown) { 'yes' } else { 'NO' })"
    Remove-Item -Force $override -ErrorAction SilentlyContinue
    foreach ($key in $saved.Keys) { [Environment]::SetEnvironmentVariable($key, $saved[$key]) }
}

if ($failures.Count -gt 0) { throw "Compose smoke failed: $($failures -join '; ')." }
if (-not $stackDown) { throw 'docker compose down failed.' }
Write-Host 'Compose smoke passed.'

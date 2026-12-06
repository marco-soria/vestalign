#!/usr/bin/env pwsh
# Compose smoke test (ADR-0008, adapted from FinGuard D-466): builds both images, starts deploy/compose/docker-compose.yaml
# with compose.local.yml (PostgreSQL 18 in tmpfs, host port for web) and checks the entry container from the host.
# Always ends with `docker compose down`, without -v: the stack creates no volume. Runs on Windows and on Linux CI
# runners. Placeholder Entra ids only.
[CmdletBinding()]
param(
    # Reuse vestalign-api:smoke and vestalign-web:smoke from an earlier run.
    [switch] $SkipBuild,
    [int] $WebPort = 18080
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

if (-not $SkipBuild) {
    Invoke-Native 'web image build' { docker build --tag vestalign-web:smoke (Join-Path $root 'src/frontend/vestalign-web') }
    Invoke-Native 'api image build' {
        dotnet publish (Join-Path $root 'src/backend/VestAlign.Api/VestAlign.Api.csproj') -c Release -t:PublishContainer `
            -p:ContainerRuntimeIdentifier=linux-x64 -p:ContainerImageTags=smoke
    }
}

# Smoke-only override: two anonymous requests per minute per client address, so the third shows which address the api
# saw.
$override = Join-Path ([System.IO.Path]::GetTempPath()) "vestalign-smoke-$([guid]::NewGuid().ToString('N')).yml"
Set-Content -Path $override -Value @"
services:
  api:
    environment:
      RateLimiting__AnonymousPerMinute: "2"
"@

$password = [guid]::NewGuid().ToString('N')
$variables = @{
    API_IMAGE                      = 'vestalign-api:smoke'
    WEB_IMAGE                      = 'vestalign-web:smoke'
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

    # Anonymous limit 2 per minute per client address (/health and /alive are exempt). With TRUSTED_PROXY_CIDR empty
    # the entry container replaces X-Forwarded-For with the TCP peer, so a spoofed value still lands in the same
    # partition: the third request is 429 (contract row 7).
    $meta = Get-Url '/api/v1/meta'
    Check 'GET /api/v1/meta is 200 with the disclaimer' (
        $meta.StatusCode -eq 200 -and ($meta.Content | ConvertFrom-Json).disclaimer -match 'educational') "($($meta.StatusCode))"
    $me = Get-Url '/api/v1/me'
    Check 'GET /api/v1/me without a token is 401' ($me.StatusCode -eq 401) "($($me.StatusCode))"
    $spoofed = Get-Url '/api/v1/me' @{ 'X-Forwarded-For' = '203.0.113.10' }
    Check 'A spoofed X-Forwarded-For does not change the rate-limit partition' ($spoofed.StatusCode -eq 429) "($($spoofed.StatusCode))"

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

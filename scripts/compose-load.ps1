#!/usr/bin/env pwsh
# Memory of the api under a fixed request mix (contract row 12, Brief #21). Starts the Compose stack with the smoke images
# (run scripts/compose-smoke.ps1 first to build vestalign-api:smoke and vestalign-web:smoke), runs the mix through the web
# entry container for -Minutes with -Workers parallel loops (each pausing -PauseMs per iteration), samples `docker stats` for the api every 2 s, then idles
# -SettleSeconds. Prints baseline, peak, end-of-load and settled memory plus the status codes. Each run starts a fresh
# stack and always ends with `docker compose down`. No load-testing tool: Invoke-WebRequest only. Placeholder ids only.
#   -Mix Anonymous      Production as deployed (default limits): health, alive, version, meta, methodology, catalog (401).
#   -Mix Authenticated  adds deploy/compose/compose.measure.yml: Development with /dev/token and raised limits; create an
#                       assessment, create its recommendation, read it, similar funds, a risk topic, a catalog page.
[CmdletBinding()]
param(
    [ValidateSet('Authenticated', 'Anonymous')]
    [string] $Mix = 'Authenticated',
    [int] $Minutes = 3,
    [int] $Workers = 4,
    # Pause after each mix iteration per worker. Unpaced, the entry container runs out of source ports: nginx opens one
    # upstream connection per request (no keepalive with a variable proxy_pass) and fails with 502 (VA-R-040).
    [int] $PauseMs = 250,
    [int] $SettleSeconds = 60,
    [int] $Runs = 1,
    [int] $WebPort = 18080,
    [int] $ApiPort = 18081
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = Split-Path -Parent $PSScriptRoot
$compose = Join-Path $root 'deploy/compose'
$project = 'vestalign-load'
$base = "http://localhost:$WebPort"
$files = @('-f', (Join-Path $compose 'docker-compose.yaml'), '-f', (Join-Path $compose 'compose.local.yml'))
if ($Mix -eq 'Authenticated') { $files += @('-f', (Join-Path $compose 'compose.measure.yml')) }

# "123.4MiB / 15.46GiB" -> 123.4 (MiB); null when docker stats printed nothing usable.
function ConvertTo-MiB([string] $usage) {
    if ($usage -notmatch '^\s*([\d.]+)\s*([KMG]i?B)') { return $null }
    $value = [double]::Parse($Matches[1], [cultureinfo]::InvariantCulture)
    switch -Regex ($Matches[2]) { '^K' { $value / 1024 } '^M' { $value } '^G' { $value * 1024 } }
}

function Get-ApiMiB([string] $container) {
    ConvertTo-MiB (docker stats --no-stream --format '{{.MemUsage}}' $container)
}

$password = [guid]::NewGuid().ToString('N')
$variables = @{
    API_IMAGE                      = 'vestalign-api:smoke'
    WEB_IMAGE                      = 'vestalign-web:smoke'
    WEB_PORT                       = "$WebPort"
    API_MEASURE_PORT               = "$ApiPort"
    LOCAL_POSTGRES_PASSWORD        = $password
    VESTALIGN_DB_CONNECTION_STRING = "Host=postgres;Database=vestalign;Username=vestalign;Password=$password"
    ENTRA_TENANT_ID                = '00000000-0000-4000-8000-0000000000e1'
    ENTRA_TENANT_SUBDOMAIN         = 'example'
    ENTRA_API_CLIENT_ID            = '00000000-0000-4000-8000-0000000000a1'
    ENTRA_WEB_CLIENT_ID            = '00000000-0000-4000-8000-0000000000b1'
    ENTRA_REDIRECT_URI             = $base
    TRUSTED_PROXY_CIDR             = ''
}
$saved = @{}
foreach ($key in $variables.Keys) {
    $saved[$key] = [Environment]::GetEnvironmentVariable($key)
    [Environment]::SetEnvironmentVariable($key, $variables[$key])
}

# Balanced, 6-10 years: primary pick VBIAX (golden case), so similar funds always have a source.
$questions = @('C1_HORIZON', 'C2_EMERGENCY_FUND', 'C3_SHARE_OF_ASSETS', 'C4_INCOME_STABILITY', 'C5_LIQUIDITY_NEED',
    'T1_DRAWDOWN_REACTION', 'T2_PRIMARY_GOAL', 'T3_RANGE_CHOICE', 'T4_LOSS_EXPERIENCE', 'T5_KNOWLEDGE')
$options = @('Y6_10', 'M3_6', 'P25_50', 'VARIABLE', 'NO', 'HOLD', 'GROWTH_AND_INCOME', 'C', 'NO_SUCH_FALL', 'NONE')
$submission = @{
    policyVersion = 1
    answers       = @(0..9 | ForEach-Object { @{ questionCode = $questions[$_]; optionCode = $options[$_] } })
} | ConvertTo-Json -Depth 4 -Compress

$results = [System.Collections.Generic.List[object]]::new()
try {
    foreach ($run in 1..$Runs) {
        try {
            docker compose --project-name $project @files up --detach 2>&1 | Out-Null
            if ($LASTEXITCODE -ne 0) { throw "docker compose up failed with exit code $LASTEXITCODE." }
            $ready = $false
            foreach ($attempt in 1..90) {
                try { $ready = (Invoke-WebRequest "$base/health" -SkipHttpErrorCheck -TimeoutSec 5).StatusCode -eq 200 } catch { }
                if ($ready) { break }
                Start-Sleep -Seconds 2
            }
            if (-not $ready) { throw 'The stack did not become healthy.' }
            $container = docker compose --project-name $project @files ps --quiet api
            Start-Sleep -Seconds 10
            $baseline = Get-ApiMiB $container

            $token = $null
            $topic = $null
            if ($Mix -eq 'Authenticated') {
                $token = (Invoke-RestMethod -Method Post "http://127.0.0.1:$ApiPort/dev/token" -ContentType 'application/json' `
                        -Body '{"user":"investor"}').accessToken
                $headers = @{ Authorization = "Bearer $token" }
                Invoke-RestMethod -Method Post "$base/api/v1/me" -Headers $headers | Out-Null
                $topic = (Invoke-RestMethod "$base/api/v1/risk-topics" -Headers $headers).codes[0]
            }

            $samples = [System.Collections.Concurrent.ConcurrentBag[double]]::new()
            $sampler = Start-ThreadJob -ArgumentList $container, $samples -ScriptBlock {
                param($container, $samples)
                while ($true) {
                    $usage = docker stats --no-stream --format '{{.MemUsage}}' $container
                    if ($usage -match '^\s*([\d.]+)\s*([KMG]i?B)') {
                        $value = [double]::Parse($Matches[1], [cultureinfo]::InvariantCulture)
                        $samples.Add($(switch -Regex ($Matches[2]) { '^K' { $value / 1024 } '^M' { $value } '^G' { $value * 1024 } }))
                    }
                    Start-Sleep -Seconds 2
                }
            }

            $deadline = (Get-Date).AddMinutes($Minutes)
            $codes = 1..$Workers | ForEach-Object -ThrottleLimit $Workers -Parallel {
                $base = $using:base; $deadline = $using:deadline; $token = $using:token; $topic = $using:topic
                $submission = $using:submission; $pauseMs = $using:PauseMs
                # One keep-alive client per worker: Invoke-WebRequest opens a connection per call and exhausts the
                # client's ephemeral ports within a minute.
                $client = [System.Net.Http.HttpClient]::new()
                $client.Timeout = [timespan]::FromSeconds(30)
                if ($token) { $client.DefaultRequestHeaders.Authorization = [System.Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer', $token) }
                # Code 0 = the request failed on the client (printed once per message as "client error: ...").
                function Hit([string] $method, [string] $path, [string] $body) {
                    $request = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::new($method), "$base$path")
                    if ($body) { $request.Content = [System.Net.Http.StringContent]::new($body, [System.Text.Encoding]::UTF8, 'application/json') }
                    try {
                        $response = $client.SendAsync($request).GetAwaiter().GetResult()
                        [pscustomobject]@{ Code = [int]$response.StatusCode; Body = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult() }
                        $response.Dispose()
                    }
                    catch { [pscustomobject]@{ Code = 0; Body = $_.Exception.InnerException.Message ?? $_.Exception.Message } }
                    finally { $request.Dispose() }
                }
                while ((Get-Date) -lt $deadline) {
                    if ($token) {
                        $assessment = Hit Post '/api/v1/assessments' $submission
                        $assessment.Code
                        if ($assessment.Code -eq 0) { "client error: $($assessment.Body)" }
                        if ($assessment.Code -ne 201) { Start-Sleep -Milliseconds $pauseMs; continue }
                        $id = ($assessment.Body | ConvertFrom-Json).id
                        (Hit Post "/api/v1/assessments/$id/recommendation").Code
                        (Hit Get "/api/v1/assessments/$id/recommendation").Code
                        (Hit Get "/api/v1/assessments/$id/recommendation/similar/VBIAX").Code
                        (Hit Get "/api/v1/assessments/$id/recommendation/topics/$topic").Code
                        (Hit Get '/api/v1/instruments?page=1&pageSize=20').Code
                    }
                    else {
                        foreach ($path in '/health', '/alive', '/api/v1/version', '/api/v1/meta', '/api/v1/methodology',
                            '/api/v1/instruments?page=1', '/api/v1/instruments/VTI') {
                            (Hit Get $path).Code
                        }
                    }
                    Start-Sleep -Milliseconds $pauseMs
                }
            }
            $endOfLoad = Get-ApiMiB $container
            Stop-Job $sampler
            Remove-Job $sampler -Force
            Start-Sleep -Seconds $SettleSeconds
            $settled = Get-ApiMiB $container

            $result = [pscustomobject]@{
                Mix       = $Mix
                Run       = $run
                Requests  = @($codes).Count
                Baseline  = [math]::Round($baseline, 1)
                Peak      = [math]::Round(($samples | Measure-Object -Maximum).Maximum, 1)
                EndOfLoad = [math]::Round($endOfLoad, 1)
                Settled   = [math]::Round($settled, 1)
                Samples   = $samples.Count
                Status    = ($codes | Group-Object | Sort-Object Name | ForEach-Object { "$($_.Name) x$($_.Count)" }) -join ', '
            }
            $results.Add($result)
            $result | Format-List | Out-String | Write-Host
            if (@($codes | Where-Object { $_ -is [int] -and $_ -ge 500 }).Count -gt 0) {
                docker compose --project-name $project @files logs --no-color --tail 15 web api
            }
        }
        finally {
            docker compose --project-name $project @files down --remove-orphans 2>&1 | Out-Null
            Write-Host "compose stack down: $(if ($LASTEXITCODE -eq 0) { 'yes' } else { 'NO' })"
        }
    }
}
finally {
    foreach ($key in $saved.Keys) { [Environment]::SetEnvironmentVariable($key, $saved[$key]) }
}

Write-Host "| Mix | Run | Requests | Baseline MiB | Peak MiB | End of load MiB | Settled MiB ($SettleSeconds s) | Status codes |"
Write-Host '| --- | --- | --- | --- | --- | --- | --- | --- |'
foreach ($r in $results) {
    Write-Host "| $($r.Mix) | $($r.Run) | $($r.Requests) | $($r.Baseline) | $($r.Peak) | $($r.EndOfLoad) | $($r.Settled) | $($r.Status) |"
}

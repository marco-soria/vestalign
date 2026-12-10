#Requires -Version 7.0
<#
.SYNOPSIS
    Fetches and ingests the summary prospectus of each active instrument through the Api, one ticker at a time.

.DESCRIPTION
    Calls POST /api/v1/admin/instruments/{ticker}/prospectus/fetch for every active ticker (or -Tickers), waits
    -PauseSeconds between calls (default 1), and prints a table: ticker, status, pages, sections found, warnings and the
    document hash prefix. With -PassThru it emits one object per ticker instead of the table. There is no bulk endpoint:
    a long request would hit proxy timeouts on the VPS. The Api fetches from the instrument's own URL; this script never
    sends a URL, and never prints the token.

    The fetch endpoint uses the `uploads` rate limit policy: a token bucket of 10 per minute per user (production
    `appsettings.json`). Against the VPS pass -PauseSeconds 7, or calls after the tenth get 429 RateLimit.Exceeded.

    -SeedFile names an embeddings seed (`samples/embeddings/prospectus-embeddings-<date>.json`). After the run the script
    compares each ingested ticker's hash prefix with the seed's chunk ids and lists the tickers whose vectors no longer
    count, because the prospectus changed since the seed was generated (or the ticker is not in the seed).

    Without -Token it asks the development token issuer for the `admin` identity, so the Api must run with
    `pwsh scripts/dev-session.ps1 -StartAspire -DevAuth`. -WhatIf lists the calls without making them.

.EXAMPLE
    pwsh scripts/ingest-prospectuses.ps1 -Tickers VTI, VBIAX, VMFXX
    pwsh scripts/ingest-prospectuses.ps1 -WhatIf
    pwsh scripts/ingest-prospectuses.ps1 -BaseUrl https://vestalign.marcosoria.dev -Token $t -PauseSeconds 7 `
        -SeedFile samples/embeddings/prospectus-embeddings-2026-12-07.json
#>
[CmdletBinding(SupportsShouldProcess, PositionalBinding = $false)]
param(
    [string[]] $Tickers,
    [string] $Token,
    [string] $BaseUrl = 'http://localhost:5217',
    [ValidateRange(0, 600)]
    [int] $PauseSeconds = 1,
    [string] $SeedFile,
    [switch] $PassThru
)

$ErrorActionPreference = 'Stop'

# Read the seed before the first call, so a wrong path fails without fetching anything.
$seed = $null
if ($SeedFile) {
    if (-not (Test-Path -LiteralPath $SeedFile -PathType Leaf)) { throw "Seed file not found: $SeedFile" }
    $seed = @{}
    # Chunk id: <ticker>:<document sha256 prefix 12>:<section>:<index>
    foreach ($id in (Get-Content -LiteralPath $SeedFile -Raw | ConvertFrom-Json).chunks.id) {
        $parts = $id.Split(':')
        if (-not $seed.ContainsKey($parts[0])) { $seed[$parts[0]] = [Collections.Generic.HashSet[string]]::new() }
        [void] $seed[$parts[0]].Add($parts[1])
    }
}

if (-not $Token) {
    $Token = (Invoke-RestMethod -Method Post -Uri "$BaseUrl/dev/token" -ContentType 'application/json' `
        -Body '{"user":"admin"}').accessToken
}
$headers = @{ Authorization = "Bearer $Token" }

# `pwsh <script> -Tickers VTI,VOO` passes one string: split it, so the documented commands work from any shell.
$Tickers = @(($Tickers -split ',').Trim() | Where-Object { $_ })
if (-not $Tickers) {
    # 50 is the maximum page size; the catalog has fewer active instruments than that.
    $page = Invoke-RestMethod -Uri "$BaseUrl/api/v1/instruments?pageSize=50" -Headers $headers
    if ($page.totalCount -gt 50) { throw "More than 50 active instruments: pass -Tickers." }
    $Tickers = $page.items.ticker
}

$rows = foreach ($ticker in $Tickers) {
    $uri = "$BaseUrl/api/v1/admin/instruments/$([uri]::EscapeDataString($ticker))/prospectus/fetch"
    if (-not $PSCmdlet.ShouldProcess($uri, 'POST')) { continue }
    if ($ticker -ne $Tickers[0]) { Start-Sleep -Seconds $PauseSeconds }
    Write-Progress -Activity 'Ingesting prospectuses' -Status $ticker

    $response = Invoke-WebRequest -Method Post -Uri $uri -Headers $headers -SkipHttpErrorCheck
    $body = $response.Content | ConvertFrom-Json
    if ($response.StatusCode -in 200, 201) {
        [pscustomobject]@{
            Ticker   = $ticker
            Status   = $body.status
            Pages    = $body.pageCount
            Sections = $body.sectionsFound.Count
            Warnings = ($body.warnings | ForEach-Object { "$($_.code):$($_.kind)" }) -join ', '
            Hash     = $body.hashPrefix
        }
    }
    else {
        [pscustomobject]@{ Ticker = $ticker; Status = "$($response.StatusCode) $($body.code)"; Pages = $null; Sections = $null; Warnings = $null; Hash = $null }
    }
}
Write-Progress -Activity 'Ingesting prospectuses' -Completed

if ($PassThru) { $rows } else { $rows | Format-Table -AutoSize -Wrap }

if ($null -ne $seed -and $rows) {
    $excluded = @($rows | Where-Object { $_.Hash -and -not ($seed.ContainsKey($_.Ticker) -and $seed[$_.Ticker].Contains($_.Hash)) } |
        ForEach-Object Ticker)
    Write-Host 'Excluded from exploration (PDF changed since the seed):'
    Write-Host ($excluded ? ($excluded -join ', ') : 'none')
}

#Requires -Version 7.0
<#
.SYNOPSIS
    Fetches and ingests the summary prospectus of each active instrument through the Api, one ticker at a time.

.DESCRIPTION
    Calls POST /api/v1/admin/instruments/{ticker}/prospectus/fetch for every active ticker (or -Tickers), waits one
    second between calls, and prints a table: ticker, status, pages, sections found, missing kinds, warnings. There is
    no bulk endpoint: a long request would hit proxy timeouts on the VPS. The Api fetches from the instrument's own
    URL; this script never sends a URL.

    Without -Token it asks the development token issuer for the `admin` identity, so the Api must run with
    `pwsh scripts/dev-session.ps1 -StartAspire -DevAuth`. -WhatIf lists the calls without making them.

.EXAMPLE
    pwsh scripts/ingest-prospectuses.ps1 -Tickers VTI, VBIAX, VMFXX
    pwsh scripts/ingest-prospectuses.ps1 -WhatIf
#>
[CmdletBinding(SupportsShouldProcess, PositionalBinding = $false)]
param(
    [string[]] $Tickers,
    [string] $Token,
    [string] $BaseUrl = 'http://localhost:5217'
)

$ErrorActionPreference = 'Stop'

if (-not $Token) {
    $Token = (Invoke-RestMethod -Method Post -Uri "$BaseUrl/dev/token" -ContentType 'application/json' `
        -Body '{"user":"admin"}').accessToken
}
$headers = @{ Authorization = "Bearer $Token" }

if (-not $Tickers) {
    # 50 is the maximum page size; the catalog has fewer active instruments than that.
    $page = Invoke-RestMethod -Uri "$BaseUrl/api/v1/instruments?pageSize=50" -Headers $headers
    if ($page.totalCount -gt 50) { throw "More than 50 active instruments: pass -Tickers." }
    $Tickers = $page.items.ticker
}

$rows = foreach ($ticker in $Tickers) {
    $uri = "$BaseUrl/api/v1/admin/instruments/$([uri]::EscapeDataString($ticker))/prospectus/fetch"
    if (-not $PSCmdlet.ShouldProcess($uri, 'POST')) { continue }
    if ($ticker -ne $Tickers[0]) { Start-Sleep -Seconds 1 }

    $response = Invoke-WebRequest -Method Post -Uri $uri -Headers $headers -SkipHttpErrorCheck
    $body = $response.Content | ConvertFrom-Json
    if ($response.StatusCode -in 200, 201) {
        [pscustomobject]@{
            Ticker   = $ticker
            Status   = $body.status
            Pages    = $body.pageCount
            Found    = $body.sectionsFound.Count
            Missing  = $body.missingKinds -join ', '
            Warnings = ($body.warnings | ForEach-Object { "$($_.code):$($_.kind)" }) -join ', '
        }
    }
    else {
        [pscustomobject]@{ Ticker = $ticker; Status = "$($response.StatusCode) $($body.code)"; Pages = $null; Found = $null; Missing = $null; Warnings = $null }
    }
}

$rows | Format-Table -AutoSize -Wrap

#Requires -Version 7.0
<#
.SYNOPSIS
    Checks for ingest-prospectuses.ps1 -PauseSeconds, -PassThru and -SeedFile, run locally:
    pwsh scripts/ingest-prospectuses.test.ps1 (exit 1 on a failure).

.DESCRIPTION
    `Invoke-WebRequest`, `Invoke-RestMethod` and `Start-Sleep` are replaced by global functions for the run, so no
    request leaves the machine and nothing waits. The seed is a synthetic file in the temp folder: chunk ids only, no
    vectors and no prospectus text.
#>
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script = Join-Path $PSScriptRoot 'ingest-prospectuses.ps1'
$root = Join-Path ([IO.Path]::GetTempPath()) "vestalign-ingest-test-$([guid]::NewGuid().ToString('N'))"
$seedFile = Join-Path $root 'seed.json'
$token = 'fake-token-must-never-be-printed'
$failed = 0

function Check([bool] $condition, [string] $label) {
    if ($condition) { Write-Host "ok: $label" } else { Write-Host "FAIL: $label"; $script:failed = 1 }
}

# Fakes: global functions win over the cmdlets inside the called script.
# AAA and BBB ingest (BBB with a hash the seed does not hold); CCC gets a 422 as when Vanguard serves no PDF.
function global:Invoke-WebRequest {
    param($Method, $Uri, $Headers, [switch] $SkipHttpErrorCheck)
    $global:FakePosts += , $Uri
    $ticker = ([uri] $Uri).Segments[-3].TrimEnd('/')
    $hash = @{ AAA = 'aaaaaaaaaaaa'; BBB = 'bbbbbbbbbbbb' }[$ticker]
    if ($hash) {
        [pscustomobject]@{ StatusCode = 200; Content = (@{ status = 'Unchanged'; pageCount = 4; hashPrefix = $hash; sectionsFound = @('Objective', 'PrincipalRisks'); warnings = @() } | ConvertTo-Json) }
    }
    else {
        [pscustomobject]@{ StatusCode = 422; Content = '{"code":"Prospectus.FetchFailed"}' }
    }
}
function global:Invoke-RestMethod { throw 'unexpected Invoke-RestMethod: -Tickers and -Token are always passed' }
function global:Start-Sleep { param([int] $Seconds) $global:FakeSleeps += , $Seconds }

function Invoke-Ingest([hashtable] $arguments) {
    $global:FakePosts = @()
    $global:FakeSleeps = @()
    & $script -Token $token -BaseUrl 'https://example.test' @arguments *>&1
}

try {
    New-Item -ItemType Directory -Path $root -Force | Out-Null
    # Synthetic seed: AAA under its current hash, BBB under an older one.
    @{ chunks = @(
            @{ id = 'AAA:aaaaaaaaaaaa:Objective:0' }, @{ id = 'AAA:aaaaaaaaaaaa:PrincipalRisks:0' },
            @{ id = 'BBB:0123456789ab:Objective:0' }) } | ConvertTo-Json -Depth 3 | Set-Content -LiteralPath $seedFile

    $null = Invoke-Ingest @{ Tickers = 'AAA', 'BBB', 'CCC' }
    Check ($FakePosts.Count -eq 3) 'one POST per ticker'
    Check (($FakeSleeps -join ',') -eq '1,1') 'default pause: 1 second between calls, none before the first'

    $null = Invoke-Ingest @{ Tickers = 'AAA', 'BBB', 'CCC'; PauseSeconds = 7 }
    Check (($FakeSleeps -join ',') -eq '7,7') '-PauseSeconds 7: 7 seconds between calls'

    $output = Invoke-Ingest @{ Tickers = 'AAA', 'BBB', 'CCC'; PassThru = $true; SeedFile = $seedFile }
    $rows = @($output | Where-Object { $_ -isnot [Management.Automation.InformationRecord] })
    $lines = @($output | Where-Object { $_ -is [Management.Automation.InformationRecord] } | ForEach-Object { "$_" })
    Check ($rows.Count -eq 3) '-PassThru: one object per ticker'
    Check ((($rows[0].PSObject.Properties.Name) -join ',') -eq 'Ticker,Status,Pages,Sections,Warnings,Hash') 'object properties'
    Check ($rows[0].Hash -eq 'aaaaaaaaaaaa' -and $rows[0].Sections -eq 2) 'hash prefix and section count from the response'
    Check ($rows[2].Status -eq '422 Prospectus.FetchFailed' -and $null -eq $rows[2].Hash) 'a 422 row keeps its code and has no hash'
    Check (($lines -join '|') -eq 'Excluded from exploration (PDF changed since the seed):|BBB') '-SeedFile: only BBB (changed hash) is excluded; CCC (not ingested) is not listed'

    $output = Invoke-Ingest @{ Tickers = 'AAA'; SeedFile = $seedFile }
    $text = $output | Out-String
    Check ($text -match '(?m)^none\s*$') '-SeedFile: "none" when every hash is in the seed'
    Check ($text -match 'AAA' -and $text -match 'aaaaaaaaaaaa') 'table shows ticker and hash'

    $output = Invoke-Ingest @{ Tickers = 'AAA', 'BBB', 'CCC'; SeedFile = $seedFile; PauseSeconds = 7 }
    Check (-not (($output | Out-String) -match [regex]::Escape($token))) 'the token appears in no output stream'

    $null = Invoke-Ingest @{ Tickers = 'AAA, BBB,CCC' }
    Check ($FakePosts.Count -eq 3 -and $FakePosts[1] -like '*/instruments/BBB/prospectus/fetch') '-Tickers as one comma-separated string (pwsh -File)'

    $threw = $false
    try { $null = Invoke-Ingest @{ Tickers = 'AAA'; SeedFile = (Join-Path $root 'missing.json') } } catch { $threw = $true }
    Check ($threw -and $FakePosts.Count -eq 0) 'a missing seed file fails before any POST'
}
finally {
    Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item function:global:Invoke-WebRequest, function:global:Invoke-RestMethod, function:global:Start-Sleep -ErrorAction SilentlyContinue
}

if ($failed) { Write-Host 'Some checks failed.'; exit 1 }
Write-Host 'All checks passed.'

#Requires -Version 7
<#
.SYNOPSIS
    Saves raw AODP REST responses for a few items: the Phase 0 REST fixtures (HANDOFF.md 13).

.DESCRIPTION
    For the main server, fetches every stats endpoint once:
        swagger_doc, prices, orderbook, history (time-scale 24, 6 and 1), charts, gold and festivities.
    For the other servers it fetches prices, gold and festivities, so the shapes can be compared.

    Every response body is saved verbatim, with a manifest.json listing the URL, HTTP status, fetch time,
    size and RateLimit-* headers of each request.

    The script stays polite (HANDOFF.md 5.1 and the AODP Swagger text):
      - Compression is always requested. Uncompressed clients are limited to 1 request per 5 minutes.
      - Requests are spaced at least 1 s apart, well under 100/min and 300/5 min.
      - The run stops at the first HTTP 429 instead of retrying.

    Output goes to <data dir>/fixtures/rest-<UTC timestamp>/<server>/. The data directory follows
    HANDOFF.md 6.2: ALBION_TRADER_HOME, else %LOCALAPPDATA%\AlbionTrader.

.EXAMPLE
    pwsh scripts/fetch-rest-samples.ps1

.EXAMPLE
    pwsh scripts/fetch-rest-samples.ps1 -Server west -Items T4_BAG,T5_BAG
#>
[CmdletBinding()]
param(
    [ValidateSet('europe', 'west', 'east')] [string] $Server = 'europe',
    [string[]] $Items = @('T4_BAG', 'T6_2H_WARBOW@1', 'T4_ARMOR_CLOTH_SET3@2', 'T4_RUNE', 'T4_ROCK_LEVEL1@1', 'T7_FIBER_LEVEL1@1'),
    [string[]] $Locations = @('Black Market', 'Caerleon', 'Thetford', 'Lymhurst', 'Bridgewatch', 'Martlock', 'Fort Sterling', 'Brecilien'),
    [string] $DataDir = $(if ($env:ALBION_TRADER_HOME) { $env:ALBION_TRADER_HOME } else { Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'AlbionTrader' })
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$userAgent = 'albion-trader/0.1 (personal use; research)'
$stamp = [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')
$root = Join-Path $DataDir 'fixtures' "rest-$stamp"

$ids = [Uri]::EscapeDataString($Items -join ',').Replace('%2C', ',')
$where = [Uri]::EscapeDataString($Locations -join ',').Replace('%2C', ',')
$today = [DateTime]::UtcNow.Date
$week = '{0:yyyy-MM-dd}' -f $today.AddDays(-7)
$day = '{0:yyyy-MM-dd}' -f $today.AddDays(-1)
$end = '{0:yyyy-MM-dd}' -f $today.AddDays(1)
$firstItem = [Uri]::EscapeDataString($Items[0])

$plan = [ordered]@{
    $Server = [ordered]@{
        'swagger_doc'         = '/api/v2/swagger_doc'
        'prices'              = "/api/v2/stats/prices/$ids.json?locations=$where&qualities=1,2,3,4,5"
        'orderbook'           = "/api/v2/stats/orderbook/$ids.json?locations=$where"
        'history-24h'         = "/api/v2/stats/history/$ids.json?locations=$where&date=$week&end_date=$end&time-scale=24"
        'history-6h'          = "/api/v2/stats/history/$firstItem.json?locations=$where&date=$week&end_date=$end&time-scale=6"
        'history-1h'          = "/api/v2/stats/history/$firstItem.json?locations=$where&date=$day&end_date=$end&time-scale=1"
        'charts-24h'          = "/api/v2/stats/charts/$ids.json?locations=$where&date=$week&end_date=$end&time-scale=24"
        'gold'                = '/api/v2/stats/gold.json?count=24'
        'festivities'         = '/api/v2/stats/festivities'
    }
}
foreach ($other in @('europe', 'west', 'east') | Where-Object { $_ -ne $Server }) {
    $plan[$other] = [ordered]@{
        'prices'      = "/api/v2/stats/prices/$firstItem.json?locations=$where&qualities=1,2,3,4,5"
        'gold'        = '/api/v2/stats/gold.json?count=24'
        'festivities' = '/api/v2/stats/festivities'
    }
}

$curl = (Get-Command curl -CommandType Application | Select-Object -First 1).Source
$lastRequest = [DateTime]::MinValue
$rateLimited = $false

foreach ($serverName in $plan.Keys) {
    if ($rateLimited) { break }
    $directory = Join-Path $root $serverName
    New-Item -ItemType Directory -Force -Path $directory | Out-Null
    $manifest = [System.Collections.Generic.List[object]]::new()

    foreach ($name in $plan[$serverName].Keys) {
        $url = "https://$serverName.albion-online-data.com$($plan[$serverName][$name])"
        $wait = 1000 - ([DateTime]::UtcNow - $lastRequest).TotalMilliseconds
        if ($wait -gt 0) { Start-Sleep -Milliseconds ([int] $wait) }
        $lastRequest = [DateTime]::UtcNow

        $body = Join-Path $directory "$name.json"
        $headers = Join-Path $directory "$name.headers.txt"
        $status = & $curl --silent --show-error --compressed --max-time 60 -A $userAgent -D $headers -o $body -w '%{http_code}' $url
        $headerText = if (Test-Path $headers) { Get-Content $headers -Raw } else { '' }
        Remove-Item $headers -ErrorAction SilentlyContinue
        $rateLimit = [ordered]@{}
        foreach ($line in $headerText -split "`r?`n") {
            if ($line -match '^(RateLimit-[A-Za-z]+|Content-Encoding):\s*(.+)$') { $rateLimit[$Matches[1]] = $Matches[2].Trim() }
        }

        $manifest.Add([ordered]@{
            name      = $name
            url       = $url
            status    = [int] $status
            fetchedAt = $lastRequest.ToString('o')
            bytes     = if (Test-Path $body) { (Get-Item $body).Length } else { 0 }
            headers   = $rateLimit
        })
        Write-Host ('{0,-7} {1,-12} HTTP {2} {3,8:N0} bytes' -f $serverName, $name, $status, $manifest[-1].bytes)

        if ($status -eq '429') {
            Write-Warning "Rate limited (429). Stopping; wait until RateLimit-Reset before running again."
            $rateLimited = $true
            break
        }
    }

    $manifest | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $directory 'manifest.json') -Encoding utf8
}

Write-Host "Saved to $root"
if ($rateLimited) { exit 1 }

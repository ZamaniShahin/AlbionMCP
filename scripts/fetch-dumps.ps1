<#
.SYNOPSIS
    Downloads the ao-bin-dumps files Albion Trader reads, pinned to one commit.

.DESCRIPTION
    Phase 0 research helper (HANDOFF.md section 5.4 and 6.2). Files are written to
    <data dir>/dumps/<sha>/, where the data directory is $env:ALBION_TRADER_HOME
    when set and %LOCALAPPDATA%\AlbionTrader otherwise. Without -Sha the script
    resolves the newest commit of ao-data/ao-bin-dumps. Files that are already
    present are skipped, and every download goes through a .part file so an
    interrupted run never leaves a truncated file behind. A manifest.json with the
    sha, the commit date and the file list is written next to the files.

.EXAMPLE
    ./scripts/fetch-dumps.ps1
    ./scripts/fetch-dumps.ps1 -Sha d277a5cf8a76535f1dccadbf35b36350ae2665aa -IncludeLocalization
#>
[CmdletBinding()]
param(
    [string] $Sha,
    [string] $DataDir,
    [switch] $IncludeLocalization
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$headers = @{ 'User-Agent' = 'albion-trader/0.1 (personal use; research)' }

$files = @(
    'items.xml',
    'items.json',
    'formatted/items.json',
    'formatted/items.txt',
    'formatted/world.json',
    'formatted/world.txt',
    'craftingmodifiers.xml',
    'craftingmodifiers.json',
    'gamedata.xml',
    'gamedata_europe.xml',
    'gamedata_europe_patch.xml',
    'gamedata_asia.xml',
    'gamedata_asia_patch.xml',
    'marketplace_europe.xml',
    'marketplace_europe_patch.xml',
    'marketplace_asia.xml',
    'marketplace_asia_patch.xml',
    'worldsettings.xml',
    'worldsettings_europe.xml',
    'worldsettings_europe_patch.xml',
    'worldsettings_asia.xml',
    'worldsettings_asia_patch.xml',
    'hideouts.xml',
    'territorytypes.xml',
    'mists.xml',
    'armory.xml',
    'dragonarea.xml',
    'resources.xml',
    'loot.xml',
    'festivities.xml',   # daily production bonus events (craftbonusevent), keyed like AODP /stats/festivities
    'characters.xml',    # focus cap and regeneration (craftingfocusmax, ...regenerationperday)
    'buildings.xml'      # crafting and refining stations
)
if ($IncludeLocalization) { $files += 'localization.xml' }

if (-not $DataDir) {
    $DataDir = if ($env:ALBION_TRADER_HOME) { $env:ALBION_TRADER_HOME } else { Join-Path $env:LOCALAPPDATA 'AlbionTrader' }
}

$commit = if ($Sha) {
    Invoke-RestMethod "https://api.github.com/repos/ao-data/ao-bin-dumps/commits/$Sha" -Headers $headers
} else {
    Invoke-RestMethod 'https://api.github.com/repos/ao-data/ao-bin-dumps/commits/HEAD' -Headers $headers
}
$Sha = $commit.sha
$target = Join-Path $DataDir "dumps/$Sha"
New-Item -ItemType Directory -Force $target | Out-Null
Write-Host "ao-bin-dumps $Sha ($($commit.commit.committer.date)) -> $target"

foreach ($file in $files) {
    $dest = Join-Path $target $file
    if (Test-Path $dest) { Write-Host "  skip  $file"; continue }
    New-Item -ItemType Directory -Force (Split-Path $dest) | Out-Null
    $url = "https://raw.githubusercontent.com/ao-data/ao-bin-dumps/$Sha/$file"
    Invoke-WebRequest $url -OutFile "$dest.part" -Headers $headers
    Move-Item "$dest.part" $dest -Force
    Write-Host ("  got   {0} ({1:N0} KB)" -f $file, ((Get-Item $dest).Length / 1KB))
}

[ordered]@{
    sha         = $Sha
    committedAt = $commit.commit.committer.date
    message     = $commit.commit.message
    fetchedAt   = (Get-Date).ToUniversalTime().ToString('o')
    files       = $files
} | ConvertTo-Json | Set-Content (Join-Path $target 'manifest.json') -Encoding utf8

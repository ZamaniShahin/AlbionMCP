#Requires -Version 7
<#
.SYNOPSIS
    Builds the server solution, runs every test project with coverage, and enforces the coverage floor.

.DESCRIPTION
    Each product assembly is measured by its own test project only: Albion.Trader.Core by
    Albion.Trader.Core.Tests, Albion.Trader.Research by Albion.Trader.Research.Tests, and so on. Another
    project's tests can therefore never inflate an assembly's numbers.

    Coverage is collected by coverlet.MTP on Microsoft Testing Platform and written as Cobertura XML to
    server/TestResults/<test project>/. The platform is selected by server/global.json, so every dotnet
    command here runs from server/.

    The floor is checked by this script, not by coverlet's --coverlet-threshold. coverlet fails the
    threshold for an assembly with no code yet (Core and Data in Phase 0), even though its report says 100%.
    Such an assembly is listed as "no code yet" and passes.

    Exit code 0 when every test passed and every measured assembly meets both floors, otherwise 1.

.EXAMPLE
    pwsh scripts/test.ps1

.EXAMPLE
    pwsh scripts/test.ps1 -BranchThreshold 95 -Configuration Release
#>
[CmdletBinding()]
param(
    [ValidateRange(0, 100)] [double] $LineThreshold = 95,
    [ValidateRange(0, 100)] [double] $BranchThreshold = 90,
    [ValidateSet('Debug', 'Release')] [string] $Configuration = 'Debug'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$server = (Resolve-Path (Join-Path $PSScriptRoot '..' 'server')).Path
$results = Join-Path $server 'TestResults'
$invariant = [System.Globalization.CultureInfo]::InvariantCulture

function Format-Ratio([int] $covered, [int] $valid) {
    if ($valid -eq 0) { return '-' }
    return '{0}/{1} {2}%' -f $covered, $valid, (100.0 * $covered / $valid).ToString('0.0', $invariant)
}

Push-Location $server
try {
    if (Test-Path $results) { Remove-Item $results -Recurse -Force }

    dotnet build Albion.Trader.slnx -c $Configuration --nologo -v quiet
    if ($LASTEXITCODE -ne 0) { throw "Build failed (exit $LASTEXITCODE)." }

    $failed = $false
    $rows = foreach ($project in Get-ChildItem tests -Directory -Filter '*.Tests' | Sort-Object Name) {
        $product = $project.Name -replace '\.Tests$', ''
        $output = Join-Path $results $project.Name

        # Out-Host: the test output is for the console, not part of this loop's result rows.
        dotnet test --project $project.FullName -c $Configuration --no-build --results-directory $output `
            --coverlet --coverlet-output-format cobertura --coverlet-include "[$product]*" | Out-Host
        if ($LASTEXITCODE -ne 0) {
            $failed = $true
            [pscustomobject]@{ Assembly = $product; Lines = '-'; Branches = '-'; Result = "TESTS FAILED (exit $LASTEXITCODE)" }
            continue
        }

        $report = Get-ChildItem $output -Filter 'coverage.cobertura*.xml' -Recurse | Sort-Object LastWriteTime | Select-Object -Last 1
        if ($null -eq $report) {
            $failed = $true
            [pscustomobject]@{ Assembly = $product; Lines = '-'; Branches = '-'; Result = 'NO COVERAGE REPORT' }
            continue
        }

        $coverage = ([xml] (Get-Content $report.FullName -Raw)).coverage
        $linesValid = [int] $coverage.'lines-valid'
        $linesCovered = [int] $coverage.'lines-covered'
        $branchesValid = [int] $coverage.'branches-valid'
        $branchesCovered = [int] $coverage.'branches-covered'

        $result = if ($linesValid -eq 0) {
            'ok (no code yet)'
        }
        else {
            $problems = @()
            if (100.0 * $linesCovered / $linesValid -lt $LineThreshold) { $problems += "lines below $LineThreshold%" }
            if ($branchesValid -gt 0 -and 100.0 * $branchesCovered / $branchesValid -lt $BranchThreshold) { $problems += "branches below $BranchThreshold%" }
            if ($problems) { $failed = $true; 'FAILED: ' + ($problems -join ', ') } else { 'ok' }
        }

        [pscustomobject]@{
            Assembly = $product
            Lines    = Format-Ratio $linesCovered $linesValid
            Branches = Format-Ratio $branchesCovered $branchesValid
            Result   = $result
        }
    }

    Write-Host ''
    Write-Host "Coverage floor: lines >= $LineThreshold%, branches >= $BranchThreshold% (reports in $results)"
    $rows | Format-Table -AutoSize | Out-String | Write-Host

    if ($failed) { exit 1 }
    exit 0
}
finally {
    Pop-Location
}

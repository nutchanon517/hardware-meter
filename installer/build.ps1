<#
.SYNOPSIS
Builds Hardware Meter's installer from a clean checkout.

.DESCRIPTION
Publishes the app self-contained for win-x64 (so it runs without .NET installed) and compiles
installer\HardwareMeter.iss with Inno Setup 6. The installer's version is the app's <Version> in
src\HardwareMeter.App\HardwareMeter.App.csproj. The output is artifacts\installer\HardwareMeter-<version>-setup.exe.

Needs the .NET 10 SDK and Inno Setup 6 (winget install JRSoftware.InnoSetup).
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src\HardwareMeter.App\HardwareMeter.App.csproj'
$publishDir = Join-Path $root 'artifacts\publish'
$outputDir = Join-Path $root 'artifacts\installer'

function Find-Iscc {
    $onPath = Get-Command 'ISCC.exe' -ErrorAction SilentlyContinue
    if ($onPath) { return $onPath.Source }
    $candidates = @(
        (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
        (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe'),
        (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe')
    )
    foreach ($candidate in $candidates) {
        if (Test-Path $candidate) { return $candidate }
    }
    throw 'Inno Setup 6 was not found. Install it with: winget install JRSoftware.InnoSetup'
}

$iscc = Find-Iscc

$version = & dotnet msbuild $project -getProperty:Version
if ($LASTEXITCODE -ne 0 -or -not "$version".Trim()) { throw "Could not read the app's version from $project." }
$version = "$version".Trim()

# A stale publish folder would ship files the current build no longer has.
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }

& dotnet publish $project --configuration Release --runtime win-x64 --self-contained -p:SatelliteResourceLanguages=en --output $publishDir
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }

& $iscc "/DAppVersion=$version" "/DPublishDir=$publishDir" "/DOutputDir=$outputDir" (Join-Path $PSScriptRoot 'HardwareMeter.iss')
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup failed.' }

Write-Host "Built $(Join-Path $outputDir "HardwareMeter-$version-setup.exe")"

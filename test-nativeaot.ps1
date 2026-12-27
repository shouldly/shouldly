#!/usr/bin/env pwsh

# Publishes src/NativeAotTests with NativeAOT, against the packages build.ps1 has made, and runs it.
# Needs the platform's C++ tools: https://aka.ms/nativeaot-prerequisites

$ErrorActionPreference = 'Stop'

$artifactsDir = Join-Path $PSScriptRoot 'artifacts'
$restoredDir = Join-Path $artifactsDir 'NativeAotPackages'
$outputDir = Join-Path $artifactsDir 'NativeAotTests'

if (-not (Test-Path (Join-Path $artifactsDir 'Packages/*.nupkg'))) {
    Write-Error "There are no packages to test. Run build.ps1 first."
    exit 1
}

# The packages of the last run have the same version as this one's.
Remove-Item -Recurse -Force -ErrorAction Ignore (Join-Path $restoredDir 'shouldly*'), $outputDir

$project = Join-Path $PSScriptRoot 'src/NativeAotTests/NativeAotTests.csproj'
dotnet publish $project --configuration Release --use-current-runtime --force --output $outputDir
if ($LASTEXITCODE -ne 0) {
    Write-Error "Publishing with NativeAOT failed with exit code $LASTEXITCODE"
    exit 1
}

$executable = if ($IsWindows) { 'NativeAotTests.exe' } else { 'NativeAotTests' }
& (Join-Path $outputDir $executable)
if ($LASTEXITCODE -ne 0) {
    Write-Error "NativeAOT tests failed with exit code $LASTEXITCODE"
    exit 1
}

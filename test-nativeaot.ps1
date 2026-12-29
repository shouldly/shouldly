#!/usr/bin/env pwsh

# Publishes src/NativeAotTests and src/NativeAotCollectionTests with NativeAOT, against the packages build.ps1 has
# made, and runs them.
# Needs the platform's C++ tools: https://aka.ms/nativeaot-prerequisites

$ErrorActionPreference = 'Stop'

$artifactsDir = Join-Path $PSScriptRoot 'artifacts'
$restoredDir = Join-Path $artifactsDir 'NativeAotPackages'
$names = 'NativeAotTests', 'NativeAotCollectionTests'

if (-not (Test-Path (Join-Path $artifactsDir 'Packages/*.nupkg'))) {
    Write-Error "There are no packages to test. Run build.ps1 first."
    exit 1
}

# The packages of the last run have the same version as this one's.
Remove-Item -Recurse -Force -ErrorAction Ignore (Join-Path $restoredDir 'shouldly*')

foreach ($name in $names) {
    Write-Host "Testing $name..." -ForegroundColor Cyan
    $projectDir = Join-Path $PSScriptRoot "src/$name"
    $outputDir = Join-Path $artifactsDir $name

    # Without obj gone too, publishing can reuse the native code compiled from the last run's packages.
    Remove-Item -Recurse -Force -ErrorAction Ignore $outputDir, (Join-Path $projectDir 'obj')

    $project = Join-Path $projectDir "$name.csproj"
    dotnet publish $project --configuration Release --use-current-runtime --force --output $outputDir
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Publishing $name with NativeAOT failed with exit code $LASTEXITCODE"
        exit 1
    }

    $executable = if ($IsWindows) { "$name.exe" } else { $name }
    & (Join-Path $outputDir $executable)
    if ($LASTEXITCODE -ne 0) {
        Write-Error "$name failed with exit code $LASTEXITCODE"
        exit 1
    }
}

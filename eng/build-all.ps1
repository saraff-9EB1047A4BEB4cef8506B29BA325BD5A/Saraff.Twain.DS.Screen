[CmdletBinding()]
param(
    [string]$FrameworkVersion = '1.3.3',
    [switch]$RefreshLoaders
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot

Push-Location $repoRoot
try {
    & dotnet tool restore
    if($LASTEXITCODE -ne 0) {
        throw 'dotnet tool restore failed.'
    }
} finally {
    Pop-Location
}

& (Join-Path $PSScriptRoot 'fetch-wix-extensions.ps1')
$loaders = Join-Path $repoRoot "vendor\saraff\$FrameworkVersion"
if($RefreshLoaders -or -not (Test-Path -LiteralPath $loaders)) {
    & (Join-Path $PSScriptRoot 'fetch-saraff-loaders.ps1') -Version $FrameworkVersion
} else {
    Write-Host "Using checked-in loaders: $loaders"
}

foreach($runtime in @('net48', 'net8')) {
    foreach($arch in @('x86', 'x64')) {
        & (Join-Path $PSScriptRoot 'package.ps1') -Runtime $runtime -Arch $arch -FrameworkVersion $FrameworkVersion
    }
}

& (Join-Path $PSScriptRoot 'build-msi.ps1') -Arch x86
& (Join-Path $PSScriptRoot 'build-msi.ps1') -Arch x64
& (Join-Path $PSScriptRoot 'smoke-test.ps1')

Write-Host 'Build complete.'

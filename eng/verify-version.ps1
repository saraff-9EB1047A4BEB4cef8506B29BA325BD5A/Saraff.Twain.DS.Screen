[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$Version
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$expected = $Version.Trim().TrimStart('v')

if($expected -notmatch '^\d+\.\d+\.\d+$') {
    throw "Release tag must be v<major>.<minor>.<patch>, got '$Version'."
}

$assemblyInfo = Join-Path $repoRoot 'Saraff.Twain.DS.Screen\Properties\AssemblyInfo.cs'
$assemblyMatch = [regex]::Match((Get-Content -LiteralPath $assemblyInfo -Raw), 'AssemblyVersion\("(\d+\.\d+\.\d+)')
if(-not $assemblyMatch.Success) {
    throw "AssemblyVersion was not found in $assemblyInfo."
}

$wxs = Join-Path $repoRoot 'installer\ScreenDS.wxs'
$packageMatch = [regex]::Match(
    (Get-Content -LiteralPath $wxs -Raw),
    '<Package\b[^>]*?\bVersion="(\d+\.\d+\.\d+)"',
    [System.Text.RegularExpressions.RegexOptions]::Singleline)
if(-not $packageMatch.Success) {
    throw "Package Version was not found in $wxs."
}

$assemblyVersion = $assemblyMatch.Groups[1].Value
$packageVersion = $packageMatch.Groups[1].Value

if($assemblyVersion -ne $expected) {
    throw "AssemblyVersion is $assemblyVersion but the release tag is $expected."
}
if($packageVersion -ne $expected) {
    throw "MSI Package Version is $packageVersion but the release tag is $expected."
}

Write-Host "Version verified: $expected"

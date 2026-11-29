[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('net48', 'net8')]
    [string]$Runtime,

    [Parameter(Mandatory = $true)]
    [ValidateSet('x86', 'x64')]
    [string]$Arch,

    [Parameter(Mandatory = $true)]
    [string]$Path
)

$ErrorActionPreference = 'Stop'

function Assert-File([string]$name) {
    $file = Join-Path $Path $name
    if(-not (Test-Path -LiteralPath $file)) {
        throw "Missing payload file: $name"
    }
}

function Assert-NoFile([string]$name) {
    if(Test-Path -LiteralPath (Join-Path $Path $name)) {
        throw "Unexpected payload file: $name"
    }
}

function Assert-Version([string]$name, [string]$expected) {
    $file = Join-Path $Path $name
    Assert-File $name
    $actual = [System.Reflection.AssemblyName]::GetAssemblyName($file).Version.ToString()
    if($actual -ne $expected) {
        throw "$name has version $actual, expected $expected"
    }
}

if(-not (Test-Path -LiteralPath $Path)) {
    throw "Payload does not exist: $Path"
}

$repoRoot = Split-Path -Parent $PSScriptRoot
$assemblyInfo = Join-Path $repoRoot 'Saraff.Twain.DS.Screen\Properties\AssemblyInfo.cs'
$screenVersionMatch = [regex]::Match(
    (Get-Content -LiteralPath $assemblyInfo -Raw),
    'AssemblyVersion\("(\d+\.\d+\.\d+\.\d+)"')
if(-not $screenVersionMatch.Success) {
    throw "AssemblyVersion was not found in $assemblyInfo."
}
$screenVersion = $screenVersionMatch.Groups[1].Value

$projectFile = Join-Path $repoRoot 'Saraff.Twain.DS.Screen\Saraff.Twain.DS.Screen.csproj'
function Get-PackageVersion([string]$name) {
    $match = [regex]::Match(
        (Get-Content -LiteralPath $projectFile -Raw),
        "PackageReference Include=`"$([regex]::Escape($name))`" Version=`"([^`"]+)`"")
    if(-not $match.Success) {
        throw "PackageReference '$name' was not found in $projectFile."
    }
    $version = $match.Groups[1].Value
    if(($version -split '\.').Count -eq 3) {
        $version += '.0'
    }
    return $version
}

$frameworkVersion = Get-PackageVersion 'Saraff.Twain.DS'
$bitmapSourceVersion = Get-PackageVersion 'Saraff.Twain.DS.BitmapSource'

$dsFiles = @(Get-ChildItem -LiteralPath $Path -File -Filter '*.ds')
if($dsFiles.Count -ne 1) {
    throw "Expected exactly one .ds file, found $($dsFiles.Count)."
}

if($Runtime -eq 'net48') {
    $expectedDs = "Saraff.Twain.DS_$Arch.ds"
    if($dsFiles[0].Name -ne $expectedDs) {
        throw "Expected $expectedDs, found $($dsFiles[0].Name)"
    }

    Assert-File 'Saraff.Twain.DS.dll'
    Assert-File 'Saraff.Twain.DS.dll.config'
    Assert-File 'Saraff.IoC.dll'
    Assert-File 'Saraff.Twain.DS.BitmapSource.dll'
    Assert-File 'Saraff.Twain.DS.Screen.dll'
    Assert-NoFile "Saraff.Twain.DSX_$Arch.ds"
    Assert-NoFile 'Ijwhost.dll'
    Assert-NoFile "Saraff.Twain.DSX_$Arch.deps.json"
    Assert-NoFile 'Saraff.Twain.DS.deps.json'
} else {
    $expectedDs = "Saraff.Twain.DSX_$Arch.ds"
    if($dsFiles[0].Name -ne $expectedDs) {
        throw "Expected $expectedDs, found $($dsFiles[0].Name)"
    }

    Assert-File 'Saraff.Twain.DS.dll'
    Assert-File 'Saraff.Twain.DS.deps.json'
    Assert-File "Saraff.Twain.DSX_$Arch.deps.json"
    Assert-File "Saraff.Twain.DSX_$Arch.runtimeconfig.json"
    Assert-File 'Ijwhost.dll'
    Assert-File 'Saraff.IoC.dll'
    Assert-File 'Saraff.Twain.DS.BitmapSource.dll'
    Assert-File 'Saraff.Twain.DS.Screen.dll'
    Assert-File 'Microsoft.Bcl.AsyncInterfaces.dll'
    Assert-NoFile "Saraff.Twain.DS_$Arch.ds"
    Assert-NoFile 'Saraff.Twain.DS.dll.config'

    $runtimeConfigPath = Join-Path $Path "Saraff.Twain.DSX_$Arch.runtimeconfig.json"
    $runtimeConfig = Get-Content -LiteralPath $runtimeConfigPath -Raw | ConvertFrom-Json
    $frameworks = @($runtimeConfig.runtimeOptions.frameworks)
    if(-not ($frameworks | Where-Object { $_.name -eq 'Microsoft.WindowsDesktop.App' })) {
        throw "net8 runtimeconfig does not declare Microsoft.WindowsDesktop.App."
    }
}

Assert-File 'ru\Saraff.Twain.DS.resources.dll'
Assert-NoFile 'manifest.json.orig'
$unexpected = @(Get-ChildItem -LiteralPath $Path -Recurse -File |
    Where-Object { @('.pdb', '.xml', '.orig') -contains $_.Extension })
if($unexpected.Count -gt 0) {
    throw "Unexpected build/debug artifact in payload: $($unexpected[0].FullName)"
}

Assert-Version 'Saraff.Twain.DS.dll' $frameworkVersion
Assert-Version 'Saraff.IoC.dll' '2.0.0.0'
Assert-Version 'Saraff.Twain.DS.BitmapSource.dll' $bitmapSourceVersion
Assert-Version 'Saraff.Twain.DS.Screen.dll' $screenVersion

Write-Host "Payload verified: $Runtime-$Arch"

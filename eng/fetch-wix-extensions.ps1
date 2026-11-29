[CmdletBinding()]
param(
    [string]$Version = '4.0.5',
    [string]$Destination
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
if([string]::IsNullOrWhiteSpace($Destination)) {
    $Destination = Join-Path $repoRoot 'installer\extensions'
}
$targetRoot = Join-Path $Destination $Version
New-Item -ItemType Directory -Force -Path $targetRoot | Out-Null

Add-Type -AssemblyName System.IO.Compression.FileSystem

$packages = @(
    @{ Id = 'wixtoolset.util.wixext'; Folder = 'util' },
    @{ Id = 'wixtoolset.ui.wixext'; Folder = 'ui' }
)

foreach($package in $packages) {
    $nupkg = Join-Path $targetRoot "$($package.Id).$Version.nupkg"
    if(-not (Test-Path -LiteralPath $nupkg)) {
        Invoke-WebRequest -UseBasicParsing `
            -Uri "https://api.nuget.org/v3-flatcontainer/$($package.Id)/$Version/$($package.Id).$Version.nupkg" `
            -OutFile $nupkg -TimeoutSec 120
    }

    $extract = Join-Path $targetRoot $package.Folder
    if(Test-Path -LiteralPath $extract) {
        Remove-Item -LiteralPath $extract -Recurse -Force
    }
    [System.IO.Compression.ZipFile]::ExtractToDirectory($nupkg, $extract)

    $dll = Get-ChildItem -LiteralPath $extract -Recurse -Filter '*.dll' | Select-Object -First 1
    if($null -eq $dll) {
        throw "WiX extension DLL was not found in $nupkg"
    }
    Write-Host "WiX extension: $($dll.FullName)"
}

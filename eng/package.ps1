[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('net48', 'net8')]
    [string]$Runtime,

    [Parameter(Mandatory = $true)]
    [ValidateSet('x86', 'x64')]
    [string]$Arch,

    [string]$Configuration = 'Release',
    [string]$FrameworkVersion = '1.3.3',
    [string]$OutputRoot
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
if([string]::IsNullOrWhiteSpace($OutputRoot)) {
    $OutputRoot = Join-Path $repoRoot 'artifacts\payload'
}
$project = Join-Path $repoRoot 'Saraff.Twain.DS.Screen\Saraff.Twain.DS.Screen.csproj'
$tfm = if($Runtime -eq 'net48') { 'net48' } else { 'net8.0-windows7.0' }
$vendor = Join-Path $repoRoot "vendor\saraff\$FrameworkVersion\$Runtime\$Arch"
$payload = Join-Path $OutputRoot "$Runtime-$Arch"
$buildOutput = Join-Path $repoRoot "Saraff.Twain.DS.Screen\bin\$Configuration\$tfm"

if(-not (Test-Path -LiteralPath $vendor)) {
    throw "Loader payload is missing: $vendor. Run eng/fetch-saraff-loaders.ps1 first."
}

Write-Host "Building $tfm ($Configuration)..."
& dotnet build $project -c $Configuration -f $tfm -p:Platform=AnyCPU --nologo
if($LASTEXITCODE -ne 0) {
    throw "dotnet build failed for $tfm."
}

if(Test-Path -LiteralPath $payload) {
    Remove-Item -LiteralPath $payload -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $payload | Out-Null

# Host/framework files come from the official release payload.
Copy-Item -Path (Join-Path $vendor '*') -Destination $payload -Recurse -Force
Get-ChildItem -LiteralPath $payload -Recurse -File |
    Where-Object { @('.pdb', '.xml', '.orig') -contains $_.Extension } |
    Remove-Item -Force

# The managed DS and its bitmap dependency are built locally.
$screenAssembly = Join-Path $buildOutput 'Saraff.Twain.DS.Screen.dll'
$bitmapAssembly = Join-Path $buildOutput 'Saraff.Twain.DS.BitmapSource.dll'
if(-not (Test-Path -LiteralPath $bitmapAssembly)) {
    $bitmapAssembly = Join-Path $env:USERPROFILE ".nuget\packages\saraff.twain.ds.bitmapsource\2.1.6\lib\$tfm\Saraff.Twain.DS.BitmapSource.dll"
}

foreach($file in @($screenAssembly, $bitmapAssembly)) {
    if(-not (Test-Path -LiteralPath $file)) {
        throw "Managed dependency was not found: $file"
    }
    Copy-Item -LiteralPath $file -Destination (Join-Path $payload (Split-Path $file -Leaf)) -Force
}

if($Runtime -eq 'net8') {
    $bcl = Join-Path $buildOutput 'Microsoft.Bcl.AsyncInterfaces.dll'
    if((Test-Path -LiteralPath $bcl) -and -not (Test-Path -LiteralPath (Join-Path $payload 'Microsoft.Bcl.AsyncInterfaces.dll'))) {
        Copy-Item -LiteralPath $bcl -Destination $payload -Force
    }
}

Get-ChildItem -LiteralPath $payload -Recurse -File |
    Where-Object { @('.pdb', '.xml', '.orig') -contains $_.Extension } |
    Remove-Item -Force

$manifest = [ordered]@{
    runtime = $Runtime
    arch = $Arch
    tfm = $tfm
    configuration = $Configuration
    builtUtc = [DateTime]::UtcNow.ToString('o')
    files = @(Get-ChildItem -LiteralPath $payload -Recurse -File | Sort-Object FullName | ForEach-Object {
        [ordered]@{
            path = $_.FullName.Substring($payload.Length).TrimStart('\')
            sha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath $_.FullName).Hash.ToLowerInvariant()
        }
    })
}
$manifest | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $payload 'manifest.json') -Encoding UTF8

& (Join-Path $PSScriptRoot 'verify-payload.ps1') -Runtime $Runtime -Arch $Arch -Path $payload
Write-Host "Payload ready: $payload"

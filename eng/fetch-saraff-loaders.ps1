[CmdletBinding()]
param(
    [string]$Version = '1.2.2',
    [string]$Destination
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
if([string]::IsNullOrWhiteSpace($Destination)) {
    $Destination = Join-Path $repoRoot 'vendor\saraff'
}
$destinationRoot = Join-Path $Destination $Version
$tempRoot = Join-Path ([System.IO.Path]::GetTempPath()) "saraff-loaders-$Version"

$artifacts = @(
    @{
        Runtime = 'net48'; Arch = 'x64'
        File = 'Saraff.Twain.DS-1.2.2-net48-x64.zip'
        Hash = 'fa615bced09b8c080d0e02a43bf17c11a62a6673d5aecf536c21adb6a5496770'
    },
    @{
        Runtime = 'net48'; Arch = 'x86'
        File = 'Saraff.Twain.DS-1.2.2-net48-x86.zip'
        Hash = '0f4db1b1dea3f00411e702cc4de76117004abf4b79c7245846d0b1dfca1a7b73'
    },
    @{
        Runtime = 'net8'; Arch = 'x64'
        File = 'Saraff.Twain.DS-1.2.2-net8-x64.zip'
        Hash = '51b87c292cbaba91951da1c877d7890440b8fabf46ff9ea1ebcd5b84f02ad3c4'
    },
    @{
        Runtime = 'net8'; Arch = 'x86'
        File = 'Saraff.Twain.DS-1.2.2-net8-x86.zip'
        Hash = 'de0097e5de846aac11c40add4bf8c19c4c7d844fed6c8e3171fb06e74822ce40'
    }
)

New-Item -ItemType Directory -Force -Path $tempRoot | Out-Null
New-Item -ItemType Directory -Force -Path $destinationRoot | Out-Null

foreach($artifact in $artifacts) {
    $url = "https://github.com/saraff-9EB1047A4BEB4cef8506B29BA325BD5A/Saraff.Twain.DS/releases/download/v$Version/$($artifact.File)"
    $zipPath = Join-Path $tempRoot $artifact.File

    if(-not (Test-Path -LiteralPath $zipPath)) {
        Write-Host "Downloading $($artifact.File)..."
        Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $zipPath -TimeoutSec 180
    }

    $actualHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $zipPath).Hash.ToLowerInvariant()
    if($actualHash -ne $artifact.Hash) {
        throw "SHA-256 mismatch for $($artifact.File): $actualHash"
    }

    $target = Join-Path $destinationRoot (Join-Path $artifact.Runtime $artifact.Arch)
    if(Test-Path -LiteralPath $target) {
        Remove-Item -LiteralPath $target -Recurse -Force
    }

    New-Item -ItemType Directory -Force -Path $target | Out-Null
    Expand-Archive -LiteralPath $zipPath -DestinationPath $target -Force
    Write-Host "Extracted $($artifact.Runtime)-$($artifact.Arch) to $target"
}

# The published net8 DSX runtimeconfig only declares Microsoft.NETCore.App.
# Saraff.Twain.DS references System.Windows.Forms.Primitives, so the host must
# also load Microsoft.WindowsDesktop.App. Keep a pristine copy for audit.
$runtimeConfigs = Get-ChildItem -LiteralPath $destinationRoot -Recurse -Filter 'Saraff.Twain.DSX_*.runtimeconfig.json'
foreach($configFile in $runtimeConfigs) {
    $original = "$($configFile.FullName).orig"
    if(-not (Test-Path -LiteralPath $original)) {
        Copy-Item -LiteralPath $configFile.FullName -Destination $original
    }

    $json = Get-Content -LiteralPath $configFile.FullName -Raw | ConvertFrom-Json
    if($null -eq $json.runtimeOptions) {
        throw "runtimeOptions is missing in $($configFile.FullName)"
    }

    $runtimeOptions = $json.runtimeOptions
    $frameworks = @()
    if($runtimeOptions.PSObject.Properties.Name -contains 'frameworks') {
        foreach($framework in @($runtimeOptions.frameworks)) {
            if($null -ne $framework) {
                $frameworks += $framework
            }
        }
    } elseif($runtimeOptions.PSObject.Properties.Name -contains 'framework') {
        if($null -ne $runtimeOptions.framework) {
            $frameworks += $runtimeOptions.framework
        }
        $runtimeOptions.PSObject.Properties.Remove('framework')
    }

    if(-not ($frameworks | Where-Object { $_.name -eq 'Microsoft.NETCore.App' })) {
        $frameworks = @([pscustomobject]@{ name = 'Microsoft.NETCore.App'; version = '8.0.0' }) + $frameworks
    }

    if(-not ($frameworks | Where-Object { $_.name -eq 'Microsoft.WindowsDesktop.App' })) {
        $frameworks += [pscustomobject]@{ name = 'Microsoft.WindowsDesktop.App'; version = '8.0.0' }
    }

    if($runtimeOptions.PSObject.Properties.Name -contains 'frameworks') {
        $runtimeOptions.frameworks = @($frameworks)
    } else {
        $runtimeOptions | Add-Member -NotePropertyName frameworks -NotePropertyValue @($frameworks) -Force
    }

    $text = $json | ConvertTo-Json -Depth 100
    [System.IO.File]::WriteAllText($configFile.FullName, $text, (New-Object System.Text.UTF8Encoding($false)))
    Write-Host "Patched $($configFile.FullName)"
}

$manifest = [ordered]@{
    package = 'Saraff.Twain.DS'
    version = $Version
    source = 'https://github.com/saraff-9EB1047A4BEB4cef8506B29BA325BD5A/Saraff.Twain.DS/releases'
    runtimeConfigPatch = 'Microsoft.WindowsDesktop.App 8.0.0 added for net8 payloads'
    artifacts = @($artifacts | ForEach-Object {
        [ordered]@{
            runtime = $_.Runtime
            arch = $_.Arch
            file = $_.File
            sha256 = $_.Hash
        }
    })
}

$manifestPath = Join-Path $destinationRoot 'manifest.json'
$manifest | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $manifestPath -Encoding UTF8
Write-Host "Wrote $manifestPath"

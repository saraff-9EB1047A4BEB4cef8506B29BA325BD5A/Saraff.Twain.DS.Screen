[CmdletBinding()]
param(
    [string]$Version = '1.3.3',
    [string]$Destination,
    [string]$LocalRoot,
    [switch]$SkipHashCheck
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
        File = "Saraff.Twain.DS-$Version-net48-x64.zip"
        Hash = 'f0dede6809edd2c4992a84f4f41b00fc507dfe9276c558eed72d3d71f39c7b1f'
    },
    @{
        Runtime = 'net48'; Arch = 'x86'
        File = "Saraff.Twain.DS-$Version-net48-x86.zip"
        Hash = 'b4925f203c8883edfda159b3a6e74d64e248b88cd56ac6ddd4294df926e2bcf3'
    },
    @{
        Runtime = 'net8'; Arch = 'x64'
        File = "Saraff.Twain.DS-$Version-net8-x64.zip"
        Hash = 'd90eb56951f202699209f163544833855680bff1ee67a3681c8fd104ef1fd254'
    },
    @{
        Runtime = 'net8'; Arch = 'x86'
        File = "Saraff.Twain.DS-$Version-net8-x86.zip"
        Hash = '55edeea3c4b8722b3f36535f5c7955e5c868507a05a4b1109f56c47f77cf8e27'
    }
)

New-Item -ItemType Directory -Force -Path $tempRoot | Out-Null
New-Item -ItemType Directory -Force -Path $destinationRoot | Out-Null

foreach($artifact in $artifacts) {
    $url = "https://github.com/saraff-9EB1047A4BEB4cef8506B29BA325BD5A/Saraff.Twain.DS/releases/download/v$Version/$($artifact.File)"
    $zipPath = Join-Path $tempRoot $artifact.File

    if(-not [string]::IsNullOrWhiteSpace($LocalRoot)) {
        $localZip = Join-Path $LocalRoot $artifact.File
        if(Test-Path -LiteralPath $localZip) {
            Copy-Item -LiteralPath $localZip -Destination $zipPath -Force
        }
    }

    if(-not (Test-Path -LiteralPath $zipPath)) {
        Write-Host "Downloading $($artifact.File)..."
        Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $zipPath -TimeoutSec 180
    }

    if($SkipHashCheck) {
        Write-Host "Skipping SHA-256 check for $($artifact.File)"
    } else {
        if([string]::IsNullOrWhiteSpace($artifact.Hash)) {
            throw "SHA-256 hash is not configured for $($artifact.File)"
        }
        $actualHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $zipPath).Hash.ToLowerInvariant()
        if($actualHash -ne $artifact.Hash) {
            throw "SHA-256 mismatch for $($artifact.File): $actualHash"
        }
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


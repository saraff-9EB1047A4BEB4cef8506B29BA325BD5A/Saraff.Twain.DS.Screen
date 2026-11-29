[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('x86', 'x64')]
    [string]$Arch,

    [string]$OutputDirectory
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
if([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $OutputDirectory = Join-Path $repoRoot 'artifacts\msi'
}
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null

$payloadNet48 = Join-Path $repoRoot "artifacts\payload\net48-$Arch"
$payloadNet8 = Join-Path $repoRoot "artifacts\payload\net8-$Arch"
foreach($payload in @($payloadNet48, $payloadNet8)) {
    if(-not (Test-Path -LiteralPath $payload)) {
        throw "Payload is missing: $payload. Run eng/package.ps1 first."
    }
}

$extensionsRoot = Join-Path $repoRoot 'installer\extensions\4.0.5'
$uiExtension = Get-ChildItem -LiteralPath (Join-Path $extensionsRoot 'ui') -Recurse -Filter 'WixToolset.UI.wixext.dll' -ErrorAction SilentlyContinue | Select-Object -First 1
if($null -eq $uiExtension) {
    throw "WiX UI extension is missing. Run eng/fetch-wix-extensions.ps1 first."
}

$upgradeCode = if($Arch -eq 'x64') {
    '{6CE0C17A-11C1-43CC-ACA2-B19A543BD84F}'
} else {
    '{1C48297F-CD09-4F31-A7CA-10B81B28ED17}'
}

$variables = @{
    Arch = $Arch
    TwainFolder = if($Arch -eq 'x64') { 'twain_64' } else { 'twain_32' }
    MsmArch = if($Arch -eq 'x64') { '64' } else { '32' }
    DotnetArch = $Arch
    ProgramFilesFolder = if($Arch -eq 'x64') { 'ProgramFiles64Folder' } else { 'ProgramFilesFolder' }
    SystemFolder = if($Arch -eq 'x64') { 'System64Folder' } else { 'SystemFolder' }
    ScriptDir = (Join-Path $repoRoot 'installer')
    GuidFolder = '9D171477-A70C-4CB0-B223-4C941677D7E5'
    UpgradeCode = $upgradeCode
    PayloadNet48 = $payloadNet48
    PayloadNet8 = $payloadNet8
    MergeModules = (Join-Path $repoRoot 'MergeModules')
}

$arguments = @(
    'wix', 'build',
    (Join-Path $repoRoot 'installer\ScreenDS.wxs'),
    (Join-Path $repoRoot 'installer\RuntimeDlg.wxs'),
    (Join-Path $repoRoot 'installer\InstallerUI.wxs'),
    '-arch', $Arch,
    '-ext', $uiExtension.FullName,
    '-o', (Join-Path $OutputDirectory "Saraff.Twain.DS.Screen.$Arch.msi"),
    '-pdbtype', 'none'
)

foreach($key in $variables.Keys) {
    $arguments += '-d'
    $arguments += "$key=$($variables[$key])"
}

Push-Location $repoRoot
try {
    & dotnet @arguments
    if($LASTEXITCODE -ne 0) {
        throw "WiX build failed for $Arch."
    }
} finally {
    Pop-Location
}

Write-Host "MSI ready: $(Join-Path $OutputDirectory "Saraff.Twain.DS.Screen.$Arch.msi")"

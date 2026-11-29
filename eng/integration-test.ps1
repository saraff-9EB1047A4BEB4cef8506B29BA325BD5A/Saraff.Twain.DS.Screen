[CmdletBinding()]
param(
    [switch]$Install,

    [ValidateSet('net8', 'net48')]
    [string]$Runtime = 'net8',

    [ValidateSet('x64', 'x86')]
    [string]$Arch = 'x64',

    [string]$MsiPath,

    [switch]$IncludeUi,

    [switch]$KeepLogs
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot 'tests\Saraff.Twain.DS.Screen.IntegrationTests\Saraff.Twain.DS.Screen.IntegrationTests.csproj'

if(-not (Test-Path -LiteralPath $project)) {
    throw "Integration test project not found: $project"
}

if($Arch -ne 'x64') {
    throw 'The integration tests run in a 64-bit host. Run x86 coverage from a 32-bit testhost on a 32-bit Windows installation.'
}

if($Install) {
    if(-not $MsiPath) {
        $MsiPath = Join-Path $repoRoot "artifacts\msi\Saraff.Twain.DS.Screen.$Arch.msi"
    }
    if(-not (Test-Path -LiteralPath $MsiPath)) {
        throw "MSI not found: $MsiPath. Run eng\build-all.ps1 first, or pass -MsiPath."
    }

    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = New-Object Security.Principal.WindowsPrincipal($identity)
    if(-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
        throw 'Installing the MSI requires an elevated PowerShell session.'
    }

    $msiLog = Join-Path $env:TEMP ("saraff-screends-msi-" + [Guid]::NewGuid().ToString('N') + ".log")
    $msiArgs = @(
        '/i', "`"$MsiPath`"",
        '/qn',
        'ARPNOMODIFY=1',
        "RUNTIME=$Runtime",
        '/norestart',
        '/l*v', "`"$msiLog`""
    )
    $process = Start-Process -FilePath 'msiexec.exe' -ArgumentList $msiArgs -Wait -PassThru
    if(@(0, 3010) -notcontains $process.ExitCode) {
        throw "msiexec failed with exit code $($process.ExitCode). Log: $msiLog"
    }
    Write-Host "Installed $MsiPath ($Runtime) - log: $msiLog"
}

$env:SARAFF_SCREEN_DS_REQUIRE_INSTALLED = '1'
if($IncludeUi) {
    $env:SARAFF_SCREEN_DS_UI_TESTS = '1'
}
if($KeepLogs) {
    $env:SARAFF_SCREEN_DS_KEEP_LOGS = '1'
}

try {
    & dotnet test $project -c Release --nologo --filter 'TestCategory=Installed'
    if($LASTEXITCODE -ne 0) {
        throw "Integration tests failed with exit code $LASTEXITCODE."
    }
    Write-Host 'Installed Data Source integration tests passed.'
} finally {
    Remove-Item Env:\SARAFF_SCREEN_DS_REQUIRE_INSTALLED -ErrorAction SilentlyContinue
    Remove-Item Env:\SARAFF_SCREEN_DS_UI_TESTS -ErrorAction SilentlyContinue
    Remove-Item Env:\SARAFF_SCREEN_DS_KEEP_LOGS -ErrorAction SilentlyContinue
}

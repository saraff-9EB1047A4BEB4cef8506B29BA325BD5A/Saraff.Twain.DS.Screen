[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$payloadRoot = Join-Path $repoRoot 'artifacts\payload'

foreach($runtime in @('net48', 'net8')) {
    foreach($arch in @('x86', 'x64')) {
        $payload = Join-Path $payloadRoot "$runtime-$arch"
        & (Join-Path $PSScriptRoot 'verify-payload.ps1') -Runtime $runtime -Arch $arch -Path $payload
    }
}

# net48 runtime smoke test (PowerShell runs on .NET Framework 4.x).
$net48Payload = Join-Path $payloadRoot 'net48-x64'
$logDirectory = Join-Path ([System.IO.Path]::GetTempPath()) ("saraff-screends-net48-" + [Guid]::NewGuid().ToString('N'))
$env:SARAFF_SCREEN_DS_LOG_DIRECTORY = $logDirectory
try {
    [Reflection.Assembly]::LoadFrom((Join-Path $net48Payload 'Saraff.IoC.dll')) | Out-Null
    $dsAssembly = [Reflection.Assembly]::LoadFrom((Join-Path $net48Payload 'Saraff.Twain.DS.dll'))
    [Reflection.Assembly]::LoadFrom((Join-Path $net48Payload 'Saraff.Twain.DS.BitmapSource.dll')) | Out-Null
    $screenAssembly = [Reflection.Assembly]::LoadFrom((Join-Path $net48Payload 'Saraff.Twain.DS.Screen.dll'))

    $assemblyInfo = Join-Path $repoRoot 'Saraff.Twain.DS.Screen\Properties\AssemblyInfo.cs'
    $screenVersionMatch = [regex]::Match(
        (Get-Content -LiteralPath $assemblyInfo -Raw),
        'AssemblyVersion\("(\d+\.\d+\.\d+\.\d+)"')
    if(-not $screenVersionMatch.Success) {
        throw "AssemblyVersion was not found in $assemblyInfo."
    }
    $expectedScreenVersion = $screenVersionMatch.Groups[1].Value
    if($screenAssembly.GetName().Version.ToString() -ne $expectedScreenVersion) {
        throw "Unexpected net48 Screen assembly version: $($screenAssembly.GetName().Version), expected $expectedScreenVersion."
    }

    $dataSourceAttribute = $screenAssembly.GetCustomAttributesData() |
        Where-Object { $_.AttributeType.FullName -eq 'Saraff.Twain.DS.DataSourceAttribute' }
    if(-not $dataSourceAttribute) {
        throw 'DataSourceAttribute is missing from the net48 assembly.'
    }

    $bindings = @($screenAssembly.GetCustomAttributesData() |
        Where-Object { $_.AttributeType.FullName -eq 'Saraff.Twain.DS.IoC.BindServiceAttribute' })
    if($bindings.Count -lt 2) {
        throw "Expected at least two IoC bindings, found $($bindings.Count)."
    }

    $loggerType = $screenAssembly.GetType('Saraff.Twain.DS.Screen.Core._LogService', $true)
    $logLevelType = $dsAssembly.GetType('Saraff.Twain.DS.Extensions.LogLevel', $true)
    $logger = [Activator]::CreateInstance($loggerType, $true)
    $level = [Enum]::Parse($logLevelType, 'Info')
    $loggerType.GetMethod('Write', [Type[]]@([string], $logLevelType)).Invoke($logger, @('smoke net48', $level))
    $loggerType.GetMethod('Write', [Type[]]@([Exception])).Invoke($logger, @([Exception]::new('smoke net48 exception')))

    $logs = @(Get-ChildItem -LiteralPath $logDirectory -Recurse -File -Filter '*.log')
    if($logs.Count -eq 0 -or -not (Get-Content -LiteralPath $logs[0].FullName -Raw).Contains('smoke net48')) {
        throw 'net48 logger did not write the expected file.'
    }

    Write-Host 'Smoke OK: net48-x64'
} finally {
    Remove-Item Env:\SARAFF_SCREEN_DS_LOG_DIRECTORY -ErrorAction SilentlyContinue
    if(Test-Path -LiteralPath $logDirectory) {
        Remove-Item -LiteralPath $logDirectory -Recurse -Force
    }
}

# net8 smoke test runs in a net8.0-windows host with WindowsDesktop available.
foreach($arch in @('x64', 'x86')) {
    $payload = Join-Path $payloadRoot "net8-$arch"
    & dotnet run --project (Join-Path $repoRoot 'tests\Smoke\Saraff.Twain.DS.Screen.Smoke.csproj') -c Release -- $payload $expectedScreenVersion
    if($LASTEXITCODE -ne 0) {
        throw "net8-$arch smoke test failed."
    }
}

Write-Host 'All smoke tests passed.'

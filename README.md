# Saraff Screen DS

[![CI](https://github.com/saraff-9EB1047A4BEB4cef8506B29BA325BD5A/Saraff.Twain.DS.Screen/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/saraff-9EB1047A4BEB4cef8506B29BA325BD5A/Saraff.Twain.DS.Screen/actions/workflows/ci.yml)

**Current release:** [github.com/saraff-9EB1047A4BEB4cef8506B29BA325BD5A/Saraff.Twain.DS.Screen/releases/latest](https://github.com/saraff-9EB1047A4BEB4cef8506B29BA325BD5A/Saraff.Twain.DS.Screen/releases/latest)

TWAIN Data Source that exposes the screen as a scanner. The project is built on
`Saraff.Twain.DS 1.2.2`, `Saraff.Twain.DS.BitmapSource 2.1.2`, and
`Saraff.IoC 2.0.0`.

## Supported matrix

| Variant | Runtime | Architecture | TWAIN directory |
|---|---|---|---|
| `net48-x86` | .NET Framework 4.8 | x86 | `twain_32\9D171477-A70C-4CB0-B223-4C941677D7E5` |
| `net48-x64` | .NET Framework 4.8 | x64 | `twain_64\9D171477-A70C-4CB0-B223-4C941677D7E5` |
| `net8-x86` | .NET 8 Desktop Runtime | x86 | `twain_32\9D171477-A70C-4CB0-B223-4C941677D7E5-net8` |
| `net8-x64` | .NET 8 Desktop Runtime | x64 | `twain_64\9D171477-A70C-4CB0-B223-4C941677D7E5-net8` |

Only one runtime can be installed per architecture. The MSI installs the selected
runtime into its own TWAIN subdirectory, so the Source Manager sees exactly one
`.ds` entry.

## Prerequisites

- Windows SDK / .NET SDK 8 or newer.
- .NET Framework 4.8 targeting pack (for `net48`).
- PowerShell 5.1.
- .NET 8 Desktop Runtime x86/x64 for the `net8` payload.
- Microsoft Visual C++ 2015-2022 Redistributable x86/x64 (checked by the MSI).
- Local WiX 4.0.5 tool: run `dotnet tool restore`.

## Build

Run the commands below from the repository root:

```powershell
dotnet tool restore
dotnet build Saraff.Twain.DS.Screen\Saraff.Twain.DS.Screen.sln -c Release
powershell -ExecutionPolicy Bypass -File eng\build-all.ps1
```

The individual steps are:

```powershell
powershell -ExecutionPolicy Bypass -File eng\fetch-saraff-loaders.ps1
powershell -ExecutionPolicy Bypass -File eng\fetch-wix-extensions.ps1

powershell -ExecutionPolicy Bypass -File eng\package.ps1 -Runtime net48 -Arch x86
powershell -ExecutionPolicy Bypass -File eng\package.ps1 -Runtime net48 -Arch x64
powershell -ExecutionPolicy Bypass -File eng\package.ps1 -Runtime net8  -Arch x86
powershell -ExecutionPolicy Bypass -File eng\package.ps1 -Runtime net8  -Arch x64

powershell -ExecutionPolicy Bypass -File eng\build-msi.ps1 -Arch x86
powershell -ExecutionPolicy Bypass -File eng\build-msi.ps1 -Arch x64

powershell -ExecutionPolicy Bypass -File eng\smoke-test.ps1
```

Outputs:

- `artifacts\payload\{net48|net8}-{x86|x64}` вЂ” deployment payloads.
- `artifacts\msi\Saraff.Twain.DS.Screen.x86.msi`
- `artifacts\msi\Saraff.Twain.DS.Screen.x64.msi`

## Tests

```powershell
dotnet test Saraff.Twain.DS.Screen\Saraff.Twain.DS.Screen.sln -c Release
```

The solution contains two test projects:

- `tests\Saraff.Twain.DS.Screen.Tests` (net48 and net8.0-windows7.0) verifies
  the Data Source contract in-process. TWAIN 2.4 coverage is categorized as
  `TWAIN-2.4`; screen-capture tests are categorized as `Integration` and become
  `Inconclusive` when no interactive desktop is available.
- `tests\Saraff.Twain.DS.Screen.IntegrationTests` (x64, net8.0-windows) drives
  the **installed** Data Source through the real TWAIN DSM: identity
  enumeration and `OPENDS`, capability negotiation, `DAT_IMAGELAYOUT`,
  native/memory/file transfer, feeder sequences, error/state semantics, the
  Source UI (opt-in), and the installed payload layout/version/architecture.

The integration tests report `Inconclusive` when the Data Source is not
installed or the process is not 64-bit. For a strict certification run:

```powershell
$env:SARAFF_SCREEN_DS_REQUIRE_INSTALLED = '1'
dotnet test tests\Saraff.Twain.DS.Screen.IntegrationTests -c Release `
    --filter "TestCategory=Installed"
```

`eng\integration-test.ps1 -Install` installs the built x64 MSI first. The UI
test also requires `SARAFF_SCREEN_DS_UI_TESTS=1`. Screen DS 2.0.9 adds the certification regression tests, including the DSM reload/identity close fix,
certification regression tests (DSM reload, `CAP_SUPPORTEDDATS` item type,
`CAP_XFERCOUNT = -1`, `MSG_ENABLEDSUIONLY`, and feeder re-enable). The exact
passing/skipped counts are updated by the CI install job after the 2.0.9 MSI is
installed. The two strict checks
(`Dsm_SetupFileXferDoesNotOverwriteStandardBuffer` and
`Dsm_ImageInfoUsesStandardTwainFieldOrder`) skip automatically on older installs
and run on 2.0.4+. See `docs\twain-2.4-compliance.md` for the
requirement-to-test mapping and the certification findings.

TWAIN 2.4 self-certification: all four 2.0.9 payloads (net48-x64, net8-x64,
net48-x86, net8-x86) passed all required suites on 2026-11-30. The optional
TWAIN Direct badge is not included.

## CI and releases

`.github\workflows\ci.yml` builds, tests, and packages both MSIs on every push to
`main` and on pull requests; the installers are uploaded as the `msi` workflow
artifact. A separate `integration` job then installs the x64 .NET 8 MSI on the
runner and runs the installed-source TWAIN tests with
`SARAFF_SCREEN_DS_REQUIRE_INSTALLED=1`.

`.github\workflows\release.yml` runs when a `v<major>.<minor>.<patch>` tag is
pushed. It runs the same build, then publishes a GitHub release with both MSIs
and their SHA-256 checksums. The tag must match `AssemblyVersion` in
`Saraff.Twain.DS.Screen\Properties\AssemblyInfo.cs` and the MSI `Package`
version in `installer\ScreenDS.wxs`; `eng\verify-version.ps1` enforces this.

```powershell
git tag v2.0.9
git push origin v2.0.9
```

## Loaders and net8 runtimeconfig

The repository includes the official `vendor\saraff\1.3.3` loader payload.
`eng\fetch-saraff-loaders.ps1` refreshes it from the published GitHub release
and verifies the SHA-256 hashes; run it after the `Saraff.Twain.DS` 1.3.3
release is published. For net8 the script adds
`Microsoft.WindowsDesktop.App 8.0.0` to
`Saraff.Twain.DSX_{arch}.runtimeconfig.json`; the released file only declares
`Microsoft.NETCore.App`, while `Saraff.Twain.DS` and
`Saraff.Twain.DS.BitmapSource` reference Windows Forms and
`System.Drawing.Common`.

The original runtimeconfig is kept next to the patched file as `.orig` for
audit; payload packaging excludes it.

## Logging

`Core._LogService` implements `Saraff.Twain.DS.Extensions.ILog` and is registered
through the DS IoC container:

```csharp
[assembly: IoC.BindService(typeof(Extensions.ILog), typeof(Core._LogService))]
```

Logs are written to:

```text
%LOCALAPPDATA%\Saraff\ScreenDS\logs\screen-ds-{arch}-{pid}-{date}.log
```

Configuration:

- `SARAFF_SCREEN_DS_LOG_DIRECTORY`
- `SARAFF_SCREEN_DS_LOG_LEVEL` (`Trace`, `Info`, `Warning`, `Error`, `None`)
- `SARAFF_SCREEN_DS_LOG_TO_FILE` (`true`/`false`)

For net48 the same values can be placed in `Saraff.Twain.DS.dll.config`
`appSettings`.

## Installer notes

- The `net48` MSI also registers `Saraff.Twain.DS.dll` and `Saraff.IoC.dll` in the
  GAC. The `net48` `.ds` loader resolves its managed references through the TWAIN
  client's AppDomain, not through the Data Source directory; without the GAC
  copies, a 64-bit client such as IrfanView terminates with an unhandled
  `FileNotFoundException` from `DS_Entry`. The `net8` variant uses
  `Saraff.Twain.DSX_{arch}.deps.json`/`.runtimeconfig.json` and does not require
  GAC registration.
- The 1.2.0 transfer/identity workarounds were removed in 2.0.3 after
  `Saraff.Twain.DS` 1.2.1 fixed the native transfer lock and the handler-identity
  double dispose.
- The MSI uses the legacy UpgradeCodes so 1.0.x installations are removed by a
  major upgrade.
- Runtime selection happens before MSI costing, so only the selected payload is
  installed.
- `ARPNOMODIFY=1`: runtime switching is done by uninstalling and reinstalling
  with the desired runtime. Repair/remove are supported.
- The TWAIN DSM merge module is embedded. Visual C++ runtime is a prerequisite
  and is verified with a file search.
- The old `Saraff.Twain.DS.Screen.Installer_x86/x64` vdproj projects were
  removed; `installer\*.wxs` is the supported installer source.

## Known limitations

- `.NET 8 Desktop Runtime` detection checks the shared framework directory, not
  the exact patch version.
- Prerequisites are not downloaded automatically; a Burn bundle can be added
  later if silent prerequisite installation is required.
- Monitor selection is not exposed in the DS UI yet; `_ScreenService` uses the
  primary screen and its effective DPI.
- Runtime switching uses uninstall/reinstall; MSI modify is disabled because
  the runtime is part of component selection.
- `wix msi validate` reports a benign ICE82 warning for the x64 TWAIN DSM merge
  module (`System64Folder` cost actions share sequence 1).

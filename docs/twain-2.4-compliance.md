# TWAIN 2.4 compliance coverage

This repository has two layers of automated tests:

- `tests/Saraff.Twain.DS.Screen.Tests` verifies the Data Source contract
  in-process: attribute metadata, capability definitions, layout math, image
  acquisition, logging, and the installer payload contract.
- `tests/Saraff.Twain.DS.Screen.IntegrationTests` drives the **installed**
  Data Source through the real TWAIN Data Source Manager (`dsm_Entry`) and is
  intended to be the evidence base for TWAIN 2.4 certification.

## Running the tests

```powershell
dotnet test Saraff.Twain.DS.Screen\Saraff.Twain.DS.Screen.sln -c Release
```

The integration project runs only on 64-bit Windows. When the Data Source is
not installed, its tests report `Inconclusive` and the solution run still
succeeds. To make a certification run strict:

```powershell
$env:SARAFF_SCREEN_DS_REQUIRE_INSTALLED = '1'
dotnet test tests\Saraff.Twain.DS.Screen.IntegrationTests -c Release `
    --filter "TestCategory=Installed"
```

`eng/integration-test.ps1` can optionally install the x64 MSI first and then
run the strict integration suite:

```powershell
powershell -ExecutionPolicy Bypass -File eng\integration-test.ps1 -Install -Runtime net8 -Arch x64
```

The interactive Source UI test is opt-in because it needs a real desktop:

```powershell
$env:SARAFF_SCREEN_DS_UI_TESTS = '1'
dotnet test tests\Saraff.Twain.DS.Screen.IntegrationTests -c Release `
    --filter "TestCategory=TWAIN-2.4-UI"
```

Test categories:

| Category | Meaning |
|---|---|
| `TWAIN-2.4` | TWAIN protocol/metadata checks |
| `Installed` | Requires an installed Data Source |
| `DSM` | Uses the real TWAIN Data Source Manager |
| `Integration` | Captures the interactive desktop |
| `TWAIN-2.4-UI` | Opens the Data Source UI; opt-in |

## Verified automatically

| TWAIN 2.4 requirement | Test |
|---|---|
| `TW_IDENTITY.ProtocolMajor/Minor` is 2.4 or newer | `Twain24ComplianceTests.DataSource_DeclaresTwain24AndControlImageGroups` |
| `SupportedGroups` contains `DG_CONTROL`, `DG_IMAGE`, and `DF_DS2` | `Twain24ComplianceTests.DataSource_DeclaresTwain24AndControlImageGroups` |
| Data Source identity has product, company, version, language, country, and connection limit | `Twain24ComplianceTests.DataSource_IdentityMetadataIsComplete` |
| Required control and image capabilities are advertised | `Twain24ComplianceTests.DataSource_AdvertisesRequiredTwainCapabilities` |
| `CAP_DEVICEONLINE` reflects the screen service state | `CapabilityTests.DeviceOnline_ReflectsScreenServiceState` |
| `ICAP_XRESOLUTION` and `ICAP_YRESOLUTION` use `TWTY_FIX32`, enumeration values, and required operations | `CapabilityTests.XResolution_IsFix32EnumWithRequiredOperations`, `CapabilityTests.YResolution_IsFix32EnumWithRequiredOperations` |
| `ICAP_BITDEPTH` advertises 24 and 48 bpp with required operations | `CapabilityTests.BitDepth_Advertises24And48BppWithRequiredOperations` |
| `ICAP_PIXELTYPE` is RGB, `ICAP_PLANARCHUNKY` is chunky, `ICAP_PIXELFLAVOR` is chocolate | `Twain24ComplianceTests.DataSource_ImageTransferAttributesMatchSpecification` |
| `ICAP_XFERMECH` advertises native, memory, and file transfer; BMP, TIFF, and JPEG are available | `Dsm_AdvertisesRequiredCapabilitiesAndDatasets`, `Dsm_ImageFileFormatUsesStandardTwainValues`, `Twain24ComplianceTests.DataSource_ImageTransferAttributesMatchSpecification` |
| Memory transfer buffer is at least 64 KB | `Dsm_MemoryTransferProducesValidStrips` |
| `ICAP_PHYSICALWIDTH`, `ICAP_PHYSICALHEIGHT`, `ICAP_XNATIVERESOLUTION`, `ICAP_YNATIVERESOLUTION` follow the screen DPI | `CapabilityTests.PhysicalAndNativeResolution_AreDerivedFromScreenService`, `Dsm_PhysicalGeometryFollowsPrimaryScreen` |
| Feeder document count capability is exposed and typed correctly | `CapabilityTests.FeederXferCount_IsInt16OneValueCapability` |
| `DAT_IMAGELAYOUT` is expressed in inches and rejected outside the screen bounds | `Dsm_ImageLayoutIsExpressedInInches`, `Dsm_RejectsOutOfBoundsImageLayout` |
| Standard `TW_SETUPFILEXFER` layout (260 bytes, no overflow) | `Dsm_SetupFileXferDoesNotOverwriteStandardBuffer` (2.0.4+) |
| Standard `TW_IMAGEINFO` field order (`BitsPerSample[8]`, then `SamplesPerPixel`) | `Dsm_ImageInfoUsesStandardTwainFieldOrder` (2.0.4+) |
| Acquired images honor layout, requested DPI, and 24/48 bpp | `ImageAcquisitionTests.Acquire_*`, `Dsm_NativeTransferProducesAValidDib` |
| Native, memory, and BMP file transfers complete and return valid payloads | `Dsm_NativeTransferProducesAValidDib`, `Dsm_MemoryTransferProducesValidStrips`, `Dsm_FileTransferWritesBmp` |
| Feeder acquisition stops after the configured document count | `ImageAcquisitionTests.Acquire_FeederSeriesStopsAfterConfiguredCount`, `Dsm_FeederTransfersConfiguredDocumentCount` |
| The installed source is enumerated and opened through the DSM | `Dsm_EnumeratesInstalledSourceWithTwain24Identity` |
| DSM state errors are reported instead of crashing | `Dsm_RejectsImageTransferBeforeEnable`, `Dsm_RejectsUnknownCapability`, `Dsm_SetGetResetAndInvalidValueSemantics` |
| The installed payload is complete, versioned, and architecture-correct | `InstalledDataSourceTests.*` |
| The Source UI can be displayed and closed | `Dsm_ShowUiDisplaysAndClosesSourceUi` (opt-in) |
| `ILog` is registered through the Data Source DI container | `InfrastructureAndLoggingTests.Assembly_RegistersLogServiceThroughIoC` |
| IoC service bindings use `System.ComponentModel.IComponent` implementations required by the container | `InfrastructureAndLoggingTests.IoCServiceBindings_ImplementIComponent` |

The unit tests instantiate the Data Source and its capabilities directly with a
test IoC factory. The integration tests use a minimal TWAIN application harness
(`tests/Saraff.Twain.DS.Screen.IntegrationTests/Twain`) that is built on the
documented structures and messages; it does not reference the Data Source
assembly, so the installed payload is exercised as a black box.

## Certification findings (fixed in 2.0.9)

The official TWAIN 2.4 self-certification tool (`twaincscert` 2.4.11, x64)
against the 2.0.4 net48-x64 payload reported the following defects. They are
fixed in `Saraff.Twain.DS` 1.3.3, `Saraff.Twain.DS.BitmapSource` 2.1.6, and
Screen DS 2.0.9:

1. **`CAP_SUPPORTEDDATS` used `TWTY_UINT16`.** TWAIN 2.4 requires
   `TWTY_UINT32`. The base library now declares a `TW_UINT32` array and
   marshals each `TW_DAT` value into a 32-bit slot
   (`Dsm_SupportedDatsUsesUInt32ItemType`).
2. **Re-opening the Source after a DSM unload failed with
   `TWCC_OPERATIONERROR`.** The Source Manager sends
   `DAT_ENTRYPOINT/MSG_SET` again with the same DSM identity; the base library
   used `Dictionary.Add` and threw on the duplicate key. It now replaces the
   entry point for that identity
   (`Dsm_ReopensAfterDataSourceManagerReload`).
3. **`MSG_ENABLEDSUIONLY` returned `TWCC_BADPROTOCOL`.** The base library only
   handled `MSG_ENABLEDS`. UI-only mode now enters state 5, shows the Source UI
   without starting acquisition, rejects image-layout changes with
   `TWCC_SEQERROR`, and accepts `MSG_DISABLEDS`
   (`Dsm_EnableDsUIOnlyAllowsDisableAndRejectsLayoutChanges`).
4. **`CAP_XFERCOUNT` defaulted to 1.** TWAIN 2.4 requires `-1` after
   `MSG_OPENDS` and `MSG_RESET`
   (`Dsm_XferCountDefaultAndResetAreMinusOne`).
5. **Vendor `0x8001 FEEDERXFERCOUNT` advertised `MSG_SET` without `MSG_RESET`.**
   The capability now supports `RESET` and keeps the configured capacity
   independent from the remaining count of the current session.
6. **A second feeder acquisition failed with `TWCC_BUMMER`.** The remaining
   feeder count was stored in the capability and stayed at zero after a
   completed series. It is now reset from the configured capacity on every
   `MSG_ENABLEDS` (`Dsm_FeederCanBeEnabledAgainAfterASeries`).
7. **`CAP_XFERCOUNT = -1` with the feeder disabled produced an endless image
   series.** A flatbed Source now sets `PendingXfers = 1` for an indeterminate
   request and ends the series after one image.
8. **`MSG_CLOSEDS` left a stale handler when the certification tool supplied a
   different application id than `MSG_OPENDS`.** The next `MSG_OPENDS` returned
   `TWCC_OPERATIONERROR` with a duplicate dictionary key. Close now matches the
   handler by identity when the id differs, and `MSG_OPENDS` replaces a stale
   connection instead of throwing.
9. **Closing the Data Source also removed the DSM entry point.** The stress,
   non-UI transfer, and UI transfer suites then failed `MSG_ENABLEDS` with
   `TWCC_OPERATIONERROR` because `DsmInvoke` had no `DSM_Entry` pointer. The
   DSM entry is now kept until the Source Manager replaces it on the next load.
10. **`ICAP_COMPRESSION` did not advertise RESET in native transfer mode.** The
    `090 MSG_RESET` suite returned `TWCC_CAPBADOPERATION`. The capability now
    always advertises `SET`/`RESET`; native transfer still limits the value to
    `TWCP_NONE`.

Regression coverage: 438 `Saraff.Twain.DS` tests and 23 Screen DS tests on
net48 and net8.

Certification result: all four 2.0.9 payloads (net48-x64, net8-x64,
net48-x86, net8-x86) passed TWAIN 2.4 self-certification on 2026-11-30. All
required suites (`010`-`090`) pass; the optional `100 TWAIN Direct Badge` suite
still reports missing TWAIN Direct features and does not affect certification.
The available reports are at
`%USERPROFILE%\Desktop\TWAIN Self Certification\Saraff_Screen_DS_v02.00_\WINDOWS_64`
as `net48-x64-20261130.txt` and `net8-x64-20261130.txt`, and under `WINDOWS_32`
as `net8-x86-20261130.txt`. The net48-x86 run also passed, but its report was
overwritten by the net8-x86 run and should be regenerated for the certification
package.

## Certification findings (fixed in 2.0.4)

The integration suite exposed two non-compliance/memory-safety defects in the
Saraff.Twain.DS 1.2.0 base library (plus one interoperability recommendation).
Both defects are fixed in `Saraff.Twain.DS` 1.2.2 / `Saraff.Twain.DS.BitmapSource`
2.1.2, which Screen DS 2.0.4 consumes. The strict checks are version-gated: they
report `Inconclusive` on installs older than 2.0.4 and run automatically on
2.0.4 or newer.

1. **Critical: `DAT_SETUPFILEXFER` overflows the standard application buffer.**
   TWAIN defines `TW_SETUPFILEXFER.VRefNum` as `TW_INT16` (260-byte structure).
   The base library marshaled it as `nint` (8 bytes on x64), making the structure
   266 bytes. `DAT_SETUPFILEXFER/MSG_GET` and `MSG_GETDEFAULT` therefore wrote
   six bytes past a standard application buffer. Against 2.0.2 the check
   `Dsm_SetupFileXferDoesNotOverwriteStandardBuffer` reports bytes
   `260,261,262,263,264,265` overwritten. Real clients could corrupt the process
   heap or crash. The harness keeps a 266-byte buffer while an older source is
   installed; remove that workaround once 2.0.4 is installed.

2. **`DAT_IMAGEINFO` swapped `BitsPerSample` and `SamplesPerPixel`.**
   The base library marshaled `SamplesPerPixel` before `BitsPerSample[8]`.
   TWAIN requires `BitsPerSample[8]` first. A standard client read
   `BitsPerSample=[3,8,8,8,0,0,0,0]` and `SamplesPerPixel=0` for a 24-bpp RGB
   image. Against 2.0.2 the check `Dsm_ImageInfoUsesStandardTwainFieldOrder`
   captures this.

3. **Recommendation: initialize `DAT_IMAGELAYOUT` when the source opens.**
   `DAT_IMAGELAYOUT/MSG_GET` returns an empty frame before the first
   `MSG_RESET`. `ScreenDataSource.DefaultImageLayout` is the full primary
   screen, and `MSG_RESET` returns it, but applications expect a valid current
   layout without an explicit reset. Initializing it from
   `DefaultImageLayout` in state 4 would improve interoperability.

The suite also confirmed the TWAIN constants used by the source:
`TWFF_TIFF = 0`, `TWFF_BMP = 2`, and `TWFF_JFIF = 4`. Two harness-level
structure mistakes were found and fixed while adding the DSM tests:

- `DAT_IMAGELAYOUT` uses `TW_IMAGELAYOUT` (frame plus document/page/frame
  numbers, 24 bytes), not a bare `TW_FRAME`. `ICAP_IMAGELAYOUT` does not exist
  in TWAIN 2.x; `0x1113` is `ICAP_SHADOW`.
- `TW_STATUS` is four bytes (`ConditionCode` plus `Reserved`), and
  `TW_IMAGEMEMXFER.Memory` is a `TW_MEMORY` structure
  (`Flags`/`Length`/`TheMem`), not a raw pointer. The application allocates the
  buffer advertised by `DAT_SETUPMEMXFER` and uses `TWMF_APPOWNS | TWMF_POINTER`.

## Requires the TWAIN certification suite or a clean VM

The following still need the official TWAIN 2.4 Certification Test Suite and
clean Windows 10/11 machines (x86 and x64):

- All four 2.0.9 payloads passed on 2026-11-30. Keep the net48-x64, net8-x64,
  and net8-x86 reports; regenerate the net48-x86 report (it was overwritten by
  the net8-x86 run) for the certification package.
- The 32-bit tool and DSM are verified with both net48-x86 and net8-x86
  payloads.
- DSM versions other than the installed 2.3 (`twaindsm.dll` 2.3.0.0 ships in the
  merge module and on current Windows installations).
- Monitor selection, per-monitor DPI virtualization, RDP, locked desktop, and
  session 0 behavior.
- Real ADF/feeder hardware; the source emulates documents using
  `CAP_FEEDERENABLED`/`ICAP_XFERCOUNT`/custom `FEEDERXFERCOUNT`.
- Installer upgrade, repair, uninstall, and prerequisite handling on a clean
  machine.
- Long-running stability, repeated open/close cycles, and multi-application
  connection limits (64).

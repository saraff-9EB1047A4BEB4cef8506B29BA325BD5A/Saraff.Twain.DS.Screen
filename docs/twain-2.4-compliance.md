# TWAIN 2.4 compliance coverage

This repository contains automated checks for the parts of TWAIN 2.4 that can
be verified without the TWAIN Data Source Manager (DSM) and a physical scanner.
The tests live in `tests/Saraff.Twain.DS.Screen.Tests`.

Run them from the repository root:

```powershell
dotnet test Saraff.Twain.DS.Screen\Saraff.Twain.DS.Screen.sln -c Release
```

The TWAIN-specific tests are marked with the `TWAIN-2.4` test category. The
screen-capture tests are marked with `Integration`; they use the interactive
desktop and report `Inconclusive` when no desktop is available.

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
| `ICAP_XFERMECH` advertises file transfer; BMP, TIFF, and JPEG are available | `Twain24ComplianceTests.DataSource_ImageTransferAttributesMatchSpecification` |
| Memory transfer buffer is at least 64 KB | `Twain24ComplianceTests.DataSource_ImageTransferAttributesMatchSpecification` |
| `ICAP_PHYSICALWIDTH`, `ICAP_PHYSICALHEIGHT`, `ICAP_XNATIVERESOLUTION`, `ICAP_YNATIVERESOLUTION` follow the screen DPI | `CapabilityTests.PhysicalAndNativeResolution_AreDerivedFromScreenService` |
| Feeder document count capability is exposed and typed correctly | `CapabilityTests.FeederXferCount_IsInt16OneValueCapability` |
| `ICAP_IMAGELAYOUT` is expressed in inches and rejected outside the screen bounds | `Twain24ComplianceTests.DataSource_ImageLayoutUsesInchesAndRejectsOutOfBoundsLayout` |
| Acquired images honor layout, requested DPI, and 24/48 bpp | `ImageAcquisitionTests.Acquire_*` |
| Feeder acquisition stops after the configured document count | `ImageAcquisitionTests.Acquire_FeederSeriesStopsAfterConfiguredCount` |
| `ILog` is registered through the Data Source DI container | `InfrastructureAndLoggingTests.Assembly_RegistersLogServiceThroughIoC` |
| IoC service bindings use `System.ComponentModel.IComponent` implementations required by the container | `InfrastructureAndLoggingTests.IoCServiceBindings_ImplementIComponent` |

The tests instantiate the Data Source and its capabilities directly with a test
IoC factory. This verifies attribute metadata, capability operations, value
conversion, layout math, and image acquisition without requiring installation
of the Data Source.

## Requires the TWAIN test suite or manual verification

The following are outside the scope of an in-process unit test and should be
checked with the TWAIN 2.4 Certification Test Suite / a TWAIN application on a
clean machine:

- DSM state transitions (`OPENDS`, `ENABLEDS`, `XFERREADY`, `DISABLEDS`, `CLOSEDS`).
- Modal and non-modal Source UI behavior; `CAP_UICONTROLLABLE`.
- Actual file transfer payloads for BMP, TIFF, and JPEG, including multi-page
  transfers.
- Memory transfer (`TWSX_MEMORY`) buffer negotiation and `TWRC_XFERDONE`.
- 32-bit and 64-bit loader registration and discovery by the TWAIN DSM.
- Monitor selection, DPI virtualization, RDP, locked desktop, and session 0.
- Multi-page feeder behavior under real DSM event sequencing.
- TWAIN 2.4 certification and logo compliance.

These items are tracked in the repository checklist and should be exercised on
clean Windows 10/11 x86 and x64 environments before release.

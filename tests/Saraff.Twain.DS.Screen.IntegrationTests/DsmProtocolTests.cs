using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using FormsScreen = System.Windows.Forms.Screen;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Saraff.Twain.DS.Screen.IntegrationTests.Twain;

namespace Saraff.Twain.DS.Screen.IntegrationTests {

    [TestClass]
    [TestCategory("TWAIN-2.4")]
    [TestCategory("Installed")]
    [TestCategory("DSM")]
    public sealed class DsmProtocolTests {

        [TestMethod]
        public void Dsm_EnumeratesInstalledSourceWithTwain24Identity() {
            TestEnvironment.RequireInstalledDirectory();

            TwainRunner.Run(session => {
                var _identity = session.DataSourceIdentity;

                Assert.AreEqual(TestEnvironment.ProductName, _identity.ProductName);
                Assert.AreEqual(TestEnvironment.Manufacturer, _identity.Manufacturer);
                Assert.AreEqual(2, _identity.ProtocolMajor, "TWAIN protocol major version must be 2.");
                Assert.IsTrue(_identity.ProtocolMinor >= 4, "TWAIN 2.4 or newer is required.");

                Assert.AreNotEqual(0u, _identity.SupportedGroups & TwDg.Control, "DG_CONTROL must be supported.");
                Assert.AreNotEqual(0u, _identity.SupportedGroups & TwDg.Image, "DG_IMAGE must be supported.");
                Assert.AreNotEqual(0u, _identity.SupportedGroups & 0x40000000u, "DF_DS2 must be set for a TWAIN 2.x source.");

                Assert.IsTrue(
                    session.EnumeratedDataSources.Any(source =>
                        string.Equals(source.ProductName, TestEnvironment.ProductName, StringComparison.Ordinal)),
                    "The installed Data Source was not returned by DAT_IDENTITY/MSG_GET.");
            });
        }

        [TestMethod]
        public void Dsm_AdvertisesRequiredCapabilitiesAndDatasets() {
            TestEnvironment.RequireInstalledDirectory();

            TwainRunner.Run(session => {
                var _capabilities = session
                    .GetCapability(TwCap.SupportedCaps)
                    .Items
                    .Select(Convert.ToUInt16)
                    .ToArray();

                foreach(var _capability in new[] {
                    TwCap.DeviceOnline,
                    TwCap.SupportedCaps,
                    TwCap.SupportedDats,
                    TwCap.ICompression,
                    TwCap.BitOrder,
                    TwCap.UIControllable,
                    TwCap.XferCount,
                    TwCap.FeederEnabled,
                    TwCap.IPixelType,
                    TwCap.BitDepth,
                    TwCap.PlanarChunky,
                    TwCap.PixelFlavor,
                    TwCap.IUnits,
                    TwCap.IXferMech,
                    TwCap.ImageFileFormat,
                    TwCap.XResolution,
                    TwCap.YResolution,
                    TwCap.PhysicalWidth,
                    TwCap.PhysicalHeight,
                    TwCap.XNativeResolution,
                    TwCap.YNativeResolution,
                    TwCap.FeederXferCount
                }) {
                    CollectionAssert.Contains(_capabilities, _capability, "Missing TWAIN capability: ICAP_0x" + _capability.ToString("X4"));
                }

                var _datasets = session
                    .GetCapability(TwCap.SupportedDats)
                    .Items
                    .Select(Convert.ToUInt16)
                    .ToArray();

                foreach(var _dataset in new[] {
                    TwDat.Capability,
                    TwDat.PendingXfers,
                    TwDat.SetupMemXfer,
                    TwDat.SetupFileXfer,
                    TwDat.UserInterface,
                    TwDat.ImageInfo,
                    TwDat.ImageLayout,
                    TwDat.ImageMemXfer,
                    TwDat.ImageNativeXfer,
                    TwDat.ImageFileXfer
                }) {
                    CollectionAssert.Contains(_datasets, _dataset, "Missing TWAIN data set: DAT_0x" + _dataset.ToString("X4"));
                }

                var _xferMechs = session
                    .GetCapability(TwCap.IXferMech)
                    .Items
                    .Select(Convert.ToUInt16)
                    .ToArray();
                Assert.IsTrue(_xferMechs.Contains(TwSx.Native), "TWSX_NATIVE must be supported. Actual: " + string.Join(",", _xferMechs));
                Assert.IsTrue(_xferMechs.Contains(TwSx.File), "TWSX_FILE must be supported. Actual: " + string.Join(",", _xferMechs));
            });
        }

        [TestMethod]
        public void Dsm_ReportsTypeMetadataAndCurrentValues() {
            TestEnvironment.RequireInstalledDirectory();

            TwainRunner.Run(session => {
                Assert.AreEqual(96f, Convert.ToSingle(session.GetCapability(TwCap.XResolution, TwMsg.GetCurrent).Value), 0.01f);
                Assert.AreEqual(96f, Convert.ToSingle(session.GetCapability(TwCap.YResolution, TwMsg.GetCurrent).Value), 0.01f);
                Assert.AreEqual((ushort)24, Convert.ToUInt16(session.GetCapability(TwCap.BitDepth, TwMsg.GetCurrent).Value));
                Assert.AreEqual(TwPt.RGB, Convert.ToUInt16(session.GetCapability(TwCap.IPixelType, TwMsg.GetCurrent).Value));
                Assert.AreEqual(TwPc.Chunky, Convert.ToUInt16(session.GetCapability(TwCap.PlanarChunky, TwMsg.GetCurrent).Value));
                Assert.AreEqual(TwPf.Chocolate, Convert.ToUInt16(session.GetCapability(TwCap.PixelFlavor, TwMsg.GetCurrent).Value));
                Assert.AreEqual((ushort)0, Convert.ToUInt16(session.GetCapability(TwCap.IUnits, TwMsg.GetCurrent).Value), "ICAP_UNITS must be inches.");
                Assert.IsTrue(Convert.ToBoolean(session.GetCapability(TwCap.UIControllable, TwMsg.GetCurrent).Value));
                Assert.IsTrue(Convert.ToBoolean(session.GetCapability(TwCap.DeviceOnline, TwMsg.GetCurrent).Value));
                Assert.IsTrue(session.GetCapability(TwCap.FeederEnabled, TwMsg.GetCurrent).Value is bool, "ICAP_FEEDERENABLED must be TWTY_BOOL.");
                Assert.AreEqual((short)1, Convert.ToInt16(session.GetCapability(TwCap.FeederXferCount, TwMsg.GetCurrent).Value));

                var _depths = session.GetCapability(TwCap.BitDepth).Items.Select(Convert.ToUInt16).ToArray();
                CollectionAssert.Contains(_depths, (ushort)24);
                CollectionAssert.Contains(_depths, (ushort)48);

                var _resolutions = session.GetCapability(TwCap.XResolution).Items.Select(Convert.ToSingle).ToArray();
                foreach(var _dpi in new[] { 75f, 96f, 100f, 150f, 200f, 300f, 600f }) {
                    CollectionAssert.Contains(_resolutions, _dpi, "Missing X resolution: " + _dpi);
                }

                var _formats = session.GetCapability(TwCap.ImageFileFormat).Items.Select(Convert.ToUInt16).ToArray();
                Assert.IsTrue(_formats.Contains(TwFf.Bmp), "TWF_BMP must be advertised. Actual formats: " + string.Join(",", _formats));
                Assert.IsTrue(_formats.Contains(TwFf.Jfif), "TWF_JFIF must be advertised. Actual formats: " + string.Join(",", _formats));

                var _support = session.QuerySupport(TwCap.XResolution);
                Assert.AreNotEqual(0u, _support & TwQc.Get, "ICAP_XRESOLUTION must support MSG_GET.");
                Assert.AreNotEqual(0u, _support & TwQc.GetCurrent, "ICAP_XRESOLUTION must support MSG_GETCURRENT.");
                Assert.AreNotEqual(0u, _support & TwQc.GetDefault, "ICAP_XRESOLUTION must support MSG_GETDEFAULT.");
                Assert.AreNotEqual(0u, _support & TwQc.Set, "ICAP_XRESOLUTION must support MSG_SET.");
                Assert.AreNotEqual(0u, _support & TwQc.Reset, "ICAP_XRESOLUTION must support MSG_RESET.");
            });
        }

        [TestMethod]
        public void Dsm_ImageFileFormatUsesStandardTwainValues() {
            TestEnvironment.RequireInstalledDirectory();

            TwainRunner.Run(session => {
                var _formats = session.GetCapability(TwCap.ImageFileFormat).Items.Select(Convert.ToUInt16).ToArray();

                Assert.IsTrue(_formats.Contains(TwFf.Bmp), "TWF_BMP (2) must be advertised. Actual: " + string.Join(",", _formats));
                Assert.IsTrue(_formats.Contains(TwFf.Tiff), "TWF_TIFF (0) must be advertised. Actual: " + string.Join(",", _formats));
                Assert.IsTrue(_formats.Contains(TwFf.Jfif), "TWF_JFIF (4) must be advertised. Actual: " + string.Join(",", _formats));
            });
        }

        [TestMethod]
        public void Dsm_PhysicalGeometryFollowsPrimaryScreen() {
            TestEnvironment.RequireInstalledDirectory();
            if(FormsScreen.PrimaryScreen == null) {
                Assert.Inconclusive("No primary screen is available.");
            }

            TwainRunner.Run(session => {
                var _screen = FormsScreen.PrimaryScreen.Bounds;
                var _xdpi = Convert.ToSingle(session.GetCapability(TwCap.XNativeResolution, TwMsg.GetCurrent).Value);
                var _ydpi = Convert.ToSingle(session.GetCapability(TwCap.YNativeResolution, TwMsg.GetCurrent).Value);
                var _width = Convert.ToSingle(session.GetCapability(TwCap.PhysicalWidth, TwMsg.GetCurrent).Value);
                var _height = Convert.ToSingle(session.GetCapability(TwCap.PhysicalHeight, TwMsg.GetCurrent).Value);

                Assert.IsTrue(_xdpi > 0f && _ydpi > 0f, "Native resolution must be positive.");
                Assert.AreEqual(_xdpi, _ydpi, 0.01f, "A screen source should report square pixels.");
                Assert.AreEqual(_screen.Width, _width * _xdpi, 1.5f, "ICAP_PHYSICALWIDTH must follow the primary screen width.");
                Assert.AreEqual(_screen.Height, _height * _ydpi, 1.5f, "ICAP_PHYSICALHEIGHT must follow the primary screen height.");
            });
        }

        [TestMethod]
        public void Dsm_ImageLayoutIsExpressedInInches() {
            TestEnvironment.RequireInstalledDirectory();
            if(FormsScreen.PrimaryScreen == null) {
                Assert.Inconclusive("No primary screen is available.");
            }

            TwainRunner.Run(session => {
                var _native = Convert.ToSingle(session.GetCapability(TwCap.XNativeResolution, TwMsg.GetCurrent).Value);

                session.AssertSuccess(session.ResetImageLayout(), 0, "DAT_IMAGELAYOUT/MSG_RESET");
                var _defaultLayout = session.GetImageLayout();

                Assert.IsTrue(_defaultLayout.Width > 0f && _defaultLayout.Height > 0f, "DAT_IMAGELAYOUT must not be empty.");
                Assert.AreEqual(FormsScreen.PrimaryScreen.Bounds.Width, _defaultLayout.Width * _native, 1.5f);
                Assert.AreEqual(FormsScreen.PrimaryScreen.Bounds.Height, _defaultLayout.Height * _native, 1.5f);

                session.AssertSuccess(session.SetImageLayout(new RectangleF(0f, 0f, 1f, 1f)), 0, "DAT_IMAGELAYOUT/MSG_SET");
                var _custom = session.GetImageLayout();
                Assert.AreEqual(1f, _custom.Width, 0.01f);
                Assert.AreEqual(1f, _custom.Height, 0.01f);

                session.AssertSuccess(session.ResetImageLayout(), 0, "DAT_IMAGELAYOUT/MSG_RESET");
                var _reset = session.GetImageLayout();
                Assert.AreEqual(_defaultLayout.Width, _reset.Width, 0.01f);
            });
        }

        [TestMethod]
        public void Dsm_RejectsOutOfBoundsImageLayout() {
            TestEnvironment.RequireInstalledDirectory();

            TwainRunner.Run(session => {
                var _rc = session.SetImageLayout(new RectangleF(0f, 0f, 20f, 20f));
                Assert.AreEqual(TwRc.Failure, _rc, "An out-of-bounds layout must be rejected.");
                Assert.AreNotEqual(TwCc.Success, session.GetCondition());
            });
        }

        [TestMethod]
        public void Dsm_SetGetResetAndInvalidValueSemantics() {
            TestEnvironment.RequireInstalledDirectory();

            TwainRunner.Run(session => {
                session.SetOneFix32(TwCap.XResolution, 150f);
                Assert.AreEqual(150f, Convert.ToSingle(session.GetCapability(TwCap.XResolution, TwMsg.GetCurrent).Value), 0.01f);

                var _invalid = session.TrySetOneFix32(TwCap.XResolution, 12345f);
                if(_invalid == TwRc.Success) {
                    Assert.Fail("ICAP_XRESOLUTION accepted a value outside its enumeration without MSG_SETCONSTRAINT.");
                }
                Assert.AreEqual(TwRc.Failure, _invalid);
                Assert.AreNotEqual(TwCc.Success, session.GetCondition());

                session.ResetCapability(TwCap.XResolution);
                Assert.AreEqual(96f, Convert.ToSingle(session.GetCapability(TwCap.XResolution, TwMsg.GetCurrent).Value), 0.01f);
            });
        }

        [TestMethod]
        public void Dsm_RejectsImageTransferBeforeEnable() {
            TestEnvironment.RequireInstalledDirectory();

            TwainRunner.Run(session => {
                IntPtr _handle;
                var _rc = session.GetNativeTransfer(out _handle);

                Assert.AreEqual(TwRc.Failure, _rc, "DAT_IMAGENATIVEXFER must be rejected outside the enabled state.");
                if(_handle != IntPtr.Zero) {
                    TwainNative.GlobalFree(_handle);
                }
                Assert.AreEqual(TwCc.SeqError, session.GetCondition(), "The Source must report TWCC_SEQERROR.");
            });
        }

        [TestMethod]
        public void Dsm_SetupFileXferDoesNotOverwriteStandardBuffer() {
            TestEnvironment.RequireInstalledVersion(new Version(2, 0, 4), "DAT_SETUPFILEXFER standard-buffer check");

            TwainRunner.Run(session => {
                const int _standardSize = 260;
                const int _canarySize = 16;
                var _buffer = Marshal.AllocHGlobal(_standardSize + _canarySize);
                try {
                    for(var _index = 0; _index < _standardSize + _canarySize; _index++) {
                        Marshal.WriteByte(_buffer, _index, 0xAA);
                    }

                    var _rc = session.GetSetupFileXferRaw(_buffer);
                    Assert.AreEqual(TwRc.Success, _rc, "DAT_SETUPFILEXFER/MSG_GET must succeed.");

                    var _overwritten = new List<int>();
                    for(var _index = _standardSize; _index < _standardSize + _canarySize; _index++) {
                        if(Marshal.ReadByte(_buffer, _index) != 0xAA) {
                            _overwritten.Add(_index);
                        }
                    }

                    Assert.AreEqual(
                        0,
                        _overwritten.Count,
                        "DAT_SETUPFILEXFER/MSG_GET overwrote bytes beyond the standard 260-byte TW_SETUPFILEXFER buffer: " +
                        string.Join(",", _overwritten));
                } finally {
                    Marshal.FreeHGlobal(_buffer);
                }
            });
        }

        [TestMethod]
        public void Dsm_FeederXferCountSupportsReset() {
            TestEnvironment.RequireInstalledDirectory();
            TestEnvironment.RequireInstalledVersion(new Version(2, 0, 5), "Dsm_FeederXferCountSupportsReset");

            TwainRunner.Run(session => {
                var _support = session.QuerySupport(TwCap.FeederXferCount);
                Assert.AreNotEqual(0u, _support & TwQc.Get, "FEEDERXFERCOUNT must support MSG_GET.");
                Assert.AreNotEqual(0u, _support & TwQc.Set, "FEEDERXFERCOUNT must support MSG_SET.");
                Assert.AreNotEqual(0u, _support & TwQc.Reset, "FEEDERXFERCOUNT must support MSG_RESET.");

                session.SetOneInt16(TwCap.FeederXferCount, 2);
                Assert.AreEqual((short)2, Convert.ToInt16(session.GetCapability(TwCap.FeederXferCount, TwMsg.GetCurrent).Value));
                session.ResetCapability(TwCap.FeederXferCount);
                Assert.AreEqual((short)1, Convert.ToInt16(session.GetCapability(TwCap.FeederXferCount, TwMsg.GetCurrent).Value));
            });
        }

        [TestMethod]
        public void Dsm_ReopensAfterDataSourceManagerReload() {
            TestEnvironment.RequireInstalledDirectory();
            TestEnvironment.RequireInstalledVersion(new Version(2, 0, 5), "Dsm_ReopensAfterDataSourceManagerReload");

            TwainRunner.Run(session => {
                var _parent = session.ParentHandle;
                session.Dispose();

                using(var _second = new TwainSession(_parent)) {
                    Assert.AreEqual(TestEnvironment.ProductName, _second.DataSourceIdentity.ProductName);
                    _second.AssertEnabled();
                    Assert.AreEqual(TwRc.Success, _second.Disable(), "MSG_DISABLEDS after a DSM reload");
                }
            });
        }

        [TestMethod]
        public void Dsm_SupportedDatsUsesUInt32ItemType() {
            TestEnvironment.RequireInstalledDirectory();
            TestEnvironment.RequireInstalledVersion(new Version(2, 0, 5), "Dsm_SupportedDatsUsesUInt32ItemType");

            TwainRunner.Run(session => {
                var _container = session.GetCapability(TwCap.SupportedDats);

                Assert.AreEqual(TwConType.Array, _container.ContainerType);
                Assert.AreEqual(TwType.UInt32, _container.ItemType, "CAP_SUPPORTEDDATS must be an array of TW_UINT32.");
            });
        }

        [TestMethod]
        public void Dsm_XferCountDefaultAndResetAreMinusOne() {
            TestEnvironment.RequireInstalledDirectory();
            TestEnvironment.RequireInstalledVersion(new Version(2, 0, 5), "Dsm_XferCountDefaultAndResetAreMinusOne");

            TwainRunner.Run(session => {
                Assert.AreEqual(
                    (short)-1,
                    Convert.ToInt16(session.GetCapability(TwCap.XferCount, TwMsg.GetCurrent).Value),
                    "CAP_XFERCOUNT must default to -1 after OPENDS.");

                session.ResetCapability(TwCap.XferCount);
                Assert.AreEqual(
                    (short)-1,
                    Convert.ToInt16(session.GetCapability(TwCap.XferCount, TwMsg.GetCurrent).Value),
                    "CAP_XFERCOUNT must reset to -1.");
            });
        }

        [TestMethod]
        public void Dsm_EnableDsUIOnlyAllowsDisableAndRejectsLayoutChanges() {
            TestEnvironment.RequireInstalledDirectory();
            TestEnvironment.RequireInstalledVersion(new Version(2, 0, 5), "Dsm_EnableDsUIOnlyAllowsDisableAndRejectsLayoutChanges");

            TwainRunner.Run(session => {
                Assert.AreEqual(TwRc.Success, session.EnableUIOnly(), "MSG_ENABLEDSUIONLY");
                Assert.IsTrue(session.IsEnabled, "MSG_ENABLEDSUIONLY must enter the enabled state.");

                var _rc = session.SetImageLayout(new RectangleF(0f, 0f, 1f, 1f));
                Assert.AreEqual(TwRc.Failure, _rc, "DAT_IMAGELAYOUT/MSG_SET must fail while the Source is enabled.");
                Assert.AreEqual(TwCc.SeqError, session.GetCondition(), "DAT_IMAGELAYOUT/MSG_SET must report TWCC_SEQERROR.");

                Assert.AreEqual(TwRc.Success, session.Disable(), "MSG_DISABLEDS");
                Assert.IsFalse(session.IsEnabled);
            });
        }

        [TestMethod]
        public void Dsm_FeederCanBeEnabledAgainAfterASeries() {
            TestEnvironment.RequireInstalledDirectory();
            TestEnvironment.RequireInstalledVersion(new Version(2, 0, 5), "Dsm_FeederCanBeEnabledAgainAfterASeries");
            TestEnvironment.EnsureScreenCaptureAvailable();

            TwainRunner.Run(session => {
                session.SetOneBool(TwCap.FeederEnabled, true);
                session.SetOneInt16(TwCap.XferCount, 1);
                session.AssertEnabled();
                session.GetImageInfo();
                IntPtr _handle;
                Assert.AreEqual(TwRc.XferDone, session.GetNativeTransfer(out _handle));
                if(_handle != IntPtr.Zero) {
                    TwainNative.GlobalFree(_handle);
                }
                var _pending = session.EndXfer();
                Assert.AreEqual((ushort)0, _pending.Count);
                session.AssertSuccess(session.Disable(), 0, "MSG_DISABLEDS");

                session.AssertEnabled();
                Assert.AreEqual(TwRc.XferDone, session.GetNativeTransfer(out _handle));
                if(_handle != IntPtr.Zero) {
                    TwainNative.GlobalFree(_handle);
                }
                _pending = session.EndXfer();
                Assert.AreEqual((ushort)0, _pending.Count, "A new feeder session must start with a fresh capacity.");
                session.AssertSuccess(session.Disable(), 0, "MSG_DISABLEDS");
            });
        }

        [TestMethod]
        public void Dsm_RejectsUnknownCapability() {
            TestEnvironment.RequireInstalledDirectory();

            TwainRunner.Run(session => {
                CapabilityContainer _container;
                var _rc = session.TryGetCapability(0x7FF0, TwMsg.Get, out _container);

                Assert.AreEqual(TwRc.Failure, _rc);
                var _condition = session.GetCondition();
                Assert.IsTrue(
                    _condition == TwCc.BadCap ||
                    _condition == TwCc.CapUnsupported,
                    "Unexpected condition for an unknown capability: TWCC=" + _condition);
            });
        }
    }
}

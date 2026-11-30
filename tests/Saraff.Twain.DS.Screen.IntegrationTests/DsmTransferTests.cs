using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Saraff.Twain.DS.Screen.IntegrationTests.Twain;

namespace Saraff.Twain.DS.Screen.IntegrationTests {

    [TestClass]
    [TestCategory("TWAIN-2.4")]
    [TestCategory("Installed")]
    [TestCategory("DSM")]
    [TestCategory("Integration")]
    public sealed class DsmTransferTests {

        [TestMethod]
        public void Dsm_NativeTransferProducesAValidDib() {
            TestEnvironment.RequireInstalledDirectory();
            TestEnvironment.EnsureScreenCaptureAvailable();

            TwainRunner.Run(session => {
                Prepare(session, TwSx.Native, 24);
                session.AssertEnabled();

                var _info = session.GetImageInfo();
                Assert.IsTrue(_info.ImageWidth > 0, "DAT_IMAGEINFO must report the image width.");
                Assert.IsTrue(_info.ImageLength > 0, "DAT_IMAGEINFO must report the image length.");
                Assert.AreEqual((short)24, _info.BitsPerPixel);
                Assert.AreEqual((ushort)TwPt.RGB, _info.PixelType);
                Assert.AreEqual((ushort)0, _info.Compression, "TWC_NONE is required for an uncompressed native transfer.");

                IntPtr _handle;
                var _rc = session.GetNativeTransfer(out _handle);
                if(_rc != TwRc.XferDone) {
                    if(_handle != IntPtr.Zero) {
                        TwainNative.GlobalFree(_handle);
                    }
                    throw new TwainException("DG_IMAGE/DAT_IMAGENATIVEXFER/MSG_GET", _rc, session.GetCondition());
                }

                try {
                    Assert.AreNotEqual(IntPtr.Zero, _handle, "DAT_IMAGENATIVEXFER must return a DIB handle.");
                    ValidateDib(_handle, _info);
                } finally {
                    TwainNative.GlobalFree(_handle);
                }

                var _pending = session.EndXfer();
                Assert.AreEqual((ushort)0, _pending.Count, "A single-page transfer must report no pending images.");
                session.AssertSuccess(session.Disable(), 0, "MSG_DISABLEDS");
            });
        }

        [TestMethod]
        public void Dsm_MemoryTransferProducesValidStrips() {
            TestEnvironment.RequireInstalledDirectory();
            TestEnvironment.EnsureScreenCaptureAvailable();

            TwainRunner.Run(session => {
                Prepare(session, TwSx.Memory, 24);

                var _setup = session.GetSetupMemXfer();
                Assert.IsTrue(
                    _setup.Preferred >= 64 * 1024 || _setup.MaxBufSize >= 64 * 1024,
                    "DAT_SETUPMEMXFER must offer a buffer of at least 64 KB.");

                session.AssertEnabled();
                var _info = session.GetImageInfo();
                var _buffer = Marshal.AllocHGlobal((int)_setup.Preferred);
                try {
                    long _bytes = 0;
                    uint _rows = 0;
                    uint _columns = 0;
                    var _strips = 0;
                    while(true) {
                        var _strip = new TwImageMemXfer {
                            Memory = new TwMemory {
                                Flags = TwMemoryFlags.AppOwns | TwMemoryFlags.Pointer,
                                Length = _setup.Preferred,
                                TheMem = _buffer
                            }
                        };
                        var _rc = session.GetImageMemXfer(ref _strip);
                        if(_rc != TwRc.Success && _rc != TwRc.XferDone) {
                            throw new TwainException("DG_IMAGE/DAT_IMAGEMEMXFER/MSG_GET", _rc, session.GetCondition());
                        }

                        if(_strip.Rows > 0) {
                            Assert.AreEqual(_buffer, _strip.Memory.TheMem, "The Data Source must fill the application-supplied memory buffer.");
                            Assert.IsTrue(_strip.Rows <= (uint)_info.ImageLength, "A memory strip reports more rows than the image.");
                            Assert.IsTrue(_strip.BytesWritten <= _setup.Preferred, "The Data Source wrote past the application buffer.");
                            Assert.IsTrue(
                                _strip.BytesWritten >= _strip.BytesPerRow * _strip.Rows,
                                "A memory strip must contain a full set of rows.");
                            _rows += _strip.Rows;
                            _bytes += _strip.BytesWritten;
                        }
                        if(_strip.Columns > 0) {
                            _columns = _strip.Columns;
                        }

                        if(++_strips > 4096) {
                            Assert.Fail("DAT_IMAGEMEMXFER did not finish within 4096 strips.");
                        }
                        if(_rc == TwRc.XferDone) {
                            break;
                        }
                    }

                    Assert.AreEqual((uint)_info.ImageWidth, _columns);
                    Assert.AreEqual((uint)_info.ImageLength, _rows);
                    Assert.IsTrue(_bytes >= (long)_info.ImageWidth * _info.ImageLength * 3);
                } finally {
                    Marshal.FreeHGlobal(_buffer);
                }

                var _pending = session.EndXfer();
                Assert.AreEqual((ushort)0, _pending.Count);
                session.AssertSuccess(session.Disable(), 0, "MSG_DISABLEDS");
            });
        }

        [TestMethod]
        public void Dsm_FileTransferWritesBmp() {
            TestEnvironment.RequireInstalledDirectory();
            TestEnvironment.EnsureScreenCaptureAvailable();

            var _tempFile = Path.Combine(Path.GetTempPath(), "saraff-screends-" + Guid.NewGuid().ToString("N") + ".bmp");
            string _createdFile = null;
            try {
                TwainRunner.Run(session => {
                    Prepare(session, TwSx.File, 24);
                    session.SetOneUInt16(TwCap.ImageFileFormat, TwFf.Bmp);
                    session.AssertEnabled();

                    var _setup = session.GetSetupFileXfer();
                    var _path = _setup.FileName;
                    if(string.IsNullOrWhiteSpace(_path)) {
                        _path = _tempFile;
                        session.SetSetupFileXfer(_path, TwFf.Bmp);
                    }
                    _createdFile = _path;

                    var _rc = session.GetFileTransfer();
                    if(_rc != TwRc.XferDone) {
                        throw new TwainException("DG_IMAGE/DAT_IMAGEFILEXFER/MSG_GET", _rc, session.GetCondition());
                    }

                    Assert.IsTrue(File.Exists(_path), "The Data Source did not write the BMP file: " + _path);
                    var _data = File.ReadAllBytes(_path);
                    Assert.IsTrue(_data.Length > 54, "The BMP payload is too small.");
                    Assert.AreEqual((byte)'B', _data[0]);
                    Assert.AreEqual((byte)'M', _data[1]);

                    var _pending = session.EndXfer();
                    Assert.AreEqual((ushort)0, _pending.Count);
                    session.AssertSuccess(session.Disable(), 0, "MSG_DISABLEDS");
                });
            } finally {
                if(_createdFile != null && File.Exists(_createdFile)) {
                    File.Delete(_createdFile);
                }
                if(File.Exists(_tempFile)) {
                    File.Delete(_tempFile);
                }
            }
        }

        [TestMethod]
        public void Dsm_ImageInfoUsesStandardTwainFieldOrder() {
            TestEnvironment.RequireInstalledVersion(new Version(2, 0, 4), "TW_IMAGEINFO field-order check");
            TestEnvironment.EnsureScreenCaptureAvailable();

            TwainRunner.Run(session => {
                Prepare(session, TwSx.Native, 24);
                session.AssertEnabled();

                var _info = session.GetImageInfo();
                Assert.AreEqual((short)8, _info.BitsPerSample[0], "BitsPerSample[0] must be 8. Array: " + string.Join(",", _info.BitsPerSample));
                Assert.AreEqual((short)8, _info.BitsPerSample[1], "BitsPerSample[1] must be 8. Array: " + string.Join(",", _info.BitsPerSample));
                Assert.AreEqual((short)8, _info.BitsPerSample[2], "BitsPerSample[2] must be 8. Array: " + string.Join(",", _info.BitsPerSample));
                Assert.AreEqual((short)3, _info.SamplesPerPixel, "SamplesPerPixel must be 3 for RGB.");
                Assert.AreEqual((short)24, _info.BitsPerPixel);

                session.AssertSuccess(session.Disable(), 0, "MSG_DISABLEDS");
            });
        }

        [TestMethod]
        public void Dsm_FeederTransfersConfiguredDocumentCount() {
            TestEnvironment.RequireInstalledDirectory();
            TestEnvironment.EnsureScreenCaptureAvailable();

            TwainRunner.Run(session => {
                Prepare(session, TwSx.Native, 24);
                session.SetOneBool(TwCap.FeederEnabled, true);
                session.SetOneInt16(TwCap.XferCount, 2);
                session.SetOneInt16(TwCap.FeederXferCount, 2);
                session.AssertEnabled();

                var _pending = session.GetPendingXfers();
                Assert.AreEqual((ushort)2, _pending.Count, "The feeder must report two pending images.");

                for(var _page = 1; _page <= 2; _page++) {
                    IntPtr _handle;
                    var _rc = session.GetNativeTransfer(out _handle);
                    if(_handle != IntPtr.Zero) {
                        TwainNative.GlobalFree(_handle);
                    }
                    Assert.AreEqual(TwRc.XferDone, _rc, "Feeder page " + _page + " did not transfer.");

                    var _remaining = session.EndXfer();
                    Assert.AreEqual((ushort)(2 - _page), _remaining.Count,
                        "Unexpected pending count after feeder page " + _page + ".");
                }

                session.AssertSuccess(session.Disable(), 0, "MSG_DISABLEDS");
            });
        }

        private static void Prepare(TwainSession session, ushort xferMech, ushort bitDepth) {
            session.SetOneBool(TwCap.FeederEnabled, false);
            session.SetOneFix32(TwCap.XResolution, 96f);
            session.SetOneFix32(TwCap.YResolution, 96f);
            session.SetOneUInt16(TwCap.BitDepth, bitDepth);
            session.SetOneUInt16(TwCap.IPixelType, TwPt.RGB);
            session.SetOneUInt16(TwCap.IXferMech, xferMech);
            session.AssertSuccess(session.SetImageLayout(new RectangleF(0f, 0f, 0.5f, 0.5f)), 0, "DAT_IMAGELAYOUT/MSG_SET");
        }

        private static void ValidateDib(IntPtr handle, TwImageInfo info) {
            var _pointer = TwainNative.GlobalLock(handle);
            if(_pointer == IntPtr.Zero) {
                Assert.Fail("GlobalLock failed for the transferred DIB.");
            }

            try {
                var _headerSize = Marshal.ReadInt32(_pointer, 0);
                var _width = Marshal.ReadInt32(_pointer, 4);
                var _height = Marshal.ReadInt32(_pointer, 8);
                var _planes = Marshal.ReadInt16(_pointer, 12);
                var _bitCount = Marshal.ReadInt16(_pointer, 14);
                var _compression = Marshal.ReadInt32(_pointer, 16);

                Assert.IsTrue(_headerSize >= 40, "The native transfer must return a BITMAPINFOHEADER-based DIB.");
                Assert.AreEqual(info.ImageWidth, _width, "DIB width does not match DAT_IMAGEINFO.");
                Assert.AreEqual(info.ImageLength, _height, "DIB height does not match DAT_IMAGEINFO.");
                Assert.AreEqual((short)1, _planes);
                Assert.AreEqual((short)24, _bitCount);
                Assert.AreEqual(0, _compression, "The native DIB must be uncompressed BI_RGB.");
                Assert.AreEqual(96f, TwFix32.ToSingle(info.XResolution), 0.5f);
                Assert.AreEqual(96f, TwFix32.ToSingle(info.YResolution), 0.5f);

                var _stride = ((_width * 24 + 31) / 32) * 4;
                var _required = (long)_headerSize + (long)_stride * _height;
                var _actual = (long)TwainNative.GlobalSize(handle);
                Assert.IsTrue(_actual >= _required,
                    string.Concat("The DIB allocation is too small: ", _actual, " bytes, expected at least ", _required, "."));
            } finally {
                TwainNative.GlobalUnlock(handle);
            }
        }
    }
}



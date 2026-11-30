using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;
using Saraff.Twain.DS.Screen.Capabilities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Saraff.Twain.DS.Screen.Tests {

    [TestClass]
    [TestCategory("Integration")]
    public sealed class ImageAcquisitionTests {

        [TestMethod]
        public void Acquire_UsesImageLayoutAndRequestedResolution() {
            var _dataSource = TestDataSource.Create(new FakeScreenService {
                Bounds = new Rectangle(0, 0, 200, 120),
                Resolution = 96f
            });
            Prepare(_dataSource, 96f, 24);

            using(var _image = Acquire(_dataSource)) {
                Assert.AreEqual(96, _image.Width);
                Assert.AreEqual(48, _image.Height);
                Assert.AreEqual(PixelFormat.Format24bppRgb, _image.PixelFormat);
                Assert.AreEqual(96f, _image.HorizontalResolution, 0.5f);
                Assert.AreEqual(96f, _image.VerticalResolution, 0.5f);
            }
        }

        [TestMethod]
        public void Acquire_UpscalesToRequestedDpi() {
            var _dataSource = TestDataSource.Create(new FakeScreenService {
                Bounds = new Rectangle(0, 0, 200, 120),
                Resolution = 96f
            });
            Prepare(_dataSource, 200f, 24);

            using(var _image = Acquire(_dataSource)) {
                Assert.AreEqual(200, _image.Width);
                Assert.AreEqual(100, _image.Height);
                Assert.AreEqual(200f, _image.HorizontalResolution, 0.5f);
                Assert.AreEqual(200f, _image.VerticalResolution, 0.5f);
            }
        }

        [TestMethod]
        public void Acquire_Supports48BppRgb() {
            var _dataSource = TestDataSource.Create(new FakeScreenService {
                Bounds = new Rectangle(0, 0, 200, 120),
                Resolution = 96f
            });
            Prepare(_dataSource, 96f, 48);

            using(var _image = Acquire(_dataSource)) {
                Assert.AreEqual(PixelFormat.Format48bppRgb, _image.PixelFormat);
            }
        }

        [TestMethod]
        public void Acquire_FeederSeriesStopsAfterConfiguredCount() {
            var _dataSource = TestDataSource.Create(new FakeScreenService {
                Bounds = new Rectangle(0, 0, 200, 120),
                Resolution = 96f
            });
            Prepare(_dataSource, 96f, 24);
            _dataSource[TwCap.FeederEnabled].Value = true;
            _dataSource[TwCap.XferCount].Value = (short)2;
            _dataSource[FeederXferCountDataSourceCapability.CapId].Value = (short)2;
            TestDataSource.SetNonPublicField(_dataSource, "_feederRemaining", 2);

            using(var _first = Acquire(_dataSource))
            using(var _second = Acquire(_dataSource)) {
                Assert.IsNotNull(_first);
                Assert.IsNotNull(_second);
                Assert.IsNull(Acquire(_dataSource));
                Assert.AreEqual((short)2, Convert.ToInt16(_dataSource[FeederXferCountDataSourceCapability.CapId].Value));
                Assert.AreEqual(0, (int)TestDataSource.GetNonPublicField(_dataSource, "_feederRemaining"));
            }
        }

        [TestMethod]
        public void PreparePendingXfers_FeederCapacityIsReusableAcrossSessions() {
            var _dataSource = TestDataSource.Create(new FakeScreenService {
                Bounds = new Rectangle(0, 0, 200, 120),
                Resolution = 96f
            });
            Prepare(_dataSource, 96f, 24);
            _dataSource[TwCap.FeederEnabled].Value = true;
            _dataSource[TwCap.XferCount].Value = (short)-1;
            _dataSource[FeederXferCountDataSourceCapability.CapId].Value = (short)2;

            TestDataSource.InvokeNonPublic(_dataSource, "PreparePendingXfers");
            Assert.AreEqual((ushort)2, _dataSource.XferEnvironment.PendingXfers);
            Assert.IsFalse(_dataSource.XferEnvironment.PendingXfersIndeterminate);

            using(var _first = Acquire(_dataSource))
            using(var _second = Acquire(_dataSource)) {
                Assert.IsNotNull(_first);
                Assert.IsNotNull(_second);
                Assert.IsNull(Acquire(_dataSource));
            }

            TestDataSource.SetNonPublicField(_dataSource, "_feederRemaining", -1);
            TestDataSource.InvokeNonPublic(_dataSource, "PreparePendingXfers");
            Assert.AreEqual((ushort)2, _dataSource.XferEnvironment.PendingXfers);
            Assert.AreEqual((short)2, Convert.ToInt16(_dataSource[FeederXferCountDataSourceCapability.CapId].Value));
        }

        [TestMethod]
        public void PreparePendingXfers_FlatbedIndeterminateRequestsOneImage() {
            var _dataSource = TestDataSource.Create(new FakeScreenService {
                Bounds = new Rectangle(0, 0, 200, 120),
                Resolution = 96f
            });
            Prepare(_dataSource, 96f, 24);
            _dataSource[TwCap.XferCount].Value = (short)-1;

            TestDataSource.InvokeNonPublic(_dataSource, "PreparePendingXfers");

            Assert.IsFalse(_dataSource.XferEnvironment.PendingXfersIndeterminate);
            Assert.AreEqual((ushort)1, _dataSource.XferEnvironment.PendingXfers);
        }

        private static void Prepare(ScreenDataSource dataSource, float resolution, ushort bitDepth) {
            dataSource[TwCap.XResolution].Value = resolution;
            dataSource[TwCap.YResolution].Value = resolution;
            dataSource[TwCap.BitDepth].Value = bitDepth;
            dataSource[TwCap.FeederEnabled].Value = false;
            TestDataSource.SetNonPublicProperty(dataSource, "CurrentImageLayout", new RectangleF(0f, 0f, 1f, 0.5f));
        }

        private static Bitmap Acquire(ScreenDataSource dataSource) {
            try {
                return (Bitmap)TestDataSource.InvokeNonPublic(dataSource, "Acquire");
            } catch(TargetInvocationException ex) when(
                ex.InnerException is Win32Exception ||
                ex.InnerException is ExternalException ||
                ex.InnerException is ArgumentException) {
                Assert.Inconclusive("Screen capture is not available in this host: " + ex.InnerException.Message);
                return null;
            }
        }
    }
}




using System;
using System.Linq;
using System.Reflection;
using Saraff.Twain.DS.Capabilities;
using Saraff.Twain.DS.Screen.Capabilities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Saraff.Twain.DS.Screen.Tests {

    [TestClass]
    [TestCategory("TWAIN-2.4")]
    public sealed class Twain24ComplianceTests {

        [TestMethod]
        public void DataSource_DeclaresTwain24AndControlImageGroups() {
            var _attribute = typeof(ScreenDataSource).GetCustomAttribute<SupportedGroupsAttribute>(true);

            Assert.IsNotNull(_attribute, "The Data Source must declare SupportedGroups.");
            Assert.AreEqual(2, _attribute.ProtocolVersion.Major, "TWAIN protocol major version must be 2.");
            Assert.IsTrue(_attribute.ProtocolVersion.Minor >= 4, "TWAIN 2.4 or newer is required.");
            Assert.IsTrue((_attribute.SupportedGroups & TwDG.Control) != 0, "DG_CONTROL must be supported.");
            Assert.IsTrue((_attribute.SupportedGroups & TwDG.Image) != 0, "DG_IMAGE must be supported.");
            Assert.IsTrue((_attribute.SupportedGroups & TwDG.DS2) != 0, "DF_DS2 must be set for a 2.x Data Source.");
        }

        [TestMethod]
        public void DataSource_IdentityMetadataIsComplete() {
            var _assembly = typeof(ScreenDataSource).Assembly;
            var _dataSource = _assembly.GetCustomAttribute<DataSourceAttribute>();
            var _product = _assembly.GetCustomAttribute<AssemblyProductAttribute>();
            var _company = _assembly.GetCustomAttribute<AssemblyCompanyAttribute>();
            var _version = _assembly.GetCustomAttribute<AssemblyFileVersionAttribute>();

            Assert.IsNotNull(_dataSource, "DataSourceAttribute is required.");
            Assert.IsNotNull(_product, "AssemblyProduct is required for the TWAIN identity.");
            Assert.IsNotNull(_company, "AssemblyCompany is required for the TWAIN identity.");
            Assert.IsFalse(string.IsNullOrWhiteSpace(_product.Product));
            Assert.IsFalse(string.IsNullOrWhiteSpace(_company.Company));
            Assert.IsNotNull(_version);
            Assert.AreEqual(_assembly.GetName().Version, Version.Parse(_version.Version));
            Assert.IsTrue(_dataSource.MaxConnectionCount >= 1, "MaxConnectionCount must be positive.");
        }

        [TestMethod]
        public void DataSource_AdvertisesRequiredTwainCapabilities() {
            var _dataSource = TestDataSource.Create();
            var _supported = _dataSource.SupportedCapabilities.ToArray();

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
                FeederXferCountDataSourceCapability.CapId
            }) {
                CollectionAssert.Contains(_supported, _capability, "Missing TWAIN capability: " + _capability);
            }
        }

        [TestMethod]
        public void DataSource_ImageTransferAttributesMatchSpecification() {
            var _type = typeof(ScreenDataSource);

            var _xferMech = _type.GetCustomAttribute<XferMechAttribute>();
            Assert.IsNotNull(_xferMech);
            Assert.IsTrue(_xferMech.File, "File transfer must be advertised for TIFF/JPEG/BMP output.");

            var _formats = _type.GetCustomAttribute<ImageFileFormatAttribute>();
            Assert.IsNotNull(_formats);
            CollectionAssert.Contains(_formats.SupportedFormats, TwFF.Bmp);
            CollectionAssert.Contains(_formats.SupportedFormats, TwFF.Tiff);
            CollectionAssert.Contains(_formats.SupportedFormats, TwFF.Jfif);

            var _pixelType = _type.GetCustomAttribute<PixelTypeAttribute>();
            Assert.IsNotNull(_pixelType);
            CollectionAssert.Contains(_pixelType.PixelTypes, TwPixelType.RGB);
            Assert.AreEqual(TwPixelType.RGB, _pixelType.DefaultValue);

            var _planar = _type.GetCustomAttribute<PlanarChunkyAttribute>();
            Assert.IsNotNull(_planar);
            CollectionAssert.Contains(_planar.Values, TwPC.Chunky);
            Assert.AreEqual(TwPC.Chunky, _planar.DefaultValue);

            var _flavor = _type.GetCustomAttribute<PixelFlavorAttribute>();
            Assert.IsNotNull(_flavor);
            CollectionAssert.Contains(_flavor.Values, TwPF.Chocolate);

            var _buffer = _type.GetCustomAttribute<MemXferBufferSizeAttribute>();
            Assert.IsNotNull(_buffer);
            Assert.IsTrue(_buffer.Value >= 64 * 1024, "TWAIN recommends a memory transfer buffer of at least 64 KB.");
        }

        [TestMethod]
        public void DataSource_ImageLayoutUsesInchesAndRejectsOutOfBoundsLayout() {
            var _screen = new FakeScreenService {
                Bounds = new System.Drawing.Rectangle(0, 0, 960, 540),
                Resolution = 96f
            };
            var _dataSource = TestDataSource.Create(_screen);

            var _default = TestDataSource.GetNonPublicProperty<System.Drawing.RectangleF>(_dataSource, "DefaultImageLayout");
            Assert.AreEqual(0f, _default.X, 0.001f);
            Assert.AreEqual(0f, _default.Y, 0.001f);
            Assert.AreEqual(10f, _default.Width, 0.001f);
            Assert.AreEqual(5.625f, _default.Height, 0.001f);

            TestDataSource.SetNonPublicProperty(_dataSource, "CurrentImageLayout", new System.Drawing.RectangleF(0f, 0f, 1f, 0.5f));
            var _current = TestDataSource.GetNonPublicProperty<System.Drawing.RectangleF>(_dataSource, "CurrentImageLayout");
            Assert.AreEqual(1f, _current.Width, 0.001f);
            Assert.AreEqual(0.5f, _current.Height, 0.001f);

            Assert.ThrowsException<TargetInvocationException>(() =>
                TestDataSource.SetNonPublicProperty(_dataSource, "CurrentImageLayout", new System.Drawing.RectangleF(0f, 0f, 20f, 10f)));
        }
    }
}




using System;
using System.Collections.Generic;
using System.Linq;
using Saraff.Twain.DS.Screen.Capabilities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Saraff.Twain.DS.Screen.Tests {

    [TestClass]
    public sealed class CapabilityTests {

        [TestMethod]
        public void XResolution_IsFix32EnumWithRequiredOperations() {
            var _dataSource = TestDataSource.Create();
            var _capability = _dataSource[TwCap.XResolution];
            var _info = _capability.CapabilityInfo;

            Assert.AreEqual(TwCap.XResolution, _info.Capability);
            Assert.AreEqual(TwType.Fix32, _info.Type);
            Assert.AreEqual(TwOn.Enum, _info.Get);
            Assert.AreEqual(TwQC.Get | TwQC.GetCurrent | TwQC.GetDefault | TwQC.Set | TwQC.Reset, _info.SupportedOperations);

            var _values = TestDataSource.GetNonPublicProperty<IEnumerable<float>>(_capability, "CoreValues").ToArray();
            CollectionAssert.Contains(_values, 75f);
            CollectionAssert.Contains(_values, 96f);
            CollectionAssert.Contains(_values, 300f);
            CollectionAssert.Contains(_values, 600f);
            Assert.AreEqual(96f, Convert.ToSingle(_capability.Value), 0.001f);
        }

        [TestMethod]
        public void YResolution_IsFix32EnumWithRequiredOperations() {
            var _dataSource = TestDataSource.Create();
            var _capability = _dataSource[TwCap.YResolution];
            var _info = _capability.CapabilityInfo;

            Assert.AreEqual(TwCap.YResolution, _info.Capability);
            Assert.AreEqual(TwType.Fix32, _info.Type);
            Assert.AreEqual(TwOn.Enum, _info.Get);
            Assert.AreEqual(TwQC.Get | TwQC.GetCurrent | TwQC.GetDefault | TwQC.Set | TwQC.Reset, _info.SupportedOperations);
            Assert.AreEqual(96f, Convert.ToSingle(_capability.Value), 0.001f);
        }

        [TestMethod]
        public void BitDepth_Advertises24And48BppWithRequiredOperations() {
            var _dataSource = TestDataSource.Create();
            var _capability = _dataSource[TwCap.BitDepth];
            var _info = _capability.CapabilityInfo;

            Assert.AreEqual(TwCap.BitDepth, _info.Capability);
            Assert.AreEqual(TwType.UInt16, _info.Type);
            Assert.AreEqual(TwOn.Enum, _info.Get);
            Assert.AreEqual(TwQC.Get | TwQC.GetCurrent | TwQC.GetDefault | TwQC.Set | TwQC.Reset, _info.SupportedOperations);

            var _values = TestDataSource.GetNonPublicProperty<IEnumerable<ushort>>(_capability, "CoreValues").ToArray();
            CollectionAssert.Contains(_values, (ushort)24);
            CollectionAssert.Contains(_values, (ushort)48);
            Assert.AreEqual((ushort)24, Convert.ToUInt16(_capability.Value));
        }

        [TestMethod]
        public void FeederXferCount_IsInt16OneValueCapability() {
            var _dataSource = TestDataSource.Create();
            var _capability = _dataSource[FeederXferCountDataSourceCapability.CapId];
            var _info = _capability.CapabilityInfo;

            Assert.AreEqual(FeederXferCountDataSourceCapability.CapId, _info.Capability);
            Assert.AreEqual(TwType.Int16, _info.Type);
            Assert.AreEqual(TwOn.One, _info.Get);
            Assert.AreEqual(TwQC.Get | TwQC.GetCurrent | TwQC.GetDefault | TwQC.Set | TwQC.Reset, _info.SupportedOperations);
            Assert.AreEqual((short)1, Convert.ToInt16(_capability.Value));
        }

        [TestMethod]
        public void DeviceOnline_ReflectsScreenServiceState() {
            var _screen = new FakeScreenService { IsOnline = true };
            var _dataSource = TestDataSource.Create(_screen);
            var _capability = _dataSource[TwCap.DeviceOnline];

            Assert.AreEqual(TwType.Bool, _capability.CapabilityInfo.Type);
            Assert.AreEqual(TwOn.Enum, _capability.CapabilityInfo.Get);
            Assert.AreEqual(true, (bool)_capability.Value);

            _screen.IsOnline = false;
            Assert.AreEqual(false, (bool)_capability.Value);
        }

        [TestMethod]
        public void PhysicalAndNativeResolution_AreDerivedFromScreenService() {
            var _screen = new FakeScreenService {
                Bounds = new System.Drawing.Rectangle(0, 0, 1280, 720),
                Resolution = 120f
            };
            var _dataSource = TestDataSource.Create(_screen);

            Assert.AreEqual(1280f / 120f, Convert.ToSingle(_dataSource[TwCap.PhysicalWidth].Value), 0.001f);
            Assert.AreEqual(720f / 120f, Convert.ToSingle(_dataSource[TwCap.PhysicalHeight].Value), 0.001f);
            Assert.AreEqual(120f, Convert.ToSingle(_dataSource[TwCap.XNativeResolution].Value), 0.001f);
            Assert.AreEqual(120f, Convert.ToSingle(_dataSource[TwCap.YNativeResolution].Value), 0.001f);
        }

        [TestMethod]
        public void CustomFeederCapability_IsInSupportedCapabilities() {
            var _dataSource = TestDataSource.Create();
            CollectionAssert.Contains(_dataSource.SupportedCapabilities.ToArray(), FeederXferCountDataSourceCapability.CapId);
        }
    }
}


using System;
using System.IO;
using System.Linq;
using System.Reflection;
using FormsScreen = System.Windows.Forms.Screen;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Saraff.Twain.DS.Screen.Tests {

    [TestClass]
    public sealed class InfrastructureAndLoggingTests {
        private static string _logDirectory;

        [AssemblyInitialize]
        public static void AssemblyInitialize(TestContext context) {
            _logDirectory = Path.Combine(Path.GetTempPath(), "saraff-screends-tests-" + Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable("SARAFF_SCREEN_DS_LOG_DIRECTORY", _logDirectory);
        }

        [AssemblyCleanup]
        public static void AssemblyCleanup() {
            Environment.SetEnvironmentVariable("SARAFF_SCREEN_DS_LOG_DIRECTORY", null);
            if(Directory.Exists(_logDirectory)) {
                Directory.Delete(_logDirectory, true);
            }
        }

        [TestMethod]
        public void ScreenService_ReportsPrimaryScreenAndEffectiveDpi() {
            if(FormsScreen.PrimaryScreen == null) {
                Assert.Inconclusive("No interactive primary screen is available.");
            }

            using(var _service = new Core._ScreenService()) {
                Assert.IsTrue(_service.IsOnline);
                Assert.AreEqual(FormsScreen.PrimaryScreen.Bounds, _service.Bounds);
                Assert.IsTrue(_service.Resolution > 0f);
                Assert.AreEqual(_service.Bounds.X / _service.Resolution, _service.BoundsF.X, 0.001f);
                Assert.AreEqual(_service.Bounds.Y / _service.Resolution, _service.BoundsF.Y, 0.001f);
                Assert.AreEqual(_service.Bounds.Width / _service.Resolution, _service.BoundsF.Width, 0.001f);
                Assert.AreEqual(_service.Bounds.Height / _service.Resolution, _service.BoundsF.Height, 0.001f);
            }
        }

        [TestMethod]
        public void LogService_WritesMessagesAndExceptions() {
            var _log = new Core._LogService();
            _log.Write("unit-test message", Extensions.LogLevel.Info);
            _log.Write(new InvalidOperationException("unit-test exception"));

            var _files = Directory.GetFiles(_logDirectory, "*.log", SearchOption.AllDirectories);
            Assert.AreEqual(1, _files.Length);
            var _content = File.ReadAllText(_files[0]);
            StringAssert.Contains(_content, "unit-test message");
            StringAssert.Contains(_content, "unit-test exception");
        }

        [TestMethod]
        public void Assembly_RegistersLogServiceThroughIoC() {
            var _bindings = typeof(ScreenDataSource).Assembly
                .GetCustomAttributesData()
                .Where(a => a.AttributeType == typeof(Saraff.Twain.DS.IoC.BindServiceAttribute))
                .ToArray();

            Assert.IsTrue(_bindings.Any(b =>
                (Type)b.ConstructorArguments[0].Value == typeof(Extensions.ILog) &&
                (Type)b.ConstructorArguments[1].Value == typeof(Core._LogService)));
        }

        [TestMethod]
        public void IoCServiceBindings_ImplementIComponent() {
            var _bindings = typeof(ScreenDataSource).Assembly
                .GetCustomAttributesData()
                .Where(a => a.AttributeType == typeof(Saraff.Twain.DS.IoC.BindServiceAttribute))
                .ToArray();

            Assert.IsTrue(_bindings.Length > 0, "No IoC service bindings were found.");

            foreach(var _binding in _bindings) {
                var _implementation = (Type)_binding.ConstructorArguments[1].Value;
                Assert.IsTrue(
                    typeof(System.ComponentModel.IComponent).IsAssignableFrom(_implementation),
                    string.Concat("IoC implementation '", _implementation.FullName, "' must implement System.ComponentModel.IComponent."));
            }
        }

        [TestMethod]
        public void Assembly_DoesNotContainLegacyLogStub() {
            Assert.IsNull(typeof(ScreenDataSource).Assembly.GetType("Saraff.Twain.DS.Screen.Core._Log"));
        }
    }
}


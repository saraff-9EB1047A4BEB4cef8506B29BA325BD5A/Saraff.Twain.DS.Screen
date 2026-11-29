using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using FormsScreen = System.Windows.Forms.Screen;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Saraff.Twain.DS.Screen.IntegrationTests {

    internal static class TestEnvironment {
        public const string DataSourceGuid = "9D171477-A70C-4CB0-B223-4C941677D7E5";
        public const string ProductName = "Saraff Screen DS";
        public const string Manufacturer = "SARAFF SOFTWARE";

        public static bool IsRequired => Environment.GetEnvironmentVariable("SARAFF_SCREEN_DS_REQUIRE_INSTALLED") == "1";

        public static string ArchName => Environment.Is64BitProcess ? "x64" : "x86";

        public static string RepositoryRoot {
            get {
                var _directory = new DirectoryInfo(AppContext.BaseDirectory);
                while(_directory != null) {
                    if(File.Exists(Path.Combine(_directory.FullName, "Saraff.Twain.DS.Screen", "Properties", "AssemblyInfo.cs"))) {
                        return _directory.FullName;
                    }
                    _directory = _directory.Parent;
                }
                return null;
            }
        }

        public static string FindInstalledDirectory() {
            var _twainRoot = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                Environment.Is64BitProcess ? "twain_64" : "twain_32");

            foreach(var _name in new[] { DataSourceGuid + "-net8", DataSourceGuid }) {
                var _candidate = Path.Combine(_twainRoot, _name);
                if(File.Exists(Path.Combine(_candidate, "Saraff.Twain.DS.Screen.dll"))) {
                    return _candidate;
                }
            }

            return null;
        }

        public static string RequireInstalledDirectory() {
            if(!Environment.Is64BitProcess) {
                Assert.Inconclusive("The integration host must be a 64-bit process to exercise the installed x64 Data Source.");
            }

            var _directory = FindInstalledDirectory();
            if(_directory == null) {
                var _message = string.Concat(
                    "Saraff Screen DS is not installed for ", ArchName,
                    ". Install the MSI, then run the integration tests. Set SARAFF_SCREEN_DS_REQUIRE_INSTALLED=1 ",
                    "to fail instead of becoming Inconclusive.");
                if(IsRequired) {
                    Assert.Fail(_message);
                }
                Assert.Inconclusive(_message);
            }

            return _directory;
        }

        public static bool IsNet8Payload(string directory) {
            return directory != null &&
                Path.GetFileName(directory).EndsWith("-net8", StringComparison.OrdinalIgnoreCase);
        }

        public static Version GetInstalledVersion() {
            var _directory = RequireInstalledDirectory();
            var _assemblyPath = Path.Combine(_directory, "Saraff.Twain.DS.Screen.dll");
            return AssemblyName.GetAssemblyName(_assemblyPath).Version;
        }

        public static void RequireInstalledVersion(Version minimum, string testName) {
            var _version = GetInstalledVersion();
            if(_version < minimum) {
                Assert.Inconclusive(string.Concat(
                    testName, " requires Saraff Screen DS ", minimum,
                    " or newer; the installed version is ", _version,
                    ". Install the current MSI and rerun."));
            }
        }

        public static Version ReadRepositoryVersion() {
            var _root = RepositoryRoot;
            if(_root == null) {
                return null;
            }

            var _path = Path.Combine(_root, "Saraff.Twain.DS.Screen", "Properties", "AssemblyInfo.cs");
            var _match = Regex.Match(File.ReadAllText(_path), "AssemblyVersion\\(\"(\\d+\\.\\d+\\.\\d+\\.\\d+)\"\\)");
            return _match.Success ? Version.Parse(_match.Groups[1].Value) : null;
        }

        public static void EnsureScreenCaptureAvailable() {
            if(!SystemInformation.UserInteractive) {
                Assert.Inconclusive("No interactive desktop is available; screen capture cannot be verified.");
            }

            if(FormsScreen.PrimaryScreen == null) {
                Assert.Inconclusive("No primary screen is available; screen capture cannot be verified.");
            }

            try {
                using(var _bitmap = new Bitmap(1, 1)) {
                    using(var _graphics = Graphics.FromImage(_bitmap)) {
                        _graphics.CopyFromScreen(0, 0, 0, 0, new Size(1, 1));
                    }
                }
            } catch(Exception _ex) when(
                _ex is Win32Exception ||
                _ex is ExternalException ||
                _ex is ArgumentException ||
                _ex is InvalidOperationException) {
                Assert.Inconclusive("Screen capture is not available in this host: " + _ex.Message);
            }
        }
    }

    [TestClass]
    public sealed class IntegrationTestAssembly {
        private static string _logDirectory;

        [AssemblyInitialize]
        public static void AssemblyInitialize(TestContext context) {
            _logDirectory = Path.Combine(Path.GetTempPath(), "saraff-screends-integration-" + Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable("SARAFF_SCREEN_DS_LOG_DIRECTORY", _logDirectory);
            Environment.SetEnvironmentVariable("SARAFF_SCREEN_DS_LOG_LEVEL", "Info");
        }

        [AssemblyCleanup]
        public static void AssemblyCleanup() {
            var _keep = Environment.GetEnvironmentVariable("SARAFF_SCREEN_DS_KEEP_LOGS") == "1";
            Environment.SetEnvironmentVariable("SARAFF_SCREEN_DS_LOG_DIRECTORY", null);
            Environment.SetEnvironmentVariable("SARAFF_SCREEN_DS_LOG_LEVEL", null);
            if(!_keep && _logDirectory != null && Directory.Exists(_logDirectory)) {
                try {
                    Directory.Delete(_logDirectory, true);
                } catch {
                }
            }
        }

        public static string LogDirectory => _logDirectory;
    }
}


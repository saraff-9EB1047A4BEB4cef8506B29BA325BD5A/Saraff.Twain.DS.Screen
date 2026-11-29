using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Win32;

namespace Saraff.Twain.DS.Screen.IntegrationTests {

    [TestClass]
    [TestCategory("TWAIN-2.4")]
    [TestCategory("Installed")]
    public sealed class InstalledDataSourceTests {

        [TestMethod]
        public void Installed_SourceIsDiscoverableAndMatchesRepositoryVersion() {
            var _directory = TestEnvironment.RequireInstalledDirectory();
            var _assemblyPath = Path.Combine(_directory, "Saraff.Twain.DS.Screen.dll");

            StringAssert.Contains(Path.GetFileName(_directory), TestEnvironment.DataSourceGuid);
            Assert.IsTrue(File.Exists(_assemblyPath), "The installed Data Source assembly is missing: " + _assemblyPath);

            var _version = AssemblyName.GetAssemblyName(_assemblyPath).Version;
            var _expected = TestEnvironment.ReadRepositoryVersion();
            if(_expected != null) {
                Assert.AreEqual(_expected, _version,
                    "The installed Data Source version does not match AssemblyVersion in the repository.");
            }

            Assert.AreEqual(
                TestEnvironment.ArchName == "x64" ? "twain_64" : "twain_32",
                Path.GetFileName(Path.GetDirectoryName(_directory)));
            Assert.IsTrue(_version >= new Version(2, 0), "A TWAIN 2.x Data Source is required.");
        }

        [TestMethod]
        public void Installed_PayloadContainsRequiredFiles() {
            var _directory = TestEnvironment.RequireInstalledDirectory();

            foreach(var _file in new[] {
                "Saraff.Twain.DS.dll",
                "Saraff.IoC.dll",
                "Saraff.Twain.DS.BitmapSource.dll",
                "Saraff.Twain.DS.Screen.dll",
                Path.Combine("ru", "Saraff.Twain.DS.resources.dll")
            }) {
                Assert.IsTrue(File.Exists(Path.Combine(_directory, _file)), "Missing payload file: " + _file);
            }

            var _loaders = Directory.GetFiles(_directory, "*.ds");
            Assert.AreEqual(1, _loaders.Length, "The payload must contain exactly one TWAIN .ds loader.");

            if(TestEnvironment.IsNet8Payload(_directory)) {
                foreach(var _file in new[] {
                    "Ijwhost.dll",
                    "Microsoft.Bcl.AsyncInterfaces.dll",
                    "Saraff.Twain.DS.deps.json",
                    "Saraff.Twain.DSX_" + TestEnvironment.ArchName + ".deps.json",
                    "Saraff.Twain.DSX_" + TestEnvironment.ArchName + ".runtimeconfig.json"
                }) {
                    Assert.IsTrue(File.Exists(Path.Combine(_directory, _file)), "Missing .NET payload file: " + _file);
                }

                Assert.AreEqual(
                    "Saraff.Twain.DSX_" + TestEnvironment.ArchName + ".ds",
                    Path.GetFileName(_loaders[0]),
                    "Unexpected .NET TWAIN loader name.");
            } else {
                Assert.AreEqual(
                    "Saraff.Twain.DS_" + TestEnvironment.ArchName + ".ds",
                    Path.GetFileName(_loaders[0]),
                    "Unexpected .NET Framework TWAIN loader name.");
                Assert.IsTrue(File.Exists(Path.Combine(_directory, "Saraff.Twain.DS.dll.config")));
            }

            var _developmentArtifacts = Directory
                .GetFiles(_directory, "*", SearchOption.AllDirectories)
                .Where(_path => new[] { ".pdb", ".xml", ".orig" }.Contains(Path.GetExtension(_path)))
                .ToArray();
            CollectionAssert.AreEqual(
                Array.Empty<string>(),
                _developmentArtifacts,
                "Development artifacts must not be part of the installed payload.");
        }

        [TestMethod]
        public void Installed_Net8PayloadDeclaresWindowsDesktopRuntime() {
            var _directory = TestEnvironment.RequireInstalledDirectory();
            if(!TestEnvironment.IsNet8Payload(_directory)) {
                Assert.Inconclusive("The installed Data Source uses the .NET Framework payload.");
            }

            var _runtimeConfigPath = Path.Combine(
                _directory,
                "Saraff.Twain.DSX_" + TestEnvironment.ArchName + ".runtimeconfig.json");
            using(var _document = JsonDocument.Parse(File.ReadAllText(_runtimeConfigPath))) {
                var _frameworks = _document.RootElement
                    .GetProperty("runtimeOptions")
                    .GetProperty("frameworks")
                    .EnumerateArray()
                    .ToArray();

                Assert.IsTrue(
                    _frameworks.Any(_framework => _framework.GetProperty("name").GetString() == "Microsoft.NETCore.App"),
                    "The runtimeconfig must target Microsoft.NETCore.App.");
                Assert.IsTrue(
                    _frameworks.Any(_framework => _framework.GetProperty("name").GetString() == "Microsoft.WindowsDesktop.App"),
                    "The runtimeconfig must target Microsoft.WindowsDesktop.App; Saraff.Twain.DS uses Windows Forms and System.Drawing.");
            }

            var _deps = File.ReadAllText(Path.Combine(_directory, "Saraff.Twain.DSX_" + TestEnvironment.ArchName + ".deps.json"));
            StringAssert.Contains(_deps, "Saraff.Twain.DS/");
            StringAssert.Contains(_deps, "Saraff.IoC/");
        }

        [TestMethod]
        public void Installed_LoaderMatchesProcessArchitecture() {
            var _directory = TestEnvironment.RequireInstalledDirectory();
            var _loader = Directory.GetFiles(_directory, "*.ds").Single();

            using(var _stream = File.OpenRead(_loader))
            using(var _reader = new PEReader(_stream)) {
                var _headers = _reader.PEHeaders;
                var _expected = TestEnvironment.ArchName == "x64" ? Machine.Amd64 : Machine.I386;
                var _machine = _headers.CoffHeader.Machine;
                var _isIlOnly = _headers.CorHeader != null &&
                    (_headers.CorHeader.Flags & CorFlags.ILOnly) != 0;

                if(TestEnvironment.IsNet8Payload(_directory)) {
                    Assert.IsNotNull(_headers.CorHeader, "The .NET 8 loader is a mixed-mode host assembly.");
                }

                if(_isIlOnly) {
                    Assert.IsTrue(
                        _machine == Machine.I386 || _machine == _expected,
                        "An IL-only loader must be AnyCPU or match the process architecture.");
                } else {
                    Assert.AreEqual(
                        _expected,
                        _machine,
                        "A native or mixed-mode TWAIN loader must match the process architecture.");
                }
            }
        }

        [TestMethod]
        public void Installed_ManagedAssembliesAreLoadableByTheMatchingRuntime() {
            var _directory = TestEnvironment.RequireInstalledDirectory();
            foreach(var _name in new[] {
                "Saraff.Twain.DS.dll",
                "Saraff.IoC.dll",
                "Saraff.Twain.DS.BitmapSource.dll",
                "Saraff.Twain.DS.Screen.dll"
            }) {
                var _path = Path.Combine(_directory, _name);
                var _nameInfo = AssemblyName.GetAssemblyName(_path);
                Assert.IsNotNull(_nameInfo.Version, "Missing assembly version: " + _name);

                using(var _stream = File.OpenRead(_path))
                using(var _reader = new PEReader(_stream)) {
                    Assert.IsNotNull(_reader.PEHeaders.CorHeader, "Expected a managed assembly: " + _name);
                }
            }
        }

        [TestMethod]
        public void Installed_RegistryMarkerMatchesInstalledVersion() {
            var _directory = TestEnvironment.RequireInstalledDirectory();
            var _version = AssemblyName.GetAssemblyName(Path.Combine(_directory, "Saraff.Twain.DS.Screen.dll")).Version;

            using(var _key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\SARAFF\ScreenDS\" + TestEnvironment.ArchName)) {
                if(_key == null) {
                    Assert.Inconclusive("The installer registry marker is not present (the Data Source may have been deployed manually).");
                }

                Assert.AreEqual(TestEnvironment.ArchName, _key.GetValue("Arch"));
                if(TestEnvironment.IsNet8Payload(_directory)) {
                    Assert.AreEqual("1", _key.GetValue("net8")?.ToString());
                } else {
                    Assert.AreEqual("1", _key.GetValue("net48")?.ToString());
                }
                Assert.AreEqual(_version.ToString(3), _key.GetValue("Version")?.ToString(),
                    "The registry marker version does not match the installed assembly.");
            }
        }
    }
}

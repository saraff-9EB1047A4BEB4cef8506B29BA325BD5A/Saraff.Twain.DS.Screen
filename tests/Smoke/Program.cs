using System;
using System.IO;
using System.Reflection;

internal static class Program {
    private static int Main(string[] args) {
        if(args.Length < 1 || args.Length > 2) {
            Console.Error.WriteLine("Usage: Smoke <net8-payload-directory> [expected-screen-version]");
            return 1;
        }

        var payload = args[0];
        var expectedVersion = args.Length == 2 ? args[1] : null;
        var logDirectory = Path.Combine(Path.GetTempPath(), "saraff-screends-smoke-" + Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable("SARAFF_SCREEN_DS_LOG_DIRECTORY", logDirectory);

        foreach(var assemblyName in new[] {
            "Saraff.IoC.dll",
            "Saraff.Twain.DS.dll",
            "Saraff.Twain.DS.BitmapSource.dll",
            "Saraff.Twain.DS.Screen.dll"
        }) {
            var path = Path.Combine(payload, assemblyName);
            if(!File.Exists(path)) {
                Console.Error.WriteLine("Missing file: " + path);
                return 2;
            }
            Assembly.LoadFrom(path);
        }

        var screenAssembly = Assembly.LoadFrom(Path.Combine(payload, "Saraff.Twain.DS.Screen.dll"));
        if(expectedVersion != null && screenAssembly.GetName().Version.ToString() != expectedVersion) {
            Console.Error.WriteLine("Unexpected Screen assembly version: " + screenAssembly.GetName().Version + ", expected " + expectedVersion);
            return 3;
        }

        var dataSourceType = screenAssembly.GetType("Saraff.Twain.DS.Screen.ScreenDataSource", true);
        if(dataSourceType.BaseType?.FullName != "Saraff.Twain.DS.BitmapSource.BitmapDataSource") {
            Console.Error.WriteLine("Unexpected ScreenDataSource base type: " + dataSourceType.BaseType);
            return 4;
        }

        var logLevelType = Type.GetType("Saraff.Twain.DS.Extensions.LogLevel, Saraff.Twain.DS", true);
        var loggerType = screenAssembly.GetType("Saraff.Twain.DS.Screen.Core._LogService", true);
        var logger = Activator.CreateInstance(loggerType, true);
        var level = Enum.Parse(logLevelType, "Info");
        loggerType.GetMethod("Write", new[] { typeof(string), logLevelType })
            .Invoke(logger, new object[] { "smoke net8", level });
        loggerType.GetMethod("Write", new[] { typeof(Exception) })
            .Invoke(logger, new object[] { new Exception("smoke net8 exception") });

        var logs = Directory.GetFiles(logDirectory, "*.log", SearchOption.AllDirectories);
        if(logs.Length == 0 || !File.ReadAllText(logs[0]).Contains("smoke net8")) {
            Console.Error.WriteLine("Logger did not write the expected file.");
            return 5;
        }

        Console.WriteLine("Smoke OK: " + screenAssembly.FullName);
        Directory.Delete(logDirectory, true);
        return 0;
    }
}

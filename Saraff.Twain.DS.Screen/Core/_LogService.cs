using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using Saraff.Twain.DS.Extensions;
#if NET48
using System.Configuration;
#endif

namespace Saraff.Twain.DS.Screen.Core {

    /// <summary>
    /// File/trace logger registered as <see cref="ILog"/> through the Saraff.Twain.DS DI container.
    /// The logger is intentionally exception-safe: logging must never break a TWAIN session.
    /// </summary>
    internal sealed class _LogService: Component, Extensions.ILog {
        private static readonly object _Sync = new object();
        private static readonly UTF8Encoding _Encoding = new UTF8Encoding(false);
        private static readonly string _Arch = Environment.Is64BitProcess ? "x64" : "x86";
        private static readonly string _Runtime = GetRuntimeName();
        private static readonly string _ProcessId = GetProcessId();
        private static readonly string _Directory = GetLogDirectory();
        private static readonly LogLevel _MinLevel = GetMinLevel();
        private static readonly bool _FileEnabled = GetFileEnabled();

        public void Write(Exception ex) {
            if(ex == null) {
                return;
            }

            this.WriteLine(LogLevel.Error, ex.ToString());
        }

        public void Write(string message, LogLevel level = LogLevel.None) {
            this.WriteLine(level == LogLevel.None ? LogLevel.Info : level, message);
        }

        private void WriteLine(LogLevel level, string message) {
            try {
                if(level < _MinLevel) {
                    return;
                }

                var _line = string.Concat(
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"),
                    " [", level.ToString().ToUpperInvariant(), "]",
                    " [", _Runtime, "/", _Arch, "/pid:", _ProcessId, "] ",
                    message ?? string.Empty,
                    Environment.NewLine);

                Trace.Write(_line);

                if(!_FileEnabled) {
                    return;
                }

                lock(_Sync) {
                    Directory.CreateDirectory(_Directory);
                    File.AppendAllText(GetLogFile(), _line, _Encoding);
                }
            } catch {
                // A logger must never throw into the TWAIN data source.
            }
        }

        private static string GetLogFile() {
            return Path.Combine(_Directory, string.Concat("screen-ds-", _Arch, "-", _ProcessId, "-", DateTime.Now.ToString("yyyyMMdd"), ".log"));
        }

        private static string GetLogDirectory() {
            var _configured = GetSetting("LogDirectory", "SARAFF_SCREEN_DS_LOG_DIRECTORY");
            if(!string.IsNullOrWhiteSpace(_configured)) {
                return _configured;
            }

            try {
                var _local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if(!string.IsNullOrWhiteSpace(_local)) {
                    return Path.Combine(_local, "Saraff", "ScreenDS", "logs");
                }
            } catch {
            }

            return Path.Combine(Path.GetTempPath(), "Saraff", "ScreenDS", "logs");
        }

        private static LogLevel GetMinLevel() {
            var _value = GetSetting("LogLevel", "SARAFF_SCREEN_DS_LOG_LEVEL");
            if(Enum.TryParse(_value, true, out LogLevel _level)) {
                return _level;
            }

            return LogLevel.Info;
        }

        private static bool GetFileEnabled() {
            var _value = GetSetting("LogToFile", "SARAFF_SCREEN_DS_LOG_TO_FILE");
            if(bool.TryParse(_value, out bool _enabled)) {
                return _enabled;
            }

            return true;
        }

        private static string GetSetting(string appSettingsKey, string environmentVariable) {
            try {
                var _value = Environment.GetEnvironmentVariable(environmentVariable);
                if(!string.IsNullOrWhiteSpace(_value)) {
                    return _value;
                }
            } catch {
            }

#if NET48
            try {
                var _value = ConfigurationManager.AppSettings[appSettingsKey];
                if(!string.IsNullOrWhiteSpace(_value)) {
                    return _value;
                }
            } catch {
            }
#endif

            return null;
        }

        private static string GetRuntimeName() {
#if NET8_0_OR_GREATER
            return "net8";
#else
            return "net48";
#endif
        }

        private static string GetProcessId() {
            try {
                return Process.GetCurrentProcess().Id.ToString();
            } catch {
                return "0";
            }
        }
    }
}

using System;
using System.Drawing;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Forms;

namespace Saraff.Twain.DS.Screen.IntegrationTests.Twain {

    /// <summary>
    /// Runs a TWAIN session on a dedicated STA thread that owns a hidden window
    /// and an application message loop, which is what the DSM and the Data Source
    /// UI require.
    /// </summary>
    internal static class TwainRunner {
        public static void Run(Action<TwainSession> action, TimeSpan? timeout = null, ushort protocolMinor = 3) {
            Exception _error = null;
            var _thread = new Thread(() => {
                using(var _form = new Form {
                    Text = string.Empty,
                    ShowInTaskbar = false,
                    FormBorderStyle = FormBorderStyle.None,
                    StartPosition = FormStartPosition.Manual,
                    Location = new Point(-32000, -32000),
                    ClientSize = new Size(1, 1)
                }) {
                    _form.Show();
                    _form.BeginInvoke(new Action(() => {
                        try {
                            using(var _session = new TwainSession(_form.Handle, protocolMinor)) {
                                action(_session);
                            }
                        } catch(Exception _ex) {
                            _error = _ex;
                        } finally {
                            Application.ExitThread();
                        }
                    }));
                    Application.Run(_form);
                }
            });
            _thread.SetApartmentState(ApartmentState.STA);
            _thread.IsBackground = true;
            _thread.Start();

            var _limit = timeout ?? TimeSpan.FromSeconds(180);
            if(!_thread.Join(_limit)) {
                throw new TimeoutException(string.Concat(
                    "The TWAIN integration operation did not finish within ",
                    _limit.TotalSeconds, " seconds."));
            }

            if(_error != null) {
                ExceptionDispatchInfo.Capture(_error).Throw();
            }
        }
    }

    internal static class NativeWindowFinder {
        public const int WmClose = 0x0010;

        public static IntPtr FindByTitle(string title) {
            return FindWindow(null, title);
        }

        public static bool IsWindow(IntPtr handle) {
            return handle != IntPtr.Zero && IsWindowNative(handle);
        }

        public static void PostClose(IntPtr handle) {
            PostMessage(handle, WmClose, IntPtr.Zero, IntPtr.Zero);
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "FindWindowW", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr FindWindow(string className, string windowName);

        [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "IsWindow")]
        private static extern bool IsWindowNative(IntPtr handle);

        [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "PostMessageW", SetLastError = true)]
        private static extern bool PostMessage(IntPtr handle, int message, IntPtr wParam, IntPtr lParam);
    }
}


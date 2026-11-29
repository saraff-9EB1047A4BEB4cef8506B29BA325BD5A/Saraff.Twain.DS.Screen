using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using Saraff.Twain.DS.Screen.ComponentModel;
using FormsScreen = System.Windows.Forms.Screen;

namespace Saraff.Twain.DS.Screen.Core {

    internal sealed class _ScreenService : Component, IScreenService {
        private readonly FormsScreen _screen;

        public _ScreenService() {
            this._screen = GetPrimaryScreen();
        }

        public bool IsOnline => this._screen != null;

        public Rectangle Bounds => this._screen?.Bounds ?? Rectangle.Empty;

        public RectangleF BoundsF {
            get {
                var _bounds = this.Bounds;
                if(_bounds.IsEmpty) {
                    return RectangleF.Empty;
                }

                var _resolution = this.Resolution;
                return new RectangleF(
                    _bounds.X / _resolution,
                    _bounds.Y / _resolution,
                    _bounds.Width / _resolution,
                    _bounds.Height / _resolution);
            }
        }

        public float Resolution {
            get {
                if(this._screen == null) {
                    return 96f;
                }

                try {
                    var _point = new NativePoint {
                        X = this._screen.Bounds.Left + 1,
                        Y = this._screen.Bounds.Top + 1
                    };
                    var _monitor = MonitorFromPoint(_point, MonitorDefaultToNearest);
                    if(_monitor != IntPtr.Zero && GetDpiForMonitor(_monitor, MdtEffectiveDpi, out uint _dpiX, out uint _dpiY) == 0 && _dpiX > 0) {
                        return _dpiX;
                    }
                } catch {
                }

                try {
                    using(var _graphics = Graphics.FromHwnd(IntPtr.Zero)) {
                        if(_graphics.DpiX > 0) {
                            return _graphics.DpiX;
                        }
                    }
                } catch {
                }

                return 96f;
            }
        }

        private static FormsScreen GetPrimaryScreen() {
            try {
                return FormsScreen.PrimaryScreen;
            } catch {
                return null;
            }
        }

        private const uint MonitorDefaultToNearest = 2;
        private const int MdtEffectiveDpi = 0;

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(NativePoint pt, uint dwFlags);

        [DllImport("Shcore.dll")]
        private static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);
    }
}

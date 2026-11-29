using System;
using System.Collections;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Saraff.Twain.DS.BitmapSource;
using Saraff.Twain.DS.Capabilities;
using Saraff.Twain.DS.Screen.Capabilities;
using Saraff.Twain.DS.Screen.ComponentModel;

namespace Saraff.Twain.DS.Screen {

    /// <summary>
    /// Provide a Data Source that controls the screen acquisition and is written by the device developer to
    /// comply with TWAIN specifications.
    /// </summary>
    /// <seealso cref="Saraff.Twain.DS.BitmapSource.BitmapDataSource" />
    [Guid("9D171477-A70C-4CB0-B223-4C941677D7E5")]
    [SupportedGroups(TwDG.Control | TwDG.Image | TwDG.DS2, "2.4.0.0")]
    [DeviceProperties(
        16f, //ICAP_PHYSICALWIDTH
        9f,  //ICAP_PHYSICALHEIGHT
        96f, //ICAP_XNATIVERESOLUTION
        96f)] //ICAP_YNATIVERESOLUTION
    [PlanarChunky(TwPC.Chunky, DefaultValue = TwPC.Chunky)]
    [PixelFlavor(TwPF.Chocolate)]
    [PixelType(TwPixelType.RGB, DefaultValue = TwPixelType.RGB)]
    [XferMech(File = true)]
    [MemXferBufferSize(64 * 1024U)]
    [ImageFileFormat(TwFF.Bmp, TwFF.Tiff, TwFF.Jfif)]
    [Capability(typeof(DeviceOnlineDataSourceCapability))]
    [Capability(typeof(XResolutionDataSourceCapability))]
    [Capability(typeof(YResolutionDataSourceCapability))]
    [Capability(typeof(BitDepthDataSourceCapability))]
    [Capability(typeof(FeederXferCountDataSourceCapability))]
    public sealed class ScreenDataSource : BitmapDataSource {
        private const long MaxPixels = 64_000_000L;
        private const float LayoutEpsilon = 0.01f;

        private Forms.AcquireForm _acquireForm;
        private int _feederRemaining = -1;

        /// <summary>
        /// Gets or sets the current image layout.
        /// </summary>
        /// <value>
        /// The current image layout.
        /// </value>
        /// <exception cref="System.ArgumentException"></exception>
        protected override RectangleF CurrentImageLayout {
            get => base.CurrentImageLayout;
            set {
                if(!value.IsEmpty) {
                    if(value.Width <= 0f || value.Height <= 0f ||
                        float.IsNaN(value.X) || float.IsNaN(value.Y) ||
                        float.IsNaN(value.Width) || float.IsNaN(value.Height)) {
                        throw new ArgumentException("Invalid image layout.", nameof(value));
                    }

                    var _default = this.DefaultImageLayout;
                    if(!_default.IsEmpty &&
                        (value.Left < _default.Left - LayoutEpsilon ||
                         value.Top < _default.Top - LayoutEpsilon ||
                         value.Right > _default.Right + LayoutEpsilon ||
                         value.Bottom > _default.Bottom + LayoutEpsilon)) {
                        throw new ArgumentException("Image layout is outside the screen bounds.", nameof(value));
                    }
                }

                base.CurrentImageLayout = value;
            }
        }

        /// <summary>
        /// Gets the default image layout.
        /// </summary>
        /// <value>
        /// The default image layout, in inches.
        /// </value>
        protected override RectangleF DefaultImageLayout => this.ScreenService?.BoundsF ?? RectangleF.Empty;

        /// <summary>
        /// If showUI is <c>true</c>, the Source should display its user interface and wait for
        /// the user to initiate an acquisition. If showUI is <c>false</c>, the Source should
        /// immediately begin acquiring data based on its current configuration.
        /// </summary>
        /// <param name="showUI"><c>true</c> if DS should bring up its UI.</param>
        /// <param name="modalUI"><c>true</c> if the DS's UI is modal.</param>
        /// <param name="hwnd">For windows only - Application window handle.</param>
        protected override void OnEnableDS(bool showUI, bool modalUI, IntPtr hwnd) {
            this._feederRemaining = -1;

            try {
                if(showUI) {
                    this._acquireForm = this.Factory.CreateInstance<Forms.AcquireForm>();
                    this._acquireForm.FormClosed += (sender, e) => this.OnCloseDSReq();
                    this._acquireForm.AcquireCallback += (sender, e) => this.OnXferReady();
                    this._acquireForm.ShowInTaskbar = false;
                    this._acquireForm.StartPosition = FormStartPosition.CenterScreen;
                    this._acquireForm.Show();
                } else {
                    this.OnXferReady();
                }
            } catch(Exception ex) {
                this.Log?.Write(ex);
                this._acquireForm?.Dispose();
                this._acquireForm = null;
                throw;
            }

            base.OnEnableDS(showUI, modalUI, hwnd);
        }

        /// <summary>
        /// If the Source's user interface is displayed, it should be lowered. The Source returns to State 4 and
        /// is again available for capability negotiation.
        /// </summary>
        /// <param name="hwnd">For windows only - Application window handle.</param>
        protected override void OnDisableDS(IntPtr hwnd) {
            this._feederRemaining = -1;
            this._acquireForm?.Dispose();
            this._acquireForm = null;

            base.OnDisableDS(hwnd);
        }

        /// <summary>
        /// Invoked to indicate that the Source has data that is ready to be transferred.
        /// </summary>
        protected override void OnXferReady() {
            try {
                if(this.IsFeederEnabled()) {
                    var _available = this.GetFeederCount();
                    var _xferCount = this.GetXferCount();

                    if(_available < 0) {
                        this._feederRemaining = -1;
                        this.XferEnvironment.PendingXfersIndeterminate = true;
                    } else if(_available == 0) {
                        this._feederRemaining = 0;
                        this.XferEnvironment.PendingXfers = 0;
                    } else {
                        this._feederRemaining = _xferCount > 0 ? Math.Min(_available, _xferCount) : _available;
                        this.XferEnvironment.PendingXfers = (ushort)Math.Min(this._feederRemaining, ushort.MaxValue);
                    }
                }
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }

            base.OnXferReady();
        }

        protected override void OnResetXfer() {
            this._feederRemaining = -1;
            base.OnResetXfer();
        }

        protected override void OnCapabilityValueNeeded(CapabilityEventArgs e) {
            try {
                var _screen = this.ScreenService;
                if(_screen != null && !_screen.Bounds.IsEmpty) {
                    var _capability = e.Capability.CapabilityInfo.Capability;
                    var _dpi = _screen.Resolution > 0f ? _screen.Resolution : 96f;

                    switch(_capability) {
                        case TwCap.PhysicalWidth:
                            e.Capability.Value = _screen.Bounds.Width / _dpi;
                            return;
                        case TwCap.PhysicalHeight:
                            e.Capability.Value = _screen.Bounds.Height / _dpi;
                            return;
                        case TwCap.XNativeResolution:
                        case TwCap.YNativeResolution:
                            e.Capability.Value = _dpi;
                            return;
                    }
                }
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }

            base.OnCapabilityValueNeeded(e);
        }

        /// <summary>
        /// Handles TWAIN requests before they reach the bitmap framework.
        /// </summary>
        protected override TwRC OnProcessRequest(TwDG dg, TwDAT dat, TwMSG msg, IntPtr data) {
            if(dg == TwDG.Image && dat == TwDAT.ImageNativeXfer && msg == TwMSG.Get) {
                return this._NativeXfer(data);
            }

            return base.OnProcessRequest(dg, dat, msg, data);
        }

        private TwRC _NativeXfer(IntPtr data) {
            if((this.State & DataSourceState.Ready) == 0) {
                throw new DataSourceException(TwRC.Failure, TwCC.SeqError);
            }

            try {
                using(var _stream = new MemoryStream()) {
                    using(var _image = this.OnImageNativeXfer()) {
                        _image.Save(_stream, ImageFormat.Bmp);
                    }

                    _stream.Position = 14;
                    var _length = checked((int)(_stream.Length - 14));
                    var _dib = new byte[_length];
                    var _offset = 0;
                    while(_offset < _length) {
                        var _read = _stream.Read(_dib, _offset, _length - _offset);
                        if(_read <= 0) {
                            throw new EndOfStreamException("The native image transfer buffer is incomplete.");
                        }
                        _offset += _read;
                    }

                    var _handle = DataSourceServices.Memory.Alloc(_length);
                    if(_handle == IntPtr.Zero) {
                        throw new DataSourceException(TwRC.Failure, TwCC.LowMemory);
                    }

                    try {
                        var _pointer = DataSourceServices.Memory.Lock(_handle);
                        try {
                            Marshal.Copy(_dib, 0, _pointer, _length);
                        } finally {
                            DataSourceServices.Memory.Unlock(_handle);
                        }
                    } catch {
                        DataSourceServices.Memory.Free(_handle);
                        throw;
                    }

                    Marshal.WriteIntPtr(data, _handle);
                }

                this.State |= DataSourceState.Transferring;
                return TwRC.XferDone;
            } catch(Exception ex) {
                this.Log?.Write(ex);
                throw;
            }
        }

        protected override void Dispose(bool disposing) {
            if(disposing) {
                try {
                    this._ReleaseFrameworkIdentityHandles();
                } catch {
                }
            }

            base.Dispose(disposing);
        }

        private void _ReleaseFrameworkIdentityHandles() {
            var _appIdentity = this.AppIdentity;
            if(_appIdentity == null) {
                return;
            }

            var _idField = _appIdentity.GetType().GetField("_id", BindingFlags.Instance | BindingFlags.NonPublic);
            if(_idField == null) {
                return;
            }
            var _appId = (uint)_idField.GetValue(_appIdentity);

            var _services = DataSourceServices.Current;
            if(_services == null) {
                return;
            }

            var _handlersField = typeof(DataSourceServices).GetField("_handlers", BindingFlags.Instance | BindingFlags.NonPublic);
            var _handlers = _handlersField?.GetValue(_services) as IDictionary;
            if(_handlers == null || !_handlers.Contains(_appId)) {
                return;
            }

            var _handler = _handlers[_appId];
            if(_handler == null) {
                return;
            }

            foreach(var _name in new[] { "DS", "Application" }) {
                var _identity = _handler.GetType().GetProperty(_name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(_handler, null);
                if(_identity == null) {
                    continue;
                }

                foreach(var _fieldName in new[] { "_hIdentity", "_pIdentity" }) {
                    _identity.GetType().GetField(_fieldName, BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(_identity, IntPtr.Zero);
                }
            }
        }

        /// <summary>
        /// Acquire bitmap image.
        /// </summary>
        /// <returns>
        /// The bitmap image, or <c>null</c> when a feeder series has ended.
        /// </returns>
        protected override Bitmap Acquire() {
            try {
                if(this.IsFeederEnabled() && this._feederRemaining == 0) {
                    return null;
                }

                var _screen = this.ScreenService;
                if(_screen == null || !_screen.IsOnline || _screen.Bounds.IsEmpty) {
                    throw new InvalidOperationException("The screen device is offline.");
                }

                var _pixelType = (TwPixelType)this[TwCap.IPixelType].Value;
                if(_pixelType != TwPixelType.RGB) {
                    throw new NotSupportedException(string.Concat("Unsupported pixel type: ", _pixelType));
                }

                var _depth = Convert.ToUInt16(this[TwCap.BitDepth].Value);
                var _format = GetPixelFormat(_depth);

                var _screenDpi = _screen.Resolution > 0f ? _screen.Resolution : 96f;
                var _layout = this.GetEffectiveLayout();
                var _source = GetSourceRectangle(_layout, _screen.Bounds, _screenDpi);

                using(var _coreImage = new Bitmap(_source.Width, _source.Height, PixelFormat.Format24bppRgb)) {
                    using(var _graphics = Graphics.FromImage(_coreImage)) {
                        _graphics.CopyFromScreen(_source.Location, Point.Empty, _source.Size, CopyPixelOperation.SourceCopy);
                    }

                    var _xdpi = GetResolution(TwCap.XResolution, _screenDpi);
                    var _ydpi = GetResolution(TwCap.YResolution, _screenDpi);
                    var _targetWidth = Math.Max(1, (int)Math.Round(_source.Width * _xdpi / _screenDpi));
                    var _targetHeight = Math.Max(1, (int)Math.Round(_source.Height * _ydpi / _screenDpi));

                    if((long)_targetWidth * _targetHeight > MaxPixels) {
                        throw new InvalidOperationException(string.Concat(
                            "The requested image is too large: ",
                            _targetWidth, "x", _targetHeight,
                            ". Reduce resolution or image layout."));
                    }

                    var _image = new Bitmap(_targetWidth, _targetHeight, _format);
                    _image.SetResolution(_xdpi, _ydpi);

                    using(var _targetGraphics = Graphics.FromImage(_image)) {
                        _targetGraphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                        _targetGraphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        _targetGraphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                        _targetGraphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
                        _targetGraphics.DrawImage(
                            _coreImage,
                            new Rectangle(0, 0, _targetWidth, _targetHeight),
                            new Rectangle(0, 0, _source.Width, _source.Height),
                            GraphicsUnit.Pixel);
                    }

                    if(this.IsFeederEnabled() && this._feederRemaining > 0) {
                        this._feederRemaining--;
                        this[FeederXferCountDataSourceCapability.CapId].Value = (short)this._feederRemaining;
                    }

                    return _image;
                }
            } catch(Exception ex) {
                this.Log?.Write(ex);
                throw;
            }
        }

        private RectangleF GetEffectiveLayout() {
            var _layout = this.CurrentImageLayout;
            if(_layout.IsEmpty || _layout.Width <= 0f || _layout.Height <= 0f) {
                _layout = this.DefaultImageLayout;
            }

            return _layout;
        }

        private static Rectangle GetSourceRectangle(RectangleF layout, Rectangle bounds, float dpi) {
            var _left = (int)Math.Round(layout.Left * dpi);
            var _top = (int)Math.Round(layout.Top * dpi);
            var _right = (int)Math.Round(layout.Right * dpi);
            var _bottom = (int)Math.Round(layout.Bottom * dpi);

            var _source = Rectangle.FromLTRB(_left, _top, _right, _bottom);
            _source = Rectangle.Intersect(_source, bounds);
            if(_source.Width <= 0 || _source.Height <= 0) {
                throw new InvalidOperationException("The image layout does not intersect the screen bounds.");
            }

            return _source;
        }

        private static PixelFormat GetPixelFormat(ushort depth) {
            switch(depth) {
                case 24:
                    return PixelFormat.Format24bppRgb;
                case 48:
                    return PixelFormat.Format48bppRgb;
                default:
                    throw new NotSupportedException(string.Concat("Unsupported bit depth: ", depth));
            }
        }

        private float GetResolution(TwCap capability, float fallback) {
            try {
                var _value = Convert.ToSingle(this[capability].Value);
                return _value > 0f ? _value : fallback;
            } catch {
                return fallback;
            }
        }

        private bool IsFeederEnabled() {
            try {
                return (bool)this[TwCap.FeederEnabled].Value;
            } catch {
                return false;
            }
        }

        private int GetFeederCount() {
            try {
                return (short)this[FeederXferCountDataSourceCapability.CapId].Value;
            } catch {
                return -1;
            }
        }

        private int GetXferCount() {
            try {
                return (short)this[TwCap.XferCount].Value;
            } catch {
                return -1;
            }
        }

        [IoC.ServiceRequired]
        public IScreenService ScreenService { get; set; }

        [IoC.ServiceRequired]
        public Extensions.ILog Log { get; set; }
    }
}

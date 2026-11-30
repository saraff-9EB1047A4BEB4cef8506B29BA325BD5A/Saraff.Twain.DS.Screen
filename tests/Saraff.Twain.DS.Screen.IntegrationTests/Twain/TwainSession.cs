using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;

namespace Saraff.Twain.DS.Screen.IntegrationTests.Twain {

    /// <summary>
    /// Minimal application-side TWAIN session used to exercise the installed Data
    /// Source through the real TWAIN Data Source Manager.
    /// </summary>
    internal sealed class TwainSession : IDisposable {
        private readonly IntPtr _parentHandle;
        private readonly IntPtr _parentPointer;
        private readonly IntPtr _appPointer;
        private readonly List<TwIdentity> _enumerated = new List<TwIdentity>();

        private IntPtr _dsPointer;
        private IntPtr _setupFileXferPointer;
        private TwIdentity _ds;
        private bool _dsmOpen;
        private bool _dsOpen;
        private bool _enabled;
        private bool _disposed;

        public TwainSession(IntPtr parentHandle, ushort protocolMinor = 3) {
            this._parentHandle = parentHandle;
            this._parentPointer = TwainNative.AllocZeroed(IntPtr.Size);
            Marshal.WriteIntPtr(this._parentPointer, parentHandle);

            var _app = new TwIdentity {
                Id = 0,
                Version = new TwVersion {
                    Major = 2,
                    Minor = 0,
                    Language = 0,
                    Country = 0,
                    Info = "Saraff Screen DS Integration Tests"
                },
                ProtocolMajor = 2,
                ProtocolMinor = protocolMinor,
                SupportedGroups = TwDg.Control | TwDg.Image,
                Manufacturer = "SARAFF Test Harness",
                ProductFamily = "Integration Tests",
                ProductName = "Saraff Screen DS Integration Tests"
            };
            this._appPointer = TwainNative.StructureToPointer(_app);

            var _rc = TwainNative.DsmEntry(
                this._appPointer,
                IntPtr.Zero,
                TwDg.Control,
                TwDat.Parent,
                TwMsg.OpenDsm,
                this._parentPointer);
            if(_rc != TwRc.Success) {
                throw new TwainException("DG_CONTROL/DAT_PARENT/MSG_OPENDSM", _rc, 0);
            }
            this._dsmOpen = true;

            try {
                this.Enumerate();
                this.OpenDataSource();
            } catch {
                this.Dispose();
                throw;
            }
        }

        public TwIdentity DataSourceIdentity => this._ds;

        public IntPtr ParentHandle => this._parentHandle;

        public IReadOnlyList<TwIdentity> EnumeratedDataSources => this._enumerated;

        public bool IsEnabled => this._enabled;

        public void Enumerate() {
            this._enumerated.Clear();
            var _size = Marshal.SizeOf<TwIdentity>();
            var _buffer = TwainNative.AllocZeroed(_size);
            try {
                for(var _index = 0; _index < 128; _index++) {
                    var _rc = TwainNative.DsmEntry(
                        this._appPointer,
                        IntPtr.Zero,
                        TwDg.Control,
                        TwDat.Identity,
                        _index == 0 ? TwMsg.GetFirst : TwMsg.GetNext,
                        _buffer);

                    if(_rc == TwRc.EndOfList) {
                        break;
                    }
                    if(_rc != TwRc.Success) {
                        throw new TwainException(
                            _index == 0
                                ? "DG_CONTROL/DAT_IDENTITY/MSG_GETFIRST"
                                : "DG_CONTROL/DAT_IDENTITY/MSG_GETNEXT",
                            _rc,
                            this.GetCondition());
                    }

                    var _identity = Marshal.PtrToStructure<TwIdentity>(_buffer);
                    this._enumerated.Add(_identity);

                    if(TwainSession.IsTarget(_identity)) {
                        this._ds = _identity;
                        return;
                    }
                }
            } finally {
                Marshal.FreeHGlobal(_buffer);
            }

            var _names = new List<string>();
            foreach(var _identity in this._enumerated) {
                _names.Add(string.Concat("\"", _identity.ProductName, "\" (", _identity.Manufacturer, ")"));
            }
            throw new InvalidOperationException(
                "The Saraff Screen DS was not enumerated by the TWAIN Data Source Manager. Enumerated sources: " +
                (_names.Count == 0 ? "<none>" : string.Join(", ", _names)));
        }

        public void OpenDataSource() {
            this._dsPointer = TwainNative.StructureToPointer(this._ds);
            var _rc = TwainNative.DsmEntry(
                this._appPointer,
                IntPtr.Zero,
                TwDg.Control,
                TwDat.Identity,
                TwMsg.OpenDs,
                this._dsPointer);
            if(_rc != TwRc.Success) {
                var _condition = this.GetCondition();
                Marshal.FreeHGlobal(this._dsPointer);
                this._dsPointer = IntPtr.Zero;
                throw new TwainException("DG_CONTROL/DAT_IDENTITY/MSG_OPENDS", _rc, _condition);
            }

            this._dsOpen = true;
            this._ds = Marshal.PtrToStructure<TwIdentity>(this._dsPointer);
        }

        public void CloseDataSource() {
            if(!this._dsOpen) {
                return;
            }

            var _rc = TwainNative.DsmEntry(
                this._appPointer,
                IntPtr.Zero,
                TwDg.Control,
                TwDat.Identity,
                TwMsg.CloseDs,
                this._dsPointer);
            if(_rc != TwRc.Success) {
                throw new TwainException("DG_CONTROL/DAT_IDENTITY/MSG_CLOSEDS", _rc, this.GetCondition());
            }

            this._dsOpen = false;
        }

        public ushort GetCondition() {
            if(!this._dsmOpen) {
                return 0;
            }

            var _status = new TwStatus();
            var _pointer = TwainNative.StructureToPointer(_status);
            try {
                var _rc = TwainNative.DsmEntry(
                    this._appPointer,
                    this._dsOpen ? this._dsPointer : IntPtr.Zero,
                    TwDg.Control,
                    TwDat.Status,
                    TwMsg.Get,
                    _pointer);
                return _rc == TwRc.Success ? Marshal.PtrToStructure<TwStatus>(_pointer).ConditionCode : (ushort)0;
            } finally {
                Marshal.FreeHGlobal(_pointer);
            }
        }

        public ushort Enable(bool showUi, bool modalUi = false) {
            var _ui = new TwUserInterface {
                ShowUI = showUi ? (ushort)1 : (ushort)0,
                ModalUI = modalUi ? (ushort)1 : (ushort)0,
                hParent = this._parentHandle
            };
            var _pointer = TwainNative.StructureToPointer(_ui);
            try {
                var _rc = TwainNative.DsmEntry(
                    this._appPointer,
                    this._dsPointer,
                    TwDg.Control,
                    TwDat.UserInterface,
                    TwMsg.EnableDs,
                    _pointer);
                if(_rc == TwRc.Success) {
                    this._enabled = true;
                }
                return _rc;
            } finally {
                Marshal.FreeHGlobal(_pointer);
            }
        }

        public ushort EnableUIOnly() {
            var _ui = new TwUserInterface {
                ShowUI = 1,
                ModalUI = 0,
                hParent = this._parentHandle
            };
            var _pointer = TwainNative.StructureToPointer(_ui);
            try {
                var _rc = TwainNative.DsmEntry(
                    this._appPointer,
                    this._dsPointer,
                    TwDg.Control,
                    TwDat.UserInterface,
                    TwMsg.EnableDsUIOnly,
                    _pointer);
                if(_rc == TwRc.Success) {
                    this._enabled = true;
                }
                return _rc;
            } finally {
                Marshal.FreeHGlobal(_pointer);
            }
        }

        public ushort Disable() {
            var _ui = new TwUserInterface {
                ShowUI = 0,
                ModalUI = 0,
                hParent = this._parentHandle
            };
            var _pointer = TwainNative.StructureToPointer(_ui);
            try {
                var _rc = TwainNative.DsmEntry(
                    this._appPointer,
                    this._dsPointer,
                    TwDg.Control,
                    TwDat.UserInterface,
                    TwMsg.DisableDs,
                    _pointer);
                if(_rc == TwRc.Success) {
                    this._enabled = false;
                }
                return _rc;
            } finally {
                Marshal.FreeHGlobal(_pointer);
            }
        }

        public TwPendingXfers EndXfer() {
            var _pending = new TwPendingXfers();
            var _pointer = TwainNative.StructureToPointer(_pending);
            try {
                var _rc = TwainNative.DsmEntry(
                    this._appPointer,
                    this._dsPointer,
                    TwDg.Control,
                    TwDat.PendingXfers,
                    TwMsg.EndXfer,
                    _pointer);
                if(_rc != TwRc.Success) {
                    throw new TwainException("DG_CONTROL/DAT_PENDINGXFERS/MSG_ENDXFER", _rc, this.GetCondition());
                }
                return Marshal.PtrToStructure<TwPendingXfers>(_pointer);
            } finally {
                Marshal.FreeHGlobal(_pointer);
            }
        }

        public TwPendingXfers GetPendingXfers() {
            var _pending = new TwPendingXfers();
            var _pointer = TwainNative.StructureToPointer(_pending);
            try {
                var _rc = TwainNative.DsmEntry(
                    this._appPointer,
                    this._dsPointer,
                    TwDg.Control,
                    TwDat.PendingXfers,
                    TwMsg.Get,
                    _pointer);
                if(_rc != TwRc.Success) {
                    throw new TwainException("DG_CONTROL/DAT_PENDINGXFERS/MSG_GET", _rc, this.GetCondition());
                }
                return Marshal.PtrToStructure<TwPendingXfers>(_pointer);
            } finally {
                Marshal.FreeHGlobal(_pointer);
            }
        }

        public CapabilityContainer GetCapability(ushort capability, ushort message = TwMsg.Get) {
            CapabilityContainer _container;
            var _rc = this.TryGetCapability(capability, message, out _container);
            if(_rc != TwRc.Success) {
                throw new TwainException(
                    string.Concat("DG_CONTROL/DAT_CAPABILITY/MSG_", MessageName(message), "/ICAP_0x", capability.ToString("X4")),
                    _rc,
                    this.GetCondition());
            }
            return _container;
        }

        public ushort TryGetCapability(ushort capability, ushort message, out CapabilityContainer container) {
            var _value = new TwCapability {
                Cap = capability,
                ConType = TwConType.DontCare,
                hContainer = IntPtr.Zero
            };
            var _pointer = TwainNative.StructureToPointer(_value);
            try {
                var _rc = TwainNative.DsmEntry(
                    this._appPointer,
                    this._dsPointer,
                    TwDg.Control,
                    TwDat.Capability,
                    message,
                    _pointer);

                _value = Marshal.PtrToStructure<TwCapability>(_pointer);
                try {
                    container = _rc == TwRc.Success
                        ? CapabilityContainer.Read(_value.hContainer, _value.ConType)
                        : CapabilityContainer.Empty;
                } finally {
                    if(_rc == TwRc.Success && _value.hContainer != IntPtr.Zero) {
                        TwainNative.GlobalFree(_value.hContainer);
                    }
                }

                return _rc;
            } finally {
                Marshal.FreeHGlobal(_pointer);
            }
        }

        public uint QuerySupport(ushort capability) {
            CapabilityContainer _container;
            var _rc = this.TryGetCapability(capability, TwMsg.QuerySupport, out _container);
            if(_rc != TwRc.Success) {
                throw new TwainException(
                    string.Concat("DG_CONTROL/DAT_CAPABILITY/MSG_QUERYSUPPORT/ICAP_0x", capability.ToString("X4")),
                    _rc,
                    this.GetCondition());
            }
            return Convert.ToUInt32(_container.Value);
        }

        public ushort SetOne(ushort capability, byte[] container) {
            return this.CallCapability(capability, TwMsg.Set, TwConType.One, container);
        }

        public ushort Reset(ushort capability) {
            return this.CallCapability(capability, TwMsg.Reset, TwConType.DontCare, null);
        }

        public void SetOneUInt16(ushort capability, ushort value) {
            this.AssertSuccess(this.TrySetOneUInt16(capability, value), capability, "MSG_SET");
        }

        public ushort TrySetOneUInt16(ushort capability, ushort value) {
            return this.SetOne(capability, CapabilityContainers.OneUInt16(value));
        }

        public void SetOneInt16(ushort capability, short value) {
            this.AssertSuccess(this.TrySetOneInt16(capability, value), capability, "MSG_SET");
        }

        public ushort TrySetOneInt16(ushort capability, short value) {
            return this.SetOne(capability, CapabilityContainers.OneInt16(value));
        }

        public void SetOneBool(ushort capability, bool value) {
            this.AssertSuccess(this.TrySetOneBool(capability, value), capability, "MSG_SET");
        }

        public ushort TrySetOneBool(ushort capability, bool value) {
            return this.SetOne(capability, CapabilityContainers.OneBool(value));
        }

        public void SetOneFix32(ushort capability, float value) {
            this.AssertSuccess(this.TrySetOneFix32(capability, value), capability, "MSG_SET");
        }

        public ushort TrySetOneFix32(ushort capability, float value) {
            return this.SetOne(capability, CapabilityContainers.OneFix32(value));
        }

        public void SetOneFrame(ushort capability, RectangleF value) {
            this.AssertSuccess(this.TrySetOneFrame(capability, value), capability, "MSG_SET");
        }

        public ushort TrySetOneFrame(ushort capability, RectangleF value) {
            return this.SetOne(capability, CapabilityContainers.OneFrame(value));
        }

        public void ResetCapability(ushort capability) {
            this.AssertSuccess(this.Reset(capability), capability, "MSG_RESET");
        }

        public ushort CallCapability(ushort capability, ushort message, ushort containerType, byte[] container) {
            var _handle = IntPtr.Zero;
            if(container != null) {
                _handle = TwainNative.GlobalAllocCopy(container);
            }

            try {
                var _value = new TwCapability {
                    Cap = capability,
                    ConType = container == null ? TwConType.DontCare : containerType,
                    hContainer = _handle
                };
                var _pointer = TwainNative.StructureToPointer(_value);
                try {
                    return TwainNative.DsmEntry(
                        this._appPointer,
                        this._dsPointer,
                        TwDg.Control,
                        TwDat.Capability,
                        message,
                        _pointer);
                } finally {
                    Marshal.FreeHGlobal(_pointer);
                }
            } finally {
                if(_handle != IntPtr.Zero) {
                    TwainNative.GlobalFree(_handle);
                }
            }
        }

        public RectangleF GetImageLayout() {
            var _layout = new TwImageLayout();
            var _pointer = TwainNative.StructureToPointer(_layout);
            try {
                var _rc = TwainNative.DsmEntry(
                    this._appPointer,
                    this._dsPointer,
                    TwDg.Image,
                    TwDat.ImageLayout,
                    TwMsg.Get,
                    _pointer);
                if(_rc != TwRc.Success) {
                    throw new TwainException("DG_IMAGE/DAT_IMAGELAYOUT/MSG_GET", _rc, this.GetCondition());
                }

                _layout = Marshal.PtrToStructure<TwImageLayout>(_pointer);
                return RectangleF.FromLTRB(
                    TwFix32.ToSingle(_layout.Frame.Left),
                    TwFix32.ToSingle(_layout.Frame.Top),
                    TwFix32.ToSingle(_layout.Frame.Right),
                    TwFix32.ToSingle(_layout.Frame.Bottom));
            } finally {
                Marshal.FreeHGlobal(_pointer);
            }
        }

        public ushort SetImageLayout(RectangleF layout) {
            var _layout = new TwImageLayout {
                Frame = new TwFrame {
                    Left = TwFix32.FromSingle(layout.Left),
                    Top = TwFix32.FromSingle(layout.Top),
                    Right = TwFix32.FromSingle(layout.Right),
                    Bottom = TwFix32.FromSingle(layout.Bottom)
                },
                DocumentNumber = 0,
                PageNumber = 0,
                FrameNumber = 0
            };
            var _pointer = TwainNative.StructureToPointer(_layout);
            try {
                return TwainNative.DsmEntry(
                    this._appPointer,
                    this._dsPointer,
                    TwDg.Image,
                    TwDat.ImageLayout,
                    TwMsg.Set,
                    _pointer);
            } finally {
                Marshal.FreeHGlobal(_pointer);
            }
        }

        public ushort ResetImageLayout() {
            var _layout = new TwImageLayout();
            var _pointer = TwainNative.StructureToPointer(_layout);
            try {
                return TwainNative.DsmEntry(
                    this._appPointer,
                    this._dsPointer,
                    TwDg.Image,
                    TwDat.ImageLayout,
                    TwMsg.Reset,
                    _pointer);
            } finally {
                Marshal.FreeHGlobal(_pointer);
            }
        }

        public TwImageInfo GetImageInfo() {
            var _info = new TwImageInfo { BitsPerSample = new short[8] };
            var _pointer = TwainNative.StructureToPointer(_info);
            try {
                var _rc = TwainNative.DsmEntry(
                    this._appPointer,
                    this._dsPointer,
                    TwDg.Image,
                    TwDat.ImageInfo,
                    TwMsg.Get,
                    _pointer);
                if(_rc != TwRc.Success) {
                    throw new TwainException("DG_IMAGE/DAT_IMAGEINFO/MSG_GET", _rc, this.GetCondition());
                }
                return Marshal.PtrToStructure<TwImageInfo>(_pointer);
            } finally {
                Marshal.FreeHGlobal(_pointer);
            }
        }

        public ushort GetNativeTransfer(out IntPtr handle) {
            var _pointer = TwainNative.AllocZeroed(IntPtr.Size);
            try {
                var _rc = TwainNative.DsmEntry(
                    this._appPointer,
                    this._dsPointer,
                    TwDg.Image,
                    TwDat.ImageNativeXfer,
                    TwMsg.Get,
                    _pointer);
                handle = Marshal.ReadIntPtr(_pointer);
                return _rc;
            } finally {
                Marshal.FreeHGlobal(_pointer);
            }
        }

        public ushort GetImageMemXfer(ref TwImageMemXfer value) {
            var _pointer = TwainNative.StructureToPointer(value);
            try {
                var _rc = TwainNative.DsmEntry(
                    this._appPointer,
                    this._dsPointer,
                    TwDg.Image,
                    TwDat.ImageMemXfer,
                    TwMsg.Get,
                    _pointer);
                value = Marshal.PtrToStructure<TwImageMemXfer>(_pointer);
                return _rc;
            } finally {
                Marshal.FreeHGlobal(_pointer);
            }
        }

        public TwSetupMemXfer GetSetupMemXfer() {
            var _setup = new TwSetupMemXfer();
            var _pointer = TwainNative.StructureToPointer(_setup);
            try {
                var _rc = TwainNative.DsmEntry(
                    this._appPointer,
                    this._dsPointer,
                    TwDg.Control,
                    TwDat.SetupMemXfer,
                    TwMsg.Get,
                    _pointer);
                if(_rc != TwRc.Success) {
                    throw new TwainException("DG_CONTROL/DAT_SETUPMEMXFER/MSG_GET", _rc, this.GetCondition());
                }
                return Marshal.PtrToStructure<TwSetupMemXfer>(_pointer);
            } finally {
                Marshal.FreeHGlobal(_pointer);
            }
        }

        public ushort GetSetupFileXferRaw(IntPtr data) {
            return TwainNative.DsmEntry(
                this._appPointer,
                this._dsPointer,
                TwDg.Control,
                TwDat.SetupFileXfer,
                TwMsg.Get,
                data);
        }

        public TwSetupFileXfer GetSetupFileXfer() {
            this.EnsureSetupFileXferBuffer();
            Marshal.StructureToPtr(new TwSetupFileXfer { FileName = string.Empty }, this._setupFileXferPointer, false);

            var _rc = TwainNative.DsmEntry(
                this._appPointer,
                this._dsPointer,
                TwDg.Control,
                TwDat.SetupFileXfer,
                TwMsg.Get,
                this._setupFileXferPointer);
            if(_rc != TwRc.Success) {
                throw new TwainException("DG_CONTROL/DAT_SETUPFILEXFER/MSG_GET", _rc, this.GetCondition());
            }

            // The Data Source may retain this buffer until DAT_IMAGEFILEXFER, so it
            // stays alive for the whole session instead of being freed per call.
            return Marshal.PtrToStructure<TwSetupFileXfer>(this._setupFileXferPointer);
        }

        public void SetSetupFileXfer(string fileName, ushort format) {
            this.EnsureSetupFileXferBuffer();
            Marshal.StructureToPtr(
                new TwSetupFileXfer { FileName = fileName, Format = format, VRefNum = IntPtr.Zero },
                this._setupFileXferPointer,
                false);

            var _rc = TwainNative.DsmEntry(
                this._appPointer,
                this._dsPointer,
                TwDg.Control,
                TwDat.SetupFileXfer,
                TwMsg.Set,
                this._setupFileXferPointer);
            if(_rc != TwRc.Success) {
                throw new TwainException("DG_CONTROL/DAT_SETUPFILEXFER/MSG_SET", _rc, this.GetCondition());
            }
        }

        private void EnsureSetupFileXferBuffer() {
            if(this._setupFileXferPointer == IntPtr.Zero) {
                this._setupFileXferPointer = TwainNative.AllocZeroed(Marshal.SizeOf<TwSetupFileXfer>());
            }
        }

        public ushort GetFileTransfer() {
            return TwainNative.DsmEntry(
                this._appPointer,
                this._dsPointer,
                TwDg.Image,
                TwDat.ImageFileXfer,
                TwMsg.Get,
                IntPtr.Zero);
        }

        public void AssertEnabled() {
            this.AssertSuccess(this.Enable(showUi: false), 0, "MSG_ENABLEDS");
        }

        public void AssertSuccess(ushort returnCode, ushort capability, string operation) {
            if(returnCode == TwRc.Success) {
                return;
            }

            var _name = capability == 0
                ? operation
                : string.Concat(operation, "/ICAP_0x", capability.ToString("X4"));
            throw new TwainException(_name, returnCode, this.GetCondition());
        }

        public void Dispose() {
            if(this._disposed) {
                return;
            }
            this._disposed = true;

            if(this._enabled) {
                try {
                    this.Disable();
                } catch {
                }
                this._enabled = false;
            }

            if(this._dsOpen) {
                try {
                    this.CloseDataSource();
                } catch {
                }
                this._dsOpen = false;
            }

            if(this._dsmOpen) {
                try {
                    TwainNative.DsmEntry(
                        this._appPointer,
                        IntPtr.Zero,
                        TwDg.Control,
                        TwDat.Parent,
                        TwMsg.CloseDsm,
                        this._parentPointer);
                } catch {
                }
                this._dsmOpen = false;
            }

            if(this._setupFileXferPointer != IntPtr.Zero) {
                Marshal.FreeHGlobal(this._setupFileXferPointer);
                this._setupFileXferPointer = IntPtr.Zero;
            }

            if(this._dsPointer != IntPtr.Zero) {
                Marshal.FreeHGlobal(this._dsPointer);
                this._dsPointer = IntPtr.Zero;
            }

            if(this._appPointer != IntPtr.Zero) {
                Marshal.FreeHGlobal(this._appPointer);
            }

            if(this._parentPointer != IntPtr.Zero) {
                Marshal.FreeHGlobal(this._parentPointer);
            }
        }

        private static bool IsTarget(TwIdentity identity) {
            if(string.Equals(identity.ProductName, "Saraff Screen DS", StringComparison.OrdinalIgnoreCase)) {
                return true;
            }

            return identity.ProtocolMajor == 2 &&
                identity.Manufacturer != null &&
                identity.Manufacturer.IndexOf("SARAFF", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string MessageName(ushort message) {
            switch(message) {
                case TwMsg.Get:
                    return "GET";
                case TwMsg.GetCurrent:
                    return "GETCURRENT";
                case TwMsg.GetDefault:
                    return "GETDEFAULT";
                case TwMsg.Set:
                    return "SET";
                case TwMsg.Reset:
                    return "RESET";
                case TwMsg.QuerySupport:
                    return "QUERYSUPPORT";
                default:
                    return "0x" + message.ToString("X4");
            }
        }
    }
}















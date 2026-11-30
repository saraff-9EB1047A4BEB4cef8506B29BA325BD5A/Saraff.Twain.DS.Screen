using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace Saraff.Twain.DS.Screen.IntegrationTests.Twain {

    internal static class TwDg {
        public const uint Control = 0x0001;
        public const uint Image = 0x0002;
    }

    internal static class TwDat {
        public const ushort Capability = 0x0001;
        public const ushort Event = 0x0002;
        public const ushort Identity = 0x0003;
        public const ushort Parent = 0x0004;
        public const ushort PendingXfers = 0x0005;
        public const ushort SetupMemXfer = 0x0006;
        public const ushort SetupFileXfer = 0x0007;
        public const ushort Status = 0x0008;
        public const ushort UserInterface = 0x0009;
        public const ushort XferGroup = 0x000A;
        public const ushort ImageInfo = 0x0101;
        public const ushort ImageLayout = 0x0102;
        public const ushort ImageMemXfer = 0x0103;
        public const ushort ImageNativeXfer = 0x0104;
        public const ushort ImageFileXfer = 0x0105;
    }

    internal static class TwMsg {
        public const ushort Get = 0x0001;
        public const ushort GetCurrent = 0x0002;
        public const ushort GetDefault = 0x0003;
        public const ushort GetFirst = 0x0004;
        public const ushort GetNext = 0x0005;
        public const ushort Set = 0x0006;
        public const ushort Reset = 0x0007;
        public const ushort QuerySupport = 0x0008;
        public const ushort XferReady = 0x0101;
        public const ushort OpenDsm = 0x0301;
        public const ushort CloseDsm = 0x0302;
        public const ushort OpenDs = 0x0401;
        public const ushort CloseDs = 0x0402;
        public const ushort DisableDs = 0x0501;
        public const ushort EnableDs = 0x0502;
        public const ushort EnableDsUIOnly = 0x0503;
        public const ushort EndXfer = 0x0701;
    }

    internal static class TwRc {
        public const ushort Success = 0x0000;
        public const ushort Failure = 0x0001;
        public const ushort CheckStatus = 0x0002;
        public const ushort Cancel = 0x0003;
        public const ushort XferDone = 0x0006;
        public const ushort EndOfList = 0x0007;
        public const ushort InfoNotSupported = 0x0008;
        public const ushort DataNotAvailable = 0x0009;
        public const ushort Busy = 0x000A;
    }

    internal static class TwCc {
        public const ushort Success = 0x0000;
        public const ushort Bummer = 0x0001;
        public const ushort LowMemory = 0x0002;
        public const ushort NoDs = 0x0003;
        public const ushort MaxConnections = 0x0004;
        public const ushort OperationError = 0x0005;
        public const ushort BadCap = 0x0006;
        public const ushort BadProtocol = 0x0009;
        public const ushort BadValue = 0x000A;
        public const ushort SeqError = 0x000B;
        public const ushort BadDest = 0x000C;
        public const ushort CapUnsupported = 0x000D;
        public const ushort CapBadOperation = 0x000E;
    }

    internal static class TwCap {
        public const ushort XferCount = 0x0001;
        public const ushort ICompression = 0x0100;
        public const ushort IPixelType = 0x0101;
        public const ushort IUnits = 0x0102;
        public const ushort IXferMech = 0x0103;
        public const ushort UIControllable = 0x100E;
        public const ushort DeviceOnline = 0x100F;
        public const ushort FeederEnabled = 0x1002;
        public const ushort SupportedCaps = 0x1005;
        public const ushort SupportedDats = 0x103E;
        public const ushort ImageFileFormat = 0x110C;
        public const ushort PhysicalWidth = 0x1111;
        public const ushort PhysicalHeight = 0x1112;
        public const ushort XNativeResolution = 0x1116;
        public const ushort YNativeResolution = 0x1117;
        public const ushort XResolution = 0x1118;
        public const ushort YResolution = 0x1119;
        public const ushort BitOrder = 0x111C;
        public const ushort PixelFlavor = 0x111F;
        public const ushort PlanarChunky = 0x1120;
        public const ushort BitDepth = 0x112B;
        public const ushort FeederXferCount = 0x8001;
    }

    internal static class TwConType {
        public const ushort Array = 0x0003;
        public const ushort Enum = 0x0004;
        public const ushort One = 0x0005;
        public const ushort Range = 0x0006;
        public const ushort DontCare = 0xFFFF;
    }

    internal static class TwType {
        public const ushort Int16 = 0x0001;
        public const ushort Int32 = 0x0002;
        public const ushort UInt8 = 0x0003;
        public const ushort UInt16 = 0x0004;
        public const ushort UInt32 = 0x0005;
        public const ushort Bool = 0x0006;
        public const ushort Fix32 = 0x0007;
        public const ushort Frame = 0x0008;
        public const ushort Str32 = 0x0009;
        public const ushort Str255 = 0x000C;
    }

    internal static class TwQc {
        public const uint Get = 0x0001;
        public const uint Set = 0x0002;
        public const uint GetDefault = 0x0004;
        public const uint GetCurrent = 0x0008;
        public const uint Reset = 0x0010;
    }

    internal static class TwSx {
        public const ushort Native = 0x0000;
        public const ushort File = 0x0001;
        public const ushort Memory = 0x0002;
        public const ushort MemFile = 0x0004;
    }

    internal static class TwFf {
        public const ushort Tiff = 0x0000;
        public const ushort Bmp = 0x0002;
        public const ushort Jfif = 0x0004;
        public const ushort TiffMulti = 0x0006;
    }

    internal static class TwPt {
        public const ushort BW = 0x0000;
        public const ushort Gray = 0x0001;
        public const ushort RGB = 0x0002;
    }

    internal static class TwPc {
        public const ushort Chunky = 0x0000;
        public const ushort Planar = 0x0001;
    }

    internal static class TwPf {
        public const ushort Chocolate = 0x0000;
        public const ushort Vanilla = 0x0001;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2, CharSet = CharSet.Ansi)]
    internal struct TwVersion {
        public ushort Major;
        public ushort Minor;
        public ushort Language;
        public ushort Country;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 34)]
        public string Info;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2, CharSet = CharSet.Ansi)]
    internal struct TwIdentity {
        public uint Id;
        public TwVersion Version;
        public ushort ProtocolMajor;
        public ushort ProtocolMinor;
        public uint SupportedGroups;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 34)]
        public string Manufacturer;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 34)]
        public string ProductFamily;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 34)]
        public string ProductName;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    internal struct TwUserInterface {
        public ushort ShowUI;
        public ushort ModalUI;
        public IntPtr hParent;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    internal struct TwCapability {
        public ushort Cap;
        public ushort ConType;
        public IntPtr hContainer;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    internal struct TwPendingXfers {
        public ushort Count;
        public uint EOJ;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    internal struct TwFrame {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    internal struct TwImageLayout {
        public TwFrame Frame;
        public uint DocumentNumber;
        public uint PageNumber;
        public uint FrameNumber;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    internal struct TwMemory {
        public uint Flags;
        public uint Length;
        public IntPtr TheMem;
    }

    internal static class TwMemoryFlags {
        public const uint AppOwns = 0x0001;
        public const uint DsmOwns = 0x0002;
        public const uint DsOwns = 0x0004;
        public const uint Pointer = 0x0008;
        public const uint Handle = 0x0010;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    internal struct TwStatus {
        public ushort ConditionCode;
        public ushort Reserved;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    internal struct TwSetupMemXfer {
        public uint MinBufSize;
        public uint MaxBufSize;
        public uint Preferred;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2, CharSet = CharSet.Ansi)]
    internal struct TwSetupFileXfer {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string FileName;

        public ushort Format;

        // TWAIN defines TW_INT16 VRefNum, but Saraff.Twain.DS 1.2.0 marshals
        // it as nint (8 bytes on x64). Matching the Data Source layout avoids
        // a 6-byte overwrite of the application buffer.
        public IntPtr VRefNum;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    internal struct TwImageMemXfer {
        public ushort Compression;
        public uint BytesPerRow;
        public uint Columns;
        public uint Rows;
        public uint XOffset;
        public uint YOffset;
        public uint BytesWritten;
        public TwMemory Memory;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    internal struct TwImageInfo {
        public int XResolution;
        public int YResolution;
        public int ImageWidth;
        public int ImageLength;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
        public short[] BitsPerSample;

        public short SamplesPerPixel;
        public short BitsPerPixel;
        public ushort Planar;
        public ushort PixelType;
        public ushort Compression;
    }

    internal static class TwFix32 {
        public static float ToSingle(int value) {
            var _whole = (short)(value & 0xFFFF);
            var _frac = (ushort)((uint)value >> 16);
            return _whole + _frac / 65536f;
        }

        public static int FromSingle(float value) {
            var _whole = (short)Math.Truncate(value);
            var _frac = (int)Math.Round((value - _whole) * 65536f);
            if(_frac >= 65536) {
                _whole++;
                _frac -= 65536;
            }
            return (int)((uint)(ushort)_whole | ((uint)_frac << 16));
        }

        public static RectangleF ToRectangleF(IntPtr pointer, int offset) {
            return RectangleF.FromLTRB(
                ToSingle(Marshal.ReadInt32(pointer, offset)),
                ToSingle(Marshal.ReadInt32(pointer, offset + 4)),
                ToSingle(Marshal.ReadInt32(pointer, offset + 8)),
                ToSingle(Marshal.ReadInt32(pointer, offset + 12)));
        }
    }
}

using System;
using System.Runtime.InteropServices;

namespace Saraff.Twain.DS.Screen.IntegrationTests.Twain {

    internal static class TwainNative {
        public const uint GmemMoveable = 0x0002;
        public const uint GmemZeroInit = 0x0040;

        [DllImport("twaindsm.dll", EntryPoint = "DSM_Entry", ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        public static extern ushort DsmEntry(IntPtr origin, IntPtr dest, uint dg, ushort dat, ushort msg, IntPtr data);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        public static extern IntPtr GlobalAlloc(uint flags, UIntPtr bytes);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        public static extern IntPtr GlobalLock(IntPtr handle);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        public static extern bool GlobalUnlock(IntPtr handle);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        public static extern IntPtr GlobalFree(IntPtr handle);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        public static extern UIntPtr GlobalSize(IntPtr handle);

        public static IntPtr AllocZeroed(int size) {
            var _pointer = Marshal.AllocHGlobal(size);
            for(var _offset = 0; _offset < size; _offset++) {
                Marshal.WriteByte(_pointer, _offset, 0);
            }
            return _pointer;
        }

        public static IntPtr StructureToPointer<T>(T value) where T : struct {
            var _pointer = AllocZeroed(Marshal.SizeOf<T>());
            Marshal.StructureToPtr(value, _pointer, false);
            return _pointer;
        }

        public static IntPtr GlobalAllocCopy(byte[] data) {
            var _handle = GlobalAlloc(GmemMoveable | GmemZeroInit, (UIntPtr)data.Length);
            if(_handle == IntPtr.Zero) {
                throw new OutOfMemoryException("GlobalAlloc failed.");
            }

            var _pointer = GlobalLock(_handle);
            try {
                Marshal.Copy(data, 0, _pointer, data.Length);
            } finally {
                GlobalUnlock(_handle);
            }

            return _handle;
        }
    }

    internal sealed class TwainException : Exception {
        public TwainException(string operation, ushort returnCode, ushort conditionCode)
            : base(string.Concat(
                "TWAIN operation '", operation,
                "' failed with TWRC=", returnCode,
                ", TWCC=", conditionCode, ".")) {
            this.Operation = operation;
            this.ReturnCode = returnCode;
            this.ConditionCode = conditionCode;
        }

        public string Operation { get; }

        public ushort ReturnCode { get; }

        public ushort ConditionCode { get; }
    }
}

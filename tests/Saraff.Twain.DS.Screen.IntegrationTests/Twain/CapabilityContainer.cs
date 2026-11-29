using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;

namespace Saraff.Twain.DS.Screen.IntegrationTests.Twain {

    internal sealed class CapabilityContainer {
        private CapabilityContainer() {
        }

        public ushort ItemType { get; private set; }

        public ushort ContainerType { get; private set; }

        public uint CurrentIndex { get; private set; }

        public uint DefaultIndex { get; private set; }

        public IReadOnlyList<object> Items { get; private set; }

        public object Value => this.Items == null || this.Items.Count == 0 ? null : this.Items[0];

        public T ValueAs<T>() {
            return (T)this.Value;
        }

        public static CapabilityContainer Empty { get; } = new CapabilityContainer {
            Items = Array.Empty<object>()
        };

        public static CapabilityContainer Read(IntPtr handle, ushort containerType) {
            if(handle == IntPtr.Zero) {
                return Empty;
            }

            var _pointer = TwainNative.GlobalLock(handle);
            if(_pointer == IntPtr.Zero) {
                throw new InvalidOperationException("GlobalLock failed for a capability container.");
            }

            try {
                var _type = (ushort)Marshal.ReadInt16(_pointer, 0);
                var _result = new CapabilityContainer {
                    ItemType = _type,
                    ContainerType = containerType
                };

                var _itemSize = ItemSize(_type);
                switch(containerType) {
                    case TwConType.Enum:
                        _result.CurrentIndex = (uint)Marshal.ReadInt32(_pointer, 6);
                        _result.DefaultIndex = (uint)Marshal.ReadInt32(_pointer, 10);
                        _result.Items = ReadItems(_pointer, 14, (uint)Marshal.ReadInt32(_pointer, 2), _itemSize, _type);
                        break;

                    case TwConType.Array:
                        _result.Items = ReadItems(_pointer, 6, (uint)Marshal.ReadInt32(_pointer, 2), _itemSize, _type);
                        break;

                    case TwConType.Range:
                        _result.Items = ReadItems(_pointer, 2, 5, 4, TwType.UInt32);
                        _result.DefaultIndex = 0;
                        _result.CurrentIndex = 0;
                        break;

                    default:
                        _result.ContainerType = TwConType.One;
                        _result.Items = ReadItems(_pointer, 2, 1, _itemSize, _type);
                        break;
                }

                return _result;
            } finally {
                TwainNative.GlobalUnlock(handle);
            }
        }

        private static IReadOnlyList<object> ReadItems(IntPtr pointer, int offset, uint count, int itemSize, ushort itemType) {
            if(count > 4096) {
                throw new InvalidOperationException("A capability container reports an unreasonable item count: " + count);
            }

            var _items = new object[count];
            for(var _index = 0; _index < count; _index++) {
                _items[_index] = ReadItem(pointer, offset + _index * itemSize, itemType);
            }
            return _items;
        }

        private static object ReadItem(IntPtr pointer, int offset, ushort itemType) {
            switch(itemType) {
                case TwType.Int16:
                    return Marshal.ReadInt16(pointer, offset);
                case TwType.UInt16:
                    return (ushort)Marshal.ReadInt16(pointer, offset);
                case TwType.Bool:
                    return Marshal.ReadInt16(pointer, offset) != 0;
                case TwType.Int32:
                    return Marshal.ReadInt32(pointer, offset);
                case TwType.UInt32:
                    return (uint)Marshal.ReadInt32(pointer, offset);
                case TwType.Fix32:
                    return TwFix32.ToSingle(Marshal.ReadInt32(pointer, offset));
                case TwType.Frame:
                    return TwFix32.ToRectangleF(pointer, offset);
                default:
                    return Marshal.ReadInt32(pointer, offset);
            }
        }

        private static int ItemSize(ushort itemType) {
            switch(itemType) {
                case TwType.Int16:
                case TwType.UInt16:
                case TwType.Bool:
                    return 2;
                case TwType.Int32:
                case TwType.UInt32:
                case TwType.Fix32:
                    return 4;
                case TwType.Frame:
                    return 16;
                case TwType.Str32:
                    return 34;
                case TwType.Str255:
                    return 256;
                default:
                    return 4;
            }
        }
    }

    internal static class CapabilityContainers {
        public static byte[] OneUInt16(ushort value) => OneScalar(TwType.UInt16, 2, value);

        public static byte[] OneInt16(short value) => OneScalar(TwType.Int16, 2, unchecked((ushort)value));

        public static byte[] OneBool(bool value) => OneScalar(TwType.Bool, 2, value ? (ushort)1 : (ushort)0);

        public static byte[] OneUInt32(uint value) {
            var _data = new byte[6];
            WriteUInt16(_data, 0, TwType.UInt32);
            WriteInt32(_data, 2, unchecked((int)value));
            return _data;
        }

        public static byte[] OneFix32(float value) {
            var _data = new byte[6];
            WriteUInt16(_data, 0, TwType.Fix32);
            WriteInt32(_data, 2, TwFix32.FromSingle(value));
            return _data;
        }

        public static byte[] OneFrame(RectangleF frame) {
            var _data = new byte[18];
            WriteUInt16(_data, 0, TwType.Frame);
            WriteInt32(_data, 2, TwFix32.FromSingle(frame.Left));
            WriteInt32(_data, 6, TwFix32.FromSingle(frame.Top));
            WriteInt32(_data, 10, TwFix32.FromSingle(frame.Right));
            WriteInt32(_data, 14, TwFix32.FromSingle(frame.Bottom));
            return _data;
        }

        private static byte[] OneScalar(ushort itemType, int itemSize, ushort value) {
            var _data = new byte[2 + Math.Max(4, itemSize)];
            WriteUInt16(_data, 0, itemType);
            WriteUInt16(_data, 2, value);
            return _data;
        }

        private static void WriteUInt16(byte[] buffer, int offset, ushort value) {
            buffer[offset] = (byte)value;
            buffer[offset + 1] = (byte)(value >> 8);
        }

        private static void WriteInt32(byte[] buffer, int offset, int value) {
            buffer[offset] = (byte)value;
            buffer[offset + 1] = (byte)(value >> 8);
            buffer[offset + 2] = (byte)(value >> 16);
            buffer[offset + 3] = (byte)(value >> 24);
        }
    }
}

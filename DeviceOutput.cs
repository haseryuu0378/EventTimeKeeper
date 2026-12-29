using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace EventTimeKeeper
{
    // WinMM numeric device indices can change when a headset disconnects.
    internal sealed class DeviceOutput : IDisposable
    {
        internal sealed class Endpoint
        {
            internal uint Index;
            internal string Id;
            internal string Name;
            public override string ToString() => Name;
        }

        internal static List<Endpoint> Enumerate()
        {
            var devices = new List<Endpoint>();
            uint count = waveOutGetNumDevs();
            for (uint i = 0; i < count; i++)
            {
                var index = new UIntPtr(i);
                if (waveOutGetDevCapsW(index, out var caps, (uint)Marshal.SizeOf<Caps>()) != 0) continue;
                var id = InterfaceId(index);
                if (string.IsNullOrEmpty(id)) continue;
                devices.Add(new Endpoint { Index = i, Id = id, Name = $"{i + 1}. {caps.Name}" });
            }
            return devices;
        }

        private static string InterfaceId(UIntPtr index)
        {
            const uint querySize = 0x080D, queryName = 0x080C;
            if (QuerySize(index, querySize, out uint size, UIntPtr.Zero) != 0 || size < 2 || size > 65536)
                return null;
            var buffer = Marshal.AllocHGlobal((int)size);
            try
            {
                return QueryName(index, queryName, buffer, new UIntPtr(size)) == 0
                    ? Marshal.PtrToStringUni(buffer, (int)size / 2).TrimEnd('\0') : null;
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }

        private IntPtr _handle, _header, _samples;
        private bool _prepared;
        private static readonly uint HeaderSize = (uint)Marshal.SizeOf<Header>();
        private static readonly int FlagsOffset = Marshal.OffsetOf<Header>(nameof(Header.Flags)).ToInt32();

        internal bool Playing => _prepared && (Marshal.ReadInt32(_header, FlagsOffset) & 1) == 0;

        internal static float ApplyGain(float sample, float gain)
        {
            var value = sample * gain;
            if (gain <= 1f) return Math.Max(-1f, Math.Min(1f, value));
            // Keep quieter samples linear, then ease peaks toward full scale.
            float excess = Math.Abs(value) - 0.8f;
            return excess <= 0f ? value : Math.Sign(value) * (1f - 0.2f / (1f + 5f * excess));
        }

        internal void Play(string deviceId, float[] data, int channels, int rate, float volume)
        {
            if (_handle != IntPtr.Zero) throw new InvalidOperationException("Device is busy.");
            var device = Enumerate().Find(d => d.Id == deviceId);
            if (device == null) throw new InvalidOperationException("Selected alarm output is disconnected.");
            if (channels < 1 || channels > 2 || data.Length == 0 || rate <= 0)
                throw new ArgumentException("Expected mono or stereo audio.");

            var pcm = new short[data.Length];
            for (int i = 0; i < pcm.Length; i++)
                pcm[i] = (short)(ApplyGain(data[i], volume) * short.MaxValue);

            var format = new WaveFormat
            {
                Tag = 1, Channels = (ushort)channels, Rate = (uint)rate, Bits = 16,
                BlockAlign = (ushort)(channels * 2), BytesPerSecond = (uint)(rate * channels * 2)
            };
            Check(waveOutOpen(out var handle, device.Index, ref format, IntPtr.Zero, IntPtr.Zero, 0));
            _handle = handle;
            try
            {
                // Confirm the opened handle still refers to the chosen endpoint.
                Check(waveOutGetID(_handle, out uint current));
                if (InterfaceId(new UIntPtr(current)) != deviceId)
                    throw new InvalidOperationException("Alarm output changed while opening.");
                int bytes = checked(pcm.Length * 2);
                _samples = Marshal.AllocHGlobal(bytes);
                Marshal.Copy(pcm, 0, _samples, pcm.Length);
                _header = Marshal.AllocHGlobal((int)HeaderSize);
                Marshal.StructureToPtr(new Header { Data = _samples, Length = (uint)bytes }, _header, false);
                Check(waveOutPrepareHeader(_handle, _header, HeaderSize));
                _prepared = true;
                Check(waveOutWrite(_handle, _header, HeaderSize));
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            if (_handle == IntPtr.Zero) return;
            if (_prepared)
            {
                waveOutReset(_handle);
                // Never release memory still owned by the driver.
                if (waveOutUnprepareHeader(_handle, _header, HeaderSize) != 0) return;
                _prepared = false;
            }
            waveOutClose(_handle);
            Marshal.FreeHGlobal(_header);
            Marshal.FreeHGlobal(_samples);
            _handle = _header = _samples = IntPtr.Zero;
        }

        private static void Check(uint code)
        {
            if (code != 0) throw new InvalidOperationException($"Windows audio output error {code}.");
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct Caps
        {
            public ushort Manufacturer, Product;
            public uint Version;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
            public uint Formats;
            public ushort Channels, Reserved;
            public uint Support;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 2)]
        private struct WaveFormat
        {
            public ushort Tag, Channels;
            public uint Rate, BytesPerSecond;
            public ushort BlockAlign, Bits, Extra;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Header
        {
            public IntPtr Data;
            public uint Length, Recorded;
            public IntPtr User;
            public uint Flags, Loops;
            public IntPtr Next, Reserved;
        }

        private const string WinMM = "winmm.dll";
        [DllImport(WinMM)] private static extern uint waveOutGetNumDevs();
        [DllImport(WinMM, ExactSpelling = true)] private static extern uint waveOutGetDevCapsW(UIntPtr id, out Caps caps, uint size);
        [DllImport(WinMM, EntryPoint = "waveOutMessage")] private static extern uint QuerySize(UIntPtr index, uint message, out uint size, UIntPtr unused);
        [DllImport(WinMM, EntryPoint = "waveOutMessage")] private static extern uint QueryName(UIntPtr index, uint message, IntPtr buffer, UIntPtr size);
        [DllImport(WinMM)] private static extern uint waveOutOpen(out IntPtr handle, uint id, ref WaveFormat format, IntPtr callback, IntPtr instance, uint flags);
        [DllImport(WinMM)] private static extern uint waveOutGetID(IntPtr handle, out uint id);
        [DllImport(WinMM)] private static extern uint waveOutPrepareHeader(IntPtr handle, IntPtr header, uint size);
        [DllImport(WinMM)] private static extern uint waveOutWrite(IntPtr handle, IntPtr header, uint size);
        [DllImport(WinMM)] private static extern uint waveOutReset(IntPtr handle);
        [DllImport(WinMM)] private static extern uint waveOutUnprepareHeader(IntPtr handle, IntPtr header, uint size);
        [DllImport(WinMM)] private static extern uint waveOutClose(IntPtr handle);
    }
}

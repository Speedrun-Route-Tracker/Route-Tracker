using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Route_Plugin_Base.Utils
{
    /// <summary>
    ///  Reads memory of another process. Opens the process handle once and keeps it until disposed.
    /// </summary>
    public sealed unsafe partial class MemoryHandler : IDisposable
    {
        private const uint ProcessQueryInformation = 0x0400;
        private const uint ProcessVmRead = 0x0010;

        private readonly Process _process;
        private nint _handle;

        /// <summary>
        ///  Attach to a running process.
        /// </summary>
        /// <exception cref="Win32Exception">The process could not be opened (usually because the tracker is not running as administrator).</exception>
        public MemoryHandler(Process process)
        {
            _process = process;
            BaseAddress = process.MainModule?.BaseAddress
                ?? throw new InvalidOperationException($"Cannot read the main module of '{process.ProcessName}'.");

            _handle = OpenProcess(ProcessQueryInformation | ProcessVmRead, false, process.Id);
            if (_handle == 0)
                throw new Win32Exception(Marshal.GetLastWin32Error(), $"Cannot open process '{process.ProcessName}'.");

            // A 32 bit game running on 64 bit Windows uses 4 byte pointers, everything else uses the native size.
            bool isWow64 = false;
            if (Environment.Is64BitOperatingSystem)
                IsWow64Process(_handle, out isWow64);
            PointerSize = Environment.Is64BitOperatingSystem && !isWow64 ? 8 : 4;
        }

        /// <summary>Address the main module of the process is loaded at.</summary>
        public nint BaseAddress { get; }

        /// <summary>Pointer size of the target process, in bytes (4 or 8).</summary>
        public int PointerSize { get; }

        public int ProcessId => _process.Id;

        public bool IsProcessRunning
        {
            get
            {
                try { return !_process.HasExited; }
                catch { return false; }
            }
        }

        /// <summary>
        ///  Follow a pointer chain and read the final value. Each offset is added after dereferencing the pointer
        ///  found at the current address. Returns false when any read fails or a pointer in the chain is null.
        /// </summary>
        public bool TryRead<T>(nint address, ReadOnlySpan<int> offsets, int pointerSize, out T value) where T : unmanaged
        {
            value = default;

            foreach (int offset in offsets)
            {
                ulong pointer = 0;
                if (!ReadRaw(address, &pointer, pointerSize) || pointer == 0)
                    return false;
                address = (nint)pointer + offset;
            }

            T result;
            if (!ReadRaw(address, &result, sizeof(T)))
                return false;

            value = result;
            return true;
        }

        /// <summary>Same as <see cref="TryRead{T}"/> but returns <c>default</c> on failure.</summary>
        public T Read<T>(nint address, int[] offsets, int pointerSize) where T : unmanaged
            => TryRead(address, offsets, pointerSize, out T value) ? value : default;

        /// <summary>Same as <see cref="TryRead{T}"/> using the target's own pointer size.</summary>
        public T Read<T>(nint address, params int[] offsets) where T : unmanaged
            => TryRead(address, offsets, PointerSize, out T value) ? value : default;

        public short ReadInt16(nint address, params int[] offsets) => Read<short>(address, offsets);
        public ushort ReadUInt16(nint address, params int[] offsets) => Read<ushort>(address, offsets);
        public int ReadInt32(nint address, params int[] offsets) => Read<int>(address, offsets);
        public uint ReadUInt32(nint address, params int[] offsets) => Read<uint>(address, offsets);
        public long ReadInt64(nint address, params int[] offsets) => Read<long>(address, offsets);
        public ulong ReadUInt64(nint address, params int[] offsets) => Read<ulong>(address, offsets);
        public float ReadFloat(nint address, params int[] offsets) => Read<float>(address, offsets);
        public double ReadDouble(nint address, params int[] offsets) => Read<double>(address, offsets);

        private bool ReadRaw(nint address, void* buffer, int size)
        {
            if (_handle == 0)
                return false;
            return ReadProcessMemory(_handle, address, buffer, size, out nint bytesRead) && bytesRead == size;
        }

        public void Dispose()
        {
            if (_handle != 0)
            {
                CloseHandle(_handle);
                _handle = 0;
            }
            _process.Dispose();
        }

        [LibraryImport("kernel32.dll", SetLastError = true)]
        private static partial nint OpenProcess(uint dwDesiredAccess, [MarshalAs(UnmanagedType.Bool)] bool bInheritHandle, int dwProcessId);

        [LibraryImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static partial bool CloseHandle(nint hObject);

        [LibraryImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static partial bool IsWow64Process(nint hProcess, [MarshalAs(UnmanagedType.Bool)] out bool wow64Process);

        [LibraryImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static partial bool ReadProcessMemory(nint hProcess, nint lpBaseAddress, void* lpBuffer, nint nSize, out nint lpNumberOfBytesRead);
    }
}

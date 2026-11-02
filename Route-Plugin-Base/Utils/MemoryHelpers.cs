using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Route_Plugin_Base.Utils
{
    /// <summary>
    ///  The original (pre-rewrite) memory API, kept so plugins written against it, such as DeathHound's, still work.
    ///  New plugins can use either form: <c>new MemoryHandler(processId)</c> or <c>new MemoryHandler(process)</c>.
    /// </summary>
    public static partial class WindowsSyscalls
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool ReadProcessMemory(
            IntPtr hProcess,
            IntPtr lpBaseAddress,
            out byte[] lpBuffer,
            uint nSize,
            out uint lpNumberOfBytesRead
        );
    }

    public sealed unsafe partial class MemoryHandler
    {
        /// <summary>
        ///  Legacy constructor: attach to a process by id.
        /// </summary>
        public MemoryHandler(int processId) : this(Process.GetProcessById(processId)) { }

        /// <summary>The process this handler is attached to (legacy property).</summary>
        public Process Process => _process;

        /// <summary>
        ///  Legacy API: follow the pointer chain in <paramref name="offsets"/> and return <paramref name="size"/> raw bytes
        ///  from the final address. Returns an empty-filled buffer if any read in the chain fails.
        /// </summary>
        public byte[] ReadBytes(uint size, IntPtr address, params int[] offsets)
        {
            byte[] result = new byte[size];

            foreach (int offset in offsets)
            {
                ulong pointer = 0;
                if (!ReadRaw(address, &pointer, PointerSize) || pointer == 0)
                    return result;
                address = (nint)pointer + offset;
            }

            fixed (byte* p = result)
                ReadRaw(address, p, (int)size);
            return result;
        }

        /// <summary>Legacy API: read a struct of type <typeparamref name="T"/> at the end of a pointer chain.</summary>
        public T ReadStruct<T>(IntPtr address, params int[] offsets) where T : struct
        {
            int size = Marshal.SizeOf<T>();
            byte[] buffer = ReadBytes((uint)size, address, offsets);

            GCHandle handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
            try
            {
                return Marshal.PtrToStructure<T>(handle.AddrOfPinnedObject());
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to read structure of type {typeof(T).Name} at address {address:X}.", ex);
            }
            finally
            {
                handle.Free();
            }
        }
    }
}

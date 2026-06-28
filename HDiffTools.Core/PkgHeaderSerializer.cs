using System.Runtime.InteropServices;

namespace HDiffTools.Core;

public static class PkgHeaderSerializer
{
    public static byte[] ToBytes(PkgHeaderInfo header)
    {
        int size = Marshal.SizeOf(header);
        byte[] bytes = new byte[size];
        IntPtr ptr = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(header, ptr, true);
            Marshal.Copy(ptr, bytes, 0, size);
            return bytes;
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
    }
}

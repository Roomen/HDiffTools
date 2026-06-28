using System.Runtime.InteropServices;

namespace HDiffTools.Core;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct PkgHeaderInfo
{
    public uint magicNum;
    public uint pkgHeaderVersion;
    public uint pkgType;
    public uint pkgEncType;
    public uint pkgDataSize;
    public uint pkgDataCRC32;
    public uint patchFileSize;
    public uint oldFileSize;
    public uint oldFileCRC32;
    public uint newFileSize;
    public uint newFileCRC32;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
    public byte[] newFileInfo;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 48)]
    public byte[] userDefine;
    public uint pkgHeaderCRC32;

    public static PkgHeaderInfo Create()
    {
        return new PkgHeaderInfo
        {
            magicNum = 0x6b636553,
            newFileInfo = new byte[32],
            userDefine = new byte[48]
        };
    }
}

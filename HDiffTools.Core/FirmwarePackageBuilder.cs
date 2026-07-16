using System.Text;

namespace HDiffTools.Core;

public sealed class FirmwarePackageBuilder
{
    public FirmwarePackageResult Build(FirmwarePackageOptions options)
    {
        if (!File.Exists(options.NewFirmwarePath))
        {
            throw new FileNotFoundException("请选择新固件", options.NewFirmwarePath);
        }

        string workDir = Path.GetDirectoryName(options.NewFirmwarePath)
            ?? throw new InvalidOperationException("无法确定输出目录");
        string toolDirectory = string.IsNullOrWhiteSpace(options.ToolDirectory) ? AppContext.BaseDirectory : options.ToolDirectory;
        using HdiffiRunner runner = new HdiffiRunner(toolDirectory);
        bool toolReady = false;
        void EnsureToolReady()
        {
            if (toolReady)
            {
                return;
            }

            runner.EnsureAvailable(options.ValidateHdiffiVersion);
            toolReady = true;
        }

        FirmwareNameInfo newInfo = FirmwareNameInfo.FromPath(options.NewFirmwarePath, "Ver", "0");
        FirmwareNameInfo oldInfo = File.Exists(options.OldFirmwarePath)
            ? FirmwareNameInfo.FromPath(options.OldFirmwarePath!, "OldVer", "0")
            : new FirmwareNameInfo("Old", "0");

        List<string> outputs = new List<string>();
        List<string> messages = new List<string>();

        if (options.GenerateOrigin)
        {
            string originOut = Path.Combine(workDir, $"{newInfo.Version}_{newInfo.Timestamp}_Origin.bin");
            PackFile(options.NewFirmwarePath, originOut, 1, options.UserDefine);
            outputs.Add(originOut);
            messages.Add("成功: 原始固件 -> " + Path.GetFileName(originOut));
        }

        if (options.GenerateCompressed)
        {
            TemporaryEmbeddedFile? embeddedBlank = null;
            try
            {
                string blankFile;
                if (string.IsNullOrWhiteSpace(options.BlankFilePath))
                {
                    embeddedBlank = TemporaryEmbeddedFile.Create("HDiffTools.Core.Resources.BLANK.bin", "BLANK.bin");
                    blankFile = embeddedBlank.FilePath;
                    messages.Add("使用内置 BLANK.bin");
                }
                else
                {
                    blankFile = options.BlankFilePath;
                }

                if (File.Exists(blankFile))
                {
                    string compOut = Path.Combine(workDir, $"{newInfo.Version}_{newInfo.Timestamp}_comp.bin");
                    string tmpOut = compOut + ".tmp";
                    EnsureToolReady();
                    runner.CreatePatch(blankFile, options.NewFirmwarePath, tmpOut);
                    PackFile(tmpOut, compOut, 2, options.UserDefine, blankFile, options.NewFirmwarePath);
                    outputs.Add(compOut);
                    messages.Add("成功: 压缩固件 -> " + Path.GetFileName(compOut));
                }
                else
                {
                    messages.Add("跳过压缩: 未找到 " + blankFile);
                }
            }
            finally
            {
                embeddedBlank?.Dispose();
            }
        }

        if (options.GenerateBidirectionalDiff && File.Exists(options.OldFirmwarePath))
        {
            string oldPath = options.OldFirmwarePath!;

            string diffOutA = Path.Combine(workDir, $"{oldInfo.Version}_{oldInfo.Timestamp}_to_{newInfo.Version}_{newInfo.Timestamp}.bin");
            messages.Add($"开始生成差分 [旧->新]: {oldInfo.Version} -> {newInfo.Version}");
            EnsureToolReady();
            runner.CreatePatch(oldPath, options.NewFirmwarePath, diffOutA + ".tmp");
            PackFile(diffOutA + ".tmp", diffOutA, 3, options.UserDefine, oldPath, options.NewFirmwarePath);
            outputs.Add(diffOutA);
            messages.Add("成功: " + Path.GetFileName(diffOutA));

            string diffOutB = Path.Combine(workDir, $"{newInfo.Version}_{newInfo.Timestamp}_to_{oldInfo.Version}_{oldInfo.Timestamp}.bin");
            messages.Add($"开始生成差分 [新->旧]: {newInfo.Version} -> {oldInfo.Version}");
            runner.CreatePatch(options.NewFirmwarePath, oldPath, diffOutB + ".tmp");
            PackFile(diffOutB + ".tmp", diffOutB, 3, options.UserDefine, options.NewFirmwarePath, oldPath);
            outputs.Add(diffOutB);
            messages.Add("成功: " + Path.GetFileName(diffOutB));
        }

        return new FirmwarePackageResult(outputs, messages);
    }

    private static void PackFile(string src, string dst, uint type, string? userDefine, string? oldFile = null, string? newFile = null)
    {
        PkgHeaderInfo header = PkgHeaderInfo.Create();
        byte[] data = File.ReadAllBytes(src);
        byte[] infoRef = File.ReadAllBytes(newFile ?? src);

        header.pkgType = type;
        header.pkgDataSize = (uint)data.Length;
        header.patchFileSize = header.pkgDataSize;
        header.pkgDataCRC32 = Crc32.Calculate(data);
        header.newFileSize = (uint)infoRef.Length;
        header.newFileCRC32 = Crc32.Calculate(infoRef);

        if (infoRef.Length > 0x4020)
        {
            Array.Copy(infoRef, 0x4000, header.newFileInfo, 0, 32);
        }

        byte[] userDefineBytes = Encoding.UTF8.GetBytes(userDefine ?? string.Empty);
        Array.Copy(userDefineBytes, 0, header.userDefine, 0, Math.Min(userDefineBytes.Length, 48));

        if (oldFile != null && File.Exists(oldFile))
        {
            byte[] oldData = File.ReadAllBytes(oldFile);
            header.oldFileSize = (uint)oldData.Length;
            header.oldFileCRC32 = Crc32.Calculate(oldData);
        }

        byte[] rawHeader = PkgHeaderSerializer.ToBytes(header);
        header.pkgHeaderCRC32 = Crc32.Calculate(rawHeader.Take(124).ToArray());

        using (FileStream fs = new FileStream(dst, FileMode.Create))
        {
            byte[] finalHeader = PkgHeaderSerializer.ToBytes(header);
            fs.Write(finalHeader, 0, finalHeader.Length);
            fs.Write(data, 0, data.Length);
        }

        if (src.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
        {
            File.Delete(src);
        }
    }
}

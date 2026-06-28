namespace HDiffTools.Core;

public sealed class FirmwarePackageOptions
{
    public required string NewFirmwarePath { get; init; }
    public string? OldFirmwarePath { get; init; }
    public string? BlankFilePath { get; init; }
    public string? UserDefine { get; init; }
    public bool GenerateOrigin { get; init; }
    public bool GenerateCompressed { get; init; } = true;
    public bool GenerateBidirectionalDiff { get; init; } = true;
    public string? ToolDirectory { get; init; }
    public bool ValidateHdiffiVersion { get; init; } = true;
}

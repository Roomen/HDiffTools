namespace HDiffTools.Core;

public readonly record struct FirmwareNameInfo(string Version, string Timestamp)
{
    public static FirmwareNameInfo FromPath(string path, string fallbackVersion, string fallbackTimestamp)
    {
        string fileName = Path.GetFileNameWithoutExtension(path);
        string[] parts = fileName.Split('_');
        string version = parts.Length > 0 && !string.IsNullOrWhiteSpace(parts[0]) ? parts[0] : fallbackVersion;
        string timestamp = parts.Length > 1 && !string.IsNullOrWhiteSpace(parts[1]) ? parts[1] : fallbackTimestamp;
        return new FirmwareNameInfo(version, timestamp);
    }
}

namespace HDiffTools.Core;

public sealed class FirmwarePackageResult
{
    public FirmwarePackageResult(IReadOnlyList<string> outputFiles, IReadOnlyList<string> messages)
    {
        OutputFiles = outputFiles;
        Messages = messages;
    }

    public IReadOnlyList<string> OutputFiles { get; }
    public IReadOnlyList<string> Messages { get; }
}

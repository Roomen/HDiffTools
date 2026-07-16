using System.Diagnostics;

namespace HDiffTools.Core;

public sealed class HdiffiRunner : IDisposable
{
    public const string RequiredVersion = "HPatchLite::hdiffi v0.4.3";
    private const string WindowsResourceName = "HDiffTools.Core.Resources.hdiffi.exe";

    private readonly string configuredExecutablePath;
    private TemporaryEmbeddedFile? embeddedExecutable;

    public HdiffiRunner(string? toolDirectory)
    {
        string baseDir = string.IsNullOrWhiteSpace(toolDirectory) ? AppContext.BaseDirectory : toolDirectory;
        string executableName = OperatingSystem.IsWindows() ? "hdiffi.exe" : "hdiffi";
        configuredExecutablePath = Path.Combine(baseDir, executableName);
    }

    public string ExecutablePath => ResolveExecutablePath();

    public void EnsureAvailable(bool validateVersion)
    {
        string executablePath = ResolveExecutablePath();
        if (!File.Exists(executablePath))
        {
            throw new FileNotFoundException("缺失工具", executablePath);
        }

        if (!validateVersion)
        {
            return;
        }

        string version = RunAndCapture("-v");
        if (!version.Contains(RequiredVersion, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"hdiffi 版本不匹配。要求: {RequiredVersion}; 实际: {version.Trim()}");
        }
    }

    public void CreatePatch(string oldFile, string newFile, string outputFile)
    {
        string args = $"-c-tuz-1024 -f {Quote(oldFile)} {Quote(newFile)} {Quote(outputFile)}";
        Run(args);
    }

    private void Run(string arguments)
    {
        using Process process = StartProcess(arguments, redirectOutput: false);
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"hdiffi 执行失败，退出码: {process.ExitCode}");
        }
    }

    private string RunAndCapture(string arguments)
    {
        using Process process = StartProcess(arguments, redirectOutput: true);
        string output = process.StandardOutput.ReadToEnd();
        string error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"hdiffi 执行失败，退出码: {process.ExitCode}; {error}");
        }

        return output + error;
    }

    private Process StartProcess(string arguments, bool redirectOutput)
    {
        string executablePath = ResolveExecutablePath();
        ProcessStartInfo psi = new ProcessStartInfo(executablePath, arguments)
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = redirectOutput,
            RedirectStandardError = redirectOutput
        };

        Process? process = Process.Start(psi);
        return process ?? throw new InvalidOperationException("无法启动 hdiffi");
    }

    private static string Quote(string value)
    {
        return "\"" + value.Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";
    }

    private string ResolveExecutablePath()
    {
        if (File.Exists(configuredExecutablePath) || !OperatingSystem.IsWindows())
        {
            return configuredExecutablePath;
        }

        embeddedExecutable ??= TemporaryEmbeddedFile.Create(WindowsResourceName, "hdiffi.exe");
        return embeddedExecutable.FilePath;
    }

    public void Dispose()
    {
        embeddedExecutable?.Dispose();
    }
}

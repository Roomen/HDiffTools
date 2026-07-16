using System.Reflection;

namespace HDiffTools.Core;

internal sealed class TemporaryEmbeddedFile : IDisposable
{
    private readonly string directoryPath;

    private TemporaryEmbeddedFile(string directoryPath, string filePath)
    {
        this.directoryPath = directoryPath;
        FilePath = filePath;
    }

    public string FilePath { get; }

    public static TemporaryEmbeddedFile Create(string resourceName, string fileName)
    {
        Assembly assembly = typeof(TemporaryEmbeddedFile).Assembly;
        using Stream resource = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException("缺失内置资源: " + resourceName);

        string directoryPath = Path.Combine(Path.GetTempPath(), "HDiffTools", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directoryPath);
        string filePath = Path.Combine(directoryPath, fileName);

        try
        {
            using FileStream output = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            resource.CopyTo(output);
            return new TemporaryEmbeddedFile(directoryPath, filePath);
        }
        catch
        {
            TryDeleteDirectory(directoryPath);
            throw;
        }
    }

    public void Dispose()
    {
        TryDeleteDirectory(directoryPath);
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            Directory.Delete(path, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}

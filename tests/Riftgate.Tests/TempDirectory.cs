using System.IO;

namespace Riftgate.Tests;

/// <summary>
/// Ein leerer temporärer Ordner pro Test. Wird am Ende des Tests samt Inhalt gelöscht.
/// </summary>
internal sealed class TempDirectory : IDisposable
{
    public TempDirectory()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "RiftgateTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
            // Aufräumen ist nicht kritisch
        }
    }
}

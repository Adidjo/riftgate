using System.IO;
using System.Text;

namespace Riftgate.Services;

/// <summary>
/// Schreibt Dateien "atomar": Erst eine temporäre Datei vollständig schreiben, dann in einem
/// Schritt ersetzen. Stürzt die App oder der PC mitten im Schreiben ab, bleibt die alte Datei heil.
/// </summary>
internal static class AtomicFile
{
    public static void WriteAllText(string path, string content)
    {
        var tempPath = path + ".tmp";

        using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
        using (var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
        {
            writer.Write(content);
            writer.Flush();

            // Sicherstellen, dass die Daten wirklich auf der Platte sind, nicht nur im Cache
            stream.Flush(flushToDisk: true);
        }

        // Ersetzt die Zieldatei in einem Schritt (unter Windows MoveFileEx mit REPLACE_EXISTING)
        File.Move(tempPath, path, overwrite: true);
    }
}

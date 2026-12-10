using System.Globalization;
using System.IO;
using System.Text;

namespace Riftgate.Services;

/// <summary>
/// Einfaches Datei-Log ohne zusätzliche Pakete: eine Datei pro Tag in %AppData%\Riftgate\logs,
/// ältere Dateien werden nach <see cref="KeepDays"/> Tagen gelöscht.
/// </summary>
/// <remarks>
/// <b>Niemals Passwörter loggen</b> – auch nicht teilweise oder verschlüsselt.
/// Host, Port und Benutzername dürfen ins Log, damit Verbindungsfehler nachvollziehbar sind.
/// Das Log ist erst nach <see cref="Initialize"/> aktiv (in Tests bleibt es aus).
/// Fehler beim Schreiben werden verschluckt: Das Log darf die App nie zum Absturz bringen.
/// </remarks>
public static class Log
{
    /// <summary>So viele Tage bleiben Logdateien erhalten.</summary>
    public const int KeepDays = 14;

    private static readonly Lock Gate = new();
    private static string? _directory;

    /// <summary>Ordner mit den Logdateien oder null, solange das Log nicht aktiv ist.</summary>
    public static string? Directory => _directory;

    /// <summary>Aktiviert das Log im angegebenen Ordner und räumt alte Dateien auf.</summary>
    public static void Initialize(string directory)
    {
        _directory = directory;
        try
        {
            System.IO.Directory.CreateDirectory(directory);
            var limit = DateTime.Now.AddDays(-KeepDays);
            foreach (var file in System.IO.Directory.EnumerateFiles(directory, "riftgate-*.log"))
            {
                if (File.GetLastWriteTime(file) < limit)
                {
                    File.Delete(file);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Aufräumen ist nicht wichtig genug, um den Start zu stören
        }
    }

    public static void Info(string message) => Write("INFO ", message, null);

    public static void Warn(string message, Exception? exception = null) => Write("WARN ", message, exception);

    public static void Error(string message, Exception? exception = null) => Write("ERROR", message, exception);

    private static void Write(string level, string message, Exception? exception)
    {
        var directory = _directory;
        if (directory is null)
        {
            return;
        }

        var line = new StringBuilder()
            .Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture))
            .Append(' ').Append(level).Append(' ').Append(message);
        if (exception is not null)
        {
            line.AppendLine().Append(exception);
        }

        line.AppendLine();

        try
        {
            var path = Path.Combine(directory, $"riftgate-{DateTime.Now:yyyyMMdd}.log");
            lock (Gate)
            {
                File.AppendAllText(path, line.ToString(), Encoding.UTF8);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Log-Fehler bewusst ignorieren (z. B. Datei kurz gesperrt)
        }
    }
}

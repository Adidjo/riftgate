using System.IO;

namespace Riftgate.Services;

/// <summary>
/// Wo die App ihre Dateien ablegt.
/// </summary>
public static class AppPaths
{
    /// <summary>
    /// Datenordner der installierten Version: %AppData%\Riftgate.
    /// (Die portable Version legt ihre Daten ab Phase 6 neben die EXE.)
    /// </summary>
    public static string DataDirectory { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Riftgate");
}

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

    /// <summary>
    /// Lokaler Zwischenspeicher, der nicht mit dem Benutzerprofil wandern soll:
    /// %LocalAppData%\Riftgate (z. B. Arbeitsordner der Terminal-Anzeige WebView2).
    /// </summary>
    public static string LocalCacheDirectory { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Riftgate");
}

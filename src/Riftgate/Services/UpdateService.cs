using Velopack;
using Velopack.Sources;

namespace Riftgate.Services;

/// <summary>Ergebnis einer Update-Prüfung.</summary>
public enum UpdateCheckResult
{
    /// <summary>Riftgate ist aktuell.</summary>
    UpToDate,

    /// <summary>Eine neuere Version steht bereit.</summary>
    Available,

    /// <summary>Nicht installiert (z. B. aus Visual Studio gestartet): Updates gehen nur bei installierter App.</summary>
    NotInstalled,

    /// <summary>Prüfung fehlgeschlagen (z. B. kein Internet). Details stehen im Log.</summary>
    Failed,
}

/// <summary>Sucht nach Updates und installiert sie (für Tests austauschbar).</summary>
public interface IUpdateService
{
    /// <summary>Neueste verfügbare Version (z. B. "1.2.0"), nachdem <see cref="CheckAsync"/> sie gefunden hat.</summary>
    string? AvailableVersion { get; }

    /// <summary>Fragt GitHub, ob es eine neuere Version gibt. Wirft nie, Fehler werden geloggt.</summary>
    Task<UpdateCheckResult> CheckAsync();

    /// <summary>
    /// Lädt das gefundene Update herunter, beendet Riftgate, installiert und startet neu.
    /// Kehrt nur zurück, wenn etwas schiefgeht (dann false, Details im Log).
    /// </summary>
    Task<bool> DownloadAndRestartAsync();
}

/// <summary>
/// Updates über Velopack aus den GitHub Releases von Riftgate.
/// </summary>
/// <remarks>
/// Das ist die einzige Stelle, an der Riftgate von sich aus ins Internet geht (keine Telemetrie):
/// Es wird nur die Liste der Releases auf GitHub abgerufen, es werden keine Daten gesendet.
/// x64 und ARM64 haben je einen eigenen Kanal ("win-x64", "win-arm64"); Velopack nimmt automatisch
/// den Kanal, mit dem die installierte Version gepackt wurde.
/// </remarks>
public sealed class VelopackUpdateService : IUpdateService
{
    /// <summary>Öffentliches GitHub-Repository mit den Releases.</summary>
    public const string RepositoryUrl = "https://github.com/Adidjo/riftgate";

    private readonly Action _beforeRestart;
    private readonly UpdateManager _manager = new(new GithubSource(RepositoryUrl, accessToken: null, prerelease: false));
    private UpdateInfo? _update;

    /// <param name="beforeRestart">Wird direkt vor dem Neustart aufgerufen (Einstellungen speichern, Sitzungen trennen).</param>
    public VelopackUpdateService(Action beforeRestart)
    {
        _beforeRestart = beforeRestart;
    }

    public string? AvailableVersion => _update?.TargetFullRelease.Version.ToString();

    public async Task<UpdateCheckResult> CheckAsync()
    {
        if (!_manager.IsInstalled)
        {
            Log.Info("Update-Prüfung übersprungen: Riftgate ist nicht installiert (Entwicklungsversion)");
            return UpdateCheckResult.NotInstalled;
        }

        try
        {
            _update = await _manager.CheckForUpdatesAsync();
            if (_update is null)
            {
                Log.Info($"Update-Prüfung: aktuell ({_manager.CurrentVersion})");
                return UpdateCheckResult.UpToDate;
            }

            Log.Info($"Update-Prüfung: Version {AvailableVersion} verfügbar (installiert: {_manager.CurrentVersion})");
            return UpdateCheckResult.Available;
        }
        catch (Exception ex)
        {
            // Kein Internet, GitHub nicht erreichbar usw.: nie abstürzen, nur loggen
            Log.Warn("Update-Prüfung fehlgeschlagen", ex);
            return UpdateCheckResult.Failed;
        }
    }

    public async Task<bool> DownloadAndRestartAsync()
    {
        if (_update is null)
        {
            return false;
        }

        try
        {
            await _manager.DownloadUpdatesAsync(_update);
            Log.Info($"Update {AvailableVersion} heruntergeladen, Riftgate wird neu gestartet");
            _beforeRestart();
            _manager.ApplyUpdatesAndRestart(_update.TargetFullRelease);
            return true;
        }
        catch (Exception ex)
        {
            Log.Warn("Update konnte nicht installiert werden", ex);
            return false;
        }
    }
}

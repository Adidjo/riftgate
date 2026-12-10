using System.IO;
using System.Windows;
using System.Windows.Media;
using Riftgate.Services;
using Riftgate.ViewModels;
using Riftgate.Views;
using Wpf.Ui.Appearance;

namespace Riftgate;

/// <summary>
/// Die WPF-Anwendung. Richtet beim Start das Theme ein, lädt Verbindungen und Einstellungen
/// und öffnet das Hauptfenster.
/// </summary>
public partial class App : Application
{
    private readonly DialogService _dialogs = new();
    private SettingsService? _settingsService;
    private AppSettings _settings = new();
    private MainViewModel? _viewModel;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Akzentfarbe von WPF-UI auf unser Violett-Blau setzen (wirkt z. B. auf "Primary"-Buttons)
        var accent = (Color)FindResource("AccentColor");
        ApplicationAccentColorManager.Apply(accent, ApplicationTheme.Dark);

        // Verbindungen laden (bei kaputter Datei wird automatisch ein Backup verwendet)
        var store = new ConnectionStore(AppPaths.DataDirectory);
        var loadResult = store.Load();

        // Einstellungen laden (Seitenleiste, aufgeklappte Ordner)
        _settingsService = new SettingsService(AppPaths.DataDirectory);
        _settings = _settingsService.Load();

        // Nach jeder Änderung im Baum wird sofort gespeichert
        _viewModel = new MainViewModel(loadResult.Items, _dialogs, items => store.Save(items));
        _viewModel.ApplySettings(_settings);

        MainWindow = new MainWindow(_viewModel);
        MainWindow.Closing += (_, _) => SaveSettings();
        MainWindow.Show();

        ShowLoadNotices(loadResult);
    }

    /// <summary>Speichert Breite/Zustand der Seitenleiste und die aufgeklappten Ordner.</summary>
    private void SaveSettings()
    {
        if (_viewModel is null || _settingsService is null)
        {
            return;
        }

        try
        {
            _viewModel.WriteSettings(_settings);
            _settingsService.Save(_settings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Einstellungen sind nicht kritisch: Beim Beenden nicht mit einer Fehlermeldung stören.
            // Ab Phase 3 wird so etwas ins Log geschrieben.
        }
    }

    /// <summary>
    /// Erklärt dem Benutzer beim Start einmal verständlich, falls beim Laden etwas nicht in Ordnung war.
    /// (Die Texte wandern in Phase 5 in die Sprachdateien.)
    /// </summary>
    private void ShowLoadNotices(ConnectionLoadResult result)
    {
        var fileMessage = result.Status switch
        {
            ConnectionLoadStatus.RestoredFromBackup =>
                "Die Verbindungsdatei war beschädigt. Riftgate hat die letzte lesbare Sicherung wiederhergestellt. " +
                "Änderungen seit dieser Sicherung fehlen eventuell.\n\n" +
                $"Die beschädigte Datei wurde aufbewahrt:\n{result.BrokenFilePath}",
            ConnectionLoadStatus.Unreadable =>
                "Die Verbindungsdatei ist beschädigt, und es gibt keine lesbare Sicherung. Riftgate startet deshalb leer.\n\n" +
                $"Die beschädigte Datei wurde aufbewahrt:\n{result.BrokenFilePath}",
            _ => null,
        };

        if (fileMessage is not null)
        {
            _dialogs.ShowMessage("Verbindungsdatei beschädigt", fileMessage);
        }

        if (result.UnreadablePasswordCount > 0)
        {
            var count = result.UnreadablePasswordCount;
            _dialogs.ShowMessage(
                "Passwörter neu eingeben",
                $"{(count == 1 ? "Bei 1 Verbindung kann" : $"Bei {count} Verbindungen kann")} das gespeicherte Passwort " +
                "auf diesem PC nicht gelesen werden.\n\n" +
                "Das passiert, wenn die Daten von einem anderen PC oder Benutzerkonto stammen: Windows schützt die " +
                "Passwörter so, dass nur das ursprüngliche Konto sie lesen kann.\n\n" +
                "Die betroffenen Verbindungen sind im Baum mit einem gelben Warnzeichen markiert. " +
                "Rechtsklick → „Passwort neu eingeben“.\n\n" +
                "Tipp für den nächsten Umzug: Den Export mit Master-Passwort verwenden (folgt in einer späteren Version).");
        }
    }
}

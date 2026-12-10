using System.Globalization;
using System.IO;
using System.Windows;
using Riftgate.Resources;
using Riftgate.Services;
using Riftgate.ViewModels;
using Riftgate.Views;

namespace Riftgate;

/// <summary>
/// Die WPF-Anwendung. Startet das Log, richtet das Theme ein, lädt Verbindungen und Einstellungen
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

        // Log und globale Fehlerbehandlung zuerst, damit auch Startfehler festgehalten werden
        Log.Initialize(Path.Combine(AppPaths.DataDirectory, "logs"));
        Log.Info($"Riftgate {typeof(App).Assembly.GetName().Version} gestartet, Windows {Environment.OSVersion.Version}");
        RegisterGlobalErrorHandlers();

        // Einstellungen zuerst laden: Die Sprache muss feststehen, bevor irgendein Text erscheint
        _settingsService = new SettingsService(AppPaths.DataDirectory);
        _settings = _settingsService.Load();
        LanguageService.Apply(_settings.Language);

        // Verbindungen laden (bei kaputter Datei wird automatisch ein Backup verwendet)
        var store = new ConnectionStore(AppPaths.DataDirectory);
        var loadResult = store.Load();

        // Nach jeder Änderung im Baum wird sofort gespeichert
        _viewModel = new MainViewModel(loadResult.Items, _dialogs, items => store.Save(items));
        _viewModel.ApplySettings(_settings);

        // Design (Hell/Dunkel) anwenden, bevor das Fenster erscheint, und bei jedem Wechsel sofort umschalten.
        // Setzt auch die Akzentfarbe von WPF-UI auf unser Violett-Blau.
        ThemeService.Apply(_viewModel.Theme);
        _viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainViewModel.Theme))
            {
                ThemeService.Apply(_viewModel.Theme);

                // Sofort speichern, damit die Wahl auch erhalten bleibt, wenn die App nicht normal beendet wird
                SaveSettings();
            }
            else if (args.PropertyName is nameof(MainViewModel.Language) or nameof(MainViewModel.CheckForUpdatesOnStart))
            {
                SaveSettings();
            }
        };
        _viewModel.RestartRequested += (_, _) => Restart();

        // Updates über GitHub Releases (Velopack). Vor dem Neustart für ein Update wie beim normalen
        // Beenden: Einstellungen speichern und alle Sitzungen sauber trennen.
        _viewModel.UseUpdateService(new VelopackUpdateService(() =>
        {
            SaveSettings();
            _viewModel.CloseAllTabs();
        }));

        MainWindow = new MainWindow(_viewModel);
        MainWindow.Closing += (_, _) =>
        {
            SaveSettings();

            // Alle Sitzungen sauber trennen, bevor das Fenster verschwindet
            _viewModel.CloseAllTabs();
            Log.Info("Riftgate beendet");
        };
        MainWindow.Show();

        ShowLoadNotices(loadResult);

        // Erst nach dem Anzeigen und still im Hintergrund: Der Start wird dadurch nicht langsamer
        _ = _viewModel.CheckForUpdatesInBackgroundAsync();
    }

    /// <summary>
    /// Startet Riftgate neu (z. B. nach einem Sprachwechsel): neue Instanz starten, diese beenden.
    /// Beim Beenden werden wie immer die Einstellungen gespeichert und alle Sitzungen getrennt.
    /// </summary>
    private void Restart()
    {
        var exe = Environment.ProcessPath;
        if (exe is null)
        {
            Log.Warn("Neustart nicht möglich: Pfad der App unbekannt");
            return;
        }

        SaveSettings();
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe) { UseShellExecute = false })?.Dispose();
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException)
        {
            Log.Error("Neustart fehlgeschlagen", ex);
            return;
        }

        Log.Info("Neustart");
        MainWindow?.Close();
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
            // Einstellungen sind nicht kritisch: Beim Beenden nicht mit einer Fehlermeldung stören, nur loggen
            Log.Warn("Einstellungen konnten nicht gespeichert werden", ex);
        }
    }

    /// <summary>
    /// Fängt Fehler ab, die sonst die App beenden würden: loggen und (wenn möglich) weiterlaufen.
    /// </summary>
    private void RegisterGlobalErrorHandlers()
    {
        // Fehler im UI-Thread: loggen, verständlich melden, App läuft weiter
        DispatcherUnhandledException += (_, args) =>
        {
            Log.Error("Unerwarteter Fehler", args.Exception);
            args.Handled = true;
            try
            {
                _dialogs.ShowMessage(
                    Strings.App_UnexpectedErrorTitle,
                    string.Format(CultureInfo.CurrentCulture, Strings.App_UnexpectedErrorMessage, Log.Directory));
            }
            catch (Exception dialogError)
            {
                Log.Error("Fehlermeldung konnte nicht angezeigt werden", dialogError);
            }
        };

        // Fehler in anderen Threads: hier lässt sich das Beenden nicht verhindern, aber der Grund landet im Log
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            Log.Error("Schwerer Fehler, die App wird beendet", args.ExceptionObject as Exception);

        // Nicht beobachtete Fehler in Tasks: nur loggen
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Log.Error("Unbeobachteter Fehler in einer Hintergrundaufgabe", args.Exception);
            args.SetObserved();
        };
    }

    /// <summary>
    /// Erklärt dem Benutzer beim Start einmal verständlich, falls beim Laden etwas nicht in Ordnung war.
    /// </summary>
    private void ShowLoadNotices(ConnectionLoadResult result)
    {
        var fileMessage = result.Status switch
        {
            ConnectionLoadStatus.RestoredFromBackup =>
                string.Format(CultureInfo.CurrentCulture, Strings.App_FileRestoredFromBackup, result.BrokenFilePath),
            ConnectionLoadStatus.Unreadable =>
                string.Format(CultureInfo.CurrentCulture, Strings.App_FileUnreadable, result.BrokenFilePath),
            _ => null,
        };

        if (fileMessage is not null)
        {
            _dialogs.ShowMessage(Strings.App_FileDamagedTitle, fileMessage);
        }

        if (result.UnreadablePasswordCount > 0)
        {
            // Einzahl und Mehrzahl sind eigene Texte, weil sich der ganze erste Satz ändert
            var count = result.UnreadablePasswordCount;
            var firstSentence = count == 1
                ? Strings.App_UnreadablePasswordsOne
                : string.Format(CultureInfo.CurrentCulture, Strings.App_UnreadablePasswordsMany, count);
            _dialogs.ShowMessage(
                Strings.App_UnreadablePasswordsTitle,
                string.Format(CultureInfo.CurrentCulture, Strings.App_UnreadablePasswordsMessage, firstSentence));
        }
    }
}

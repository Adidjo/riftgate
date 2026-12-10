using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Riftgate.Resources;
using Riftgate.Services;

namespace Riftgate.ViewModels;

/// <summary>
/// ViewModel des Einstellungsfensters. Änderungen wirken sofort (kein OK/Abbrechen):
/// Das Design wird direkt im <see cref="MainViewModel"/> gesetzt und dort gespeichert.
/// </summary>
public sealed class SettingsViewModel : ObservableObject
{
    private readonly MainViewModel _main;

    public SettingsViewModel(MainViewModel main)
    {
        _main = main;
        _main.PropertyChanged += Main_PropertyChanged;
    }

    /// <summary>"Exportieren …" (Daten &amp; Umzug).</summary>
    public IAsyncRelayCommand ExportCommand => _main.ExportConnectionsCommand;

    /// <summary>"Importieren …" (Daten &amp; Umzug).</summary>
    public IAsyncRelayCommand ImportCommand => _main.ImportConnectionsCommand;

    /// <summary>"Beim Start nach Updates suchen" (wird sofort gespeichert).</summary>
    public bool CheckForUpdatesOnStart
    {
        get => _main.CheckForUpdatesOnStart;
        set => _main.CheckForUpdatesOnStart = value;
    }

    /// <summary>"Jetzt nach Updates suchen".</summary>
    public IAsyncRelayCommand CheckForUpdatesCommand => _main.CheckForUpdatesCommand;

    /// <summary>Versionsanzeige, z. B. "Riftgate 0.1.0".</summary>
    public string VersionText => _main.VersionText;

    /// <summary>Auswahlliste der Sprachen. Die Namen der Sprachen stehen immer in der eigenen Sprache.</summary>
    public IReadOnlyList<LanguageOption> Languages { get; } =
    [
        new(null, Strings.Settings_LanguageWindows),
        new(LanguageService.German, "Deutsch"),
        new(LanguageService.English, "English"),
    ];

    /// <summary>Gewählte Sprache. Wird sofort gespeichert, wirkt aber erst nach einem Neustart.</summary>
    public LanguageOption SelectedLanguage
    {
        get => Languages.First(l => l.Code == _main.Language);
        set
        {
            if (value is not null)
            {
                _main.Language = value.Code;
            }
        }
    }

    /// <summary>True, wenn für die gewählte Sprache ein Neustart nötig ist (Hinweis und Knopf zeigen).</summary>
    public bool IsRestartRequired => _main.IsRestartRequired;

    /// <summary>Startet die App neu, damit die neue Sprache gilt.</summary>
    public void Restart() => _main.RequestRestart();

    // Je ein bool pro Design, weil sich RadioButtons so am einfachsten binden lassen

    public bool IsDark
    {
        get => _main.Theme == AppTheme.Dark;
        set => SetTheme(AppTheme.Dark, value);
    }

    public bool IsLight
    {
        get => _main.Theme == AppTheme.Light;
        set => SetTheme(AppTheme.Light, value);
    }

    public bool IsSystemTheme
    {
        get => _main.Theme == AppTheme.System;
        set => SetTheme(AppTheme.System, value);
    }

    /// <summary>Beim Schliessen des Fensters aufrufen, damit keine Ereignis-Verknüpfung übrig bleibt.</summary>
    public void Detach() => _main.PropertyChanged -= Main_PropertyChanged;

    private void SetTheme(AppTheme theme, bool selected)
    {
        // RadioButtons melden auch das Abwählen (false); nur das Auswählen zählt
        if (selected)
        {
            _main.Theme = theme;
        }
    }

    private void Main_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Wird das Design anders umgeschaltet (z. B. Sonnen-Knopf), die Auswahl hier nachführen
        if (e.PropertyName == nameof(MainViewModel.Theme))
        {
            OnPropertyChanged(nameof(IsDark));
            OnPropertyChanged(nameof(IsLight));
            OnPropertyChanged(nameof(IsSystemTheme));
        }
        else if (e.PropertyName == nameof(MainViewModel.Language))
        {
            OnPropertyChanged(nameof(SelectedLanguage));
            OnPropertyChanged(nameof(IsRestartRequired));
        }
    }
}

/// <summary>Ein Eintrag der Sprachauswahl. Code null bedeutet "wie Windows".</summary>
public sealed record LanguageOption(string? Code, string DisplayName);

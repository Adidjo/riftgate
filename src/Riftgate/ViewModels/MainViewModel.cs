using System.Collections.ObjectModel;
using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Riftgate.Models;

namespace Riftgate.ViewModels;

/// <summary>
/// ViewModel des Hauptfensters: Verbindungsbaum, Seitenleiste, offene Tabs und Statusleiste.
/// </summary>
public sealed partial class MainViewModel : ObservableObject
{
    /// <summary>Standardbreite der aufgeklappten Seitenleiste in Pixeln.</summary>
    public const double DefaultSidebarWidth = 300;

    public MainViewModel(IEnumerable<FolderNode> rootFolders)
    {
        foreach (var folder in rootFolders)
        {
            RootFolders.Add(new FolderItemViewModel(folder));
        }

        // Bei jeder Änderung an den Tabs die abhängigen Anzeigen aktualisieren
        OpenTabs.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasOpenTabs));
            UpdateStatus();
        };

        // Platzhalter für "Zuletzt verwendet" – in Phase 4 kommen echte Daten
        foreach (var connection in AllConnections().Take(3))
        {
            RecentConnections.Add(connection);
        }

        UpdateStatus();
    }

    /// <summary>Ordner auf oberster Ebene des Baums.</summary>
    public ObservableCollection<FolderItemViewModel> RootFolders { get; } = [];

    /// <summary>Aktuell geöffnete Tabs in Anzeigereihenfolge.</summary>
    public ObservableCollection<SessionTabViewModel> OpenTabs { get; } = [];

    /// <summary>Kacheln "Zuletzt verwendet" auf der Startseite.</summary>
    public ObservableCollection<ConnectionItemViewModel> RecentConnections { get; } = [];

    /// <summary>Ob mindestens ein Tab offen ist. Sonst wird die Startseite angezeigt.</summary>
    public bool HasOpenTabs => OpenTabs.Count > 0;

    /// <summary>Ob die Seitenleiste aufgeklappt ist (sonst nur schmale Icon-Leiste).</summary>
    [ObservableProperty]
    public partial bool IsSidebarExpanded { get; set; } = true;

    /// <summary>Breite der aufgeklappten Seitenleiste. Wird ab Phase 2 gespeichert.</summary>
    [ObservableProperty]
    public partial double SidebarWidth { get; set; } = DefaultSidebarWidth;

    /// <summary>Der aktuell sichtbare Tab oder null, wenn die Startseite angezeigt wird.</summary>
    [ObservableProperty]
    public partial SessionTabViewModel? SelectedTab { get; set; }

    /// <summary>Linker Text in der Statusleiste, z. B. "Geöffnet: srv-dc01".</summary>
    [ObservableProperty]
    public partial string StatusText { get; set; } = string.Empty;

    /// <summary>Anzahl offener Sitzungen für die Statusleiste, z. B. "3 offene Sitzungen".</summary>
    [ObservableProperty]
    public partial string SessionCountText { get; set; } = string.Empty;

    /// <summary>Zusammenfassung für die Statusleiste, z. B. "34 Verbindungen in 7 Ordnern".</summary>
    public string SummaryText
    {
        get
        {
            var connections = AllConnections().Count();
            var folders = RootFolders.Count + RootFolders.Sum(f => f.AllSubFolders().Count());
            return $"{connections} Verbindungen in {folders} Ordnern";
        }
    }

    /// <summary>Versionsanzeige rechts unten, z. B. "Riftgate 0.1.0".</summary>
    public string VersionText { get; } = $"Riftgate {GetAppVersion()}";

    /// <summary>Liefert alle Verbindungen im ganzen Baum.</summary>
    public IEnumerable<ConnectionItemViewModel> AllConnections() =>
        RootFolders.SelectMany(f => f.AllConnections());

    /// <summary>Seitenleiste ein- oder ausklappen (Hamburger-Button und Ctrl+B).</summary>
    [RelayCommand]
    private void ToggleSidebar() => IsSidebarExpanded = !IsSidebarExpanded;

    /// <summary>
    /// Klick auf ein Ordner-Icon in der eingeklappten Leiste:
    /// Seitenleiste aufklappen und den Ordner aufgeklappt und ausgewählt anzeigen.
    /// </summary>
    [RelayCommand]
    private void RevealFolder(FolderItemViewModel? folder)
    {
        IsSidebarExpanded = true;
        if (folder is not null)
        {
            folder.IsExpanded = true;
            folder.IsSelected = true;
        }
    }

    /// <summary>
    /// Öffnet eine Verbindung in einem Tab. Ist sie schon offen, wird nur ihr Tab aktiviert.
    /// In Phase 1 ist der Tab-Inhalt nur ein Platzhalter.
    /// </summary>
    [RelayCommand]
    private void OpenConnection(ConnectionItemViewModel? connection)
    {
        if (connection is null)
        {
            return;
        }

        var tab = OpenTabs.FirstOrDefault(t => t.Connection == connection);
        if (tab is null)
        {
            tab = new SessionTabViewModel(connection);
            OpenTabs.Add(tab);
            connection.IsOpen = true;
        }

        SelectedTab = tab;
    }

    /// <summary>Schliesst einen Tab (×-Button oder Mittelklick).</summary>
    [RelayCommand]
    private void CloseTab(SessionTabViewModel? tab)
    {
        if (tab is null)
        {
            return;
        }

        var index = OpenTabs.IndexOf(tab);
        if (index < 0)
        {
            return;
        }

        // War der geschlossene Tab aktiv, wird der Nachbar aktiv (wie im Browser)
        var wasSelected = SelectedTab == tab;
        OpenTabs.RemoveAt(index);
        tab.Connection.IsOpen = false;
        tab.IsActive = false;

        if (wasSelected)
        {
            SelectedTab = OpenTabs.Count == 0 ? null : OpenTabs[Math.Min(index, OpenTabs.Count - 1)];
        }
    }

    /// <summary>
    /// Platzhalter für Funktionen späterer Phasen (Neue Verbindung, Neuer Ordner, Import ...).
    /// Zeigt nur einen Hinweis in der Statusleiste.
    /// </summary>
    [RelayCommand]
    private void NotYetAvailable(string? feature) =>
        StatusText = $"{feature ?? "Diese Funktion"} folgt in einer späteren Phase";

    // Beim Tab-Wechsel nur den neuen Tab sichtbar machen
    partial void OnSelectedTabChanged(SessionTabViewModel? oldValue, SessionTabViewModel? newValue)
    {
        oldValue?.IsActive = false;
        newValue?.IsActive = true;
        UpdateStatus();
    }

    private void UpdateStatus()
    {
        StatusText = SelectedTab is null ? "Keine offene Verbindung" : $"Geöffnet: {SelectedTab.Title}";
        SessionCountText = OpenTabs.Count switch
        {
            0 => string.Empty,
            1 => "1 offene Sitzung",
            var n => $"{n} offene Sitzungen",
        };
    }

    /// <summary>Liest die Version aus der Assembly (in Directory.Build.props gesetzt).</summary>
    private static string GetAppVersion()
    {
        var informational = typeof(MainViewModel).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";

        // Den Git-Hash-Anhang ("+abc123") abschneiden, den das SDK automatisch anhängt
        var plus = informational.IndexOf('+');
        return plus >= 0 ? informational[..plus] : informational;
    }
}

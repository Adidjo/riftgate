using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Riftgate.Models;
using Riftgate.Resources;
using Riftgate.Services;

namespace Riftgate.ViewModels;

/// <summary>
/// ViewModel des Hauptfensters: Verbindungsbaum, Seitenleiste, offene Tabs und Statusleiste.
/// Ordner und Verbindungen anlegen, bearbeiten, duplizieren, umbenennen und löschen.
/// Nach jeder Änderung wird sofort gespeichert.
/// </summary>
public sealed partial class MainViewModel : ObservableObject
{
    /// <summary>Standardbreite der aufgeklappten Seitenleiste in Pixeln.</summary>
    public const double DefaultSidebarWidth = 300;

    /// <summary>So viele Kacheln zeigt "Zuletzt verwendet" höchstens.</summary>
    public const int MaxRecentConnections = 6;

    private readonly IDialogService _dialogs;
    private readonly Action<IReadOnlyList<TreeNode>> _save;

    /// <param name="rootItems">Einträge der obersten Ebene (Verbindungen ohne Ordner und Ordner).</param>
    /// <param name="dialogs">Öffnet Dialoge (in Tests ein Ersatz).</param>
    /// <param name="save">Speichert den ganzen Baum (in der App: <see cref="ConnectionStore.Save"/>).</param>
    public MainViewModel(
        IEnumerable<TreeNode> rootItems,
        IDialogService dialogs,
        Action<IReadOnlyList<TreeNode>> save)
    {
        _dialogs = dialogs;
        _save = save;

        // Verbindungen ohne Ordner stehen ganz oben, danach die Ordner
        var items = rootItems.ToList();
        foreach (var node in items.OfType<ConnectionNode>().Concat<TreeNode>(items.OfType<FolderNode>()))
        {
            RootItems.Add(TreeItemViewModel.Create(node, parent: null));
        }

        RootItems.CollectionChanged += (_, _) => OnPropertyChanged(nameof(RootFolders));

        // Bei jeder Änderung an den Tabs die abhängigen Anzeigen aktualisieren
        OpenTabs.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasOpenTabs));
            UpdateStatus();
        };

        RecentConnections.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasRecentConnections));

        UpdateStatus();
    }

    /// <summary>Einträge auf oberster Ebene: zuerst Verbindungen ohne Ordner, dann Ordner.</summary>
    public ObservableCollection<TreeItemViewModel> RootItems { get; } = [];

    /// <summary>Nur die Ordner der obersten Ebene (für die eingeklappte Icon-Leiste).</summary>
    public IEnumerable<FolderItemViewModel> RootFolders => RootItems.OfType<FolderItemViewModel>().ToList();

    /// <summary>Aktuell geöffnete Tabs in Anzeigereihenfolge.</summary>
    public ObservableCollection<SessionTabViewModel> OpenTabs { get; } = [];

    /// <summary>Kacheln "Zuletzt verwendet" auf der Startseite.</summary>
    public ObservableCollection<ConnectionItemViewModel> RecentConnections { get; } = [];

    /// <summary>Ob es Kacheln für "Zuletzt verwendet" gibt (sonst wird die Überschrift ausgeblendet).</summary>
    public bool HasRecentConnections => RecentConnections.Count > 0;

    /// <summary>Ob mindestens ein Tab offen ist. Sonst wird die Startseite angezeigt.</summary>
    public bool HasOpenTabs => OpenTabs.Count > 0;

    /// <summary>Ob die Seitenleiste aufgeklappt ist (sonst nur schmale Icon-Leiste).</summary>
    [ObservableProperty]
    public partial bool IsSidebarExpanded { get; set; } = true;

    /// <summary>Breite der aufgeklappten Seitenleiste. Wird in settings.json gespeichert.</summary>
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
            var folders = AllFolders().Count();
            var foldersText = Format(folders == 1 ? Strings.MainVm_FolderCountOne : Strings.MainVm_FolderCountMany, folders);
            return Format(Strings.MainVm_Summary, ConnectionCountText(connections), foldersText);
        }
    }

    /// <summary>Text im Suchfeld. Sucht live in Name und Host der Verbindungen.</summary>
    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    /// <summary>Ob gerade gesucht wird (Suchfeld nicht leer). Dann zeigt die Seitenleiste die Trefferliste statt des Baums.</summary>
    public bool IsSearching => !string.IsNullOrWhiteSpace(SearchText);

    /// <summary>Treffer der Suche: nur passende Verbindungen, ohne Ordner.</summary>
    public ObservableCollection<ConnectionItemViewModel> SearchResults { get; } = [];

    /// <summary>Ob die Suche nichts gefunden hat (dann erscheint ein Hinweis).</summary>
    public bool HasNoSearchResults => IsSearching && SearchResults.Count == 0;

    /// <summary>Versionsanzeige rechts unten, z. B. "Riftgate 0.1.0".</summary>
    public string VersionText { get; } = $"Riftgate {GetAppVersion()}";

    /// <summary>Der im Baum ausgewählte Eintrag oder null.</summary>
    public TreeItemViewModel? SelectedItem => AllItems().FirstOrDefault(i => i.IsSelected);

    /// <summary>Liefert alle Einträge im ganzen Baum (Ordner und Verbindungen).</summary>
    public IEnumerable<TreeItemViewModel> AllItems()
    {
        foreach (var item in RootItems)
        {
            yield return item;
            if (item is FolderItemViewModel folder)
            {
                foreach (var sub in folder.AllSubFolders().Prepend(folder))
                {
                    foreach (var child in sub.Children)
                    {
                        yield return child;
                    }
                }
            }
        }
    }

    /// <summary>Liefert alle Verbindungen im ganzen Baum.</summary>
    public IEnumerable<ConnectionItemViewModel> AllConnections() => AllItems().OfType<ConnectionItemViewModel>();

    /// <summary>Liefert alle Ordner im ganzen Baum (auch verschachtelte).</summary>
    public IEnumerable<FolderItemViewModel> AllFolders() => AllItems().OfType<FolderItemViewModel>();

    /// <summary>Übernimmt Breite und Zustand der Seitenleiste aus den gespeicherten Einstellungen.</summary>
    public void ApplySettings(AppSettings settings)
    {
        SidebarWidth = settings.SidebarWidth;
        IsSidebarExpanded = settings.IsSidebarExpanded;
        Theme = settings.Theme;
        Language = LanguageService.Normalize(settings.Language);
        ActiveLanguage = Language;
        CheckForUpdatesOnStart = settings.CheckForUpdates;

        var expanded = settings.ExpandedFolderIds.ToHashSet();
        foreach (var folder in AllFolders())
        {
            folder.IsExpanded = expanded.Contains(folder.Model.Id);
        }

        // "Zuletzt verwendet": gelöschte Verbindungen werden einfach übersprungen
        // (GroupBy, damit doppelte IDs, z. B. aus einer von Hand bearbeiteten Datei, nicht stören)
        var connectionsById = AllConnections().GroupBy(c => c.Model.Id).ToDictionary(g => g.Key, g => g.First());
        RecentConnections.Clear();
        foreach (var id in settings.RecentConnectionIds.Distinct().Take(MaxRecentConnections))
        {
            if (connectionsById.TryGetValue(id, out var connection))
            {
                RecentConnections.Add(connection);
            }
        }
    }

    /// <summary>Schreibt Breite und Zustand der Seitenleiste in die Einstellungen (zum Speichern).</summary>
    public void WriteSettings(AppSettings settings)
    {
        settings.SidebarWidth = SidebarWidth;
        settings.IsSidebarExpanded = IsSidebarExpanded;
        settings.Theme = Theme;
        settings.Language = Language;
        settings.CheckForUpdates = CheckForUpdatesOnStart;
        settings.ExpandedFolderIds = [.. AllFolders().Where(f => f.IsExpanded).Select(f => f.Model.Id)];
        settings.RecentConnectionIds = [.. RecentConnections.Select(c => c.Model.Id)];
    }

    /// <summary>Hebt die Auswahl im Baum auf (z. B. Rechtsklick auf eine leere Fläche).</summary>
    public void ClearSelection()
    {
        foreach (var item in AllItems().Where(i => i.IsSelected))
        {
            item.IsSelected = false;
        }
    }

    // ===== Seitenleiste =====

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

    // ===== Suche =====

    /// <summary>Öffnet den ersten Treffer der Suche (Enter im Suchfeld).</summary>
    public void OpenFirstSearchResult()
    {
        if (SearchResults.FirstOrDefault() is { } first)
        {
            OpenConnection(first);
        }
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    /// <summary>
    /// Füllt die Trefferliste: nur Verbindungen, deren Name oder Host den Suchbegriff enthält
    /// (in der Reihenfolge des Baums). Ordner erscheinen nicht; der Baum selbst bleibt unverändert.
    /// </summary>
    private void ApplyFilter()
    {
        var term = SearchText.Trim();
        SearchResults.Clear();
        if (term.Length > 0)
        {
            foreach (var connection in AllConnections().Where(c => Matches(c, term)))
            {
                SearchResults.Add(connection);
            }
        }

        OnPropertyChanged(nameof(IsSearching));
        OnPropertyChanged(nameof(HasNoSearchResults));
    }

    /// <summary>Passt die Verbindung zum Suchbegriff? Auch über den Host (der aber nie angezeigt wird).</summary>
    private static bool Matches(ConnectionItemViewModel connection, string term) =>
        connection.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
        connection.Model.Host.Contains(term, StringComparison.OrdinalIgnoreCase);

    // ===== Ordner und Verbindungen verwalten =====

    /// <summary>
    /// Neuer Ordner. Ziel: im angeklickten Ordner, sonst im Ordner der ausgewählten
    /// Verbindung, sonst auf oberster Ebene.
    /// </summary>
    [RelayCommand]
    private void NewFolder(TreeItemViewModel? context)
    {
        var parent = TargetFolder(context);
        var name = _dialogs.AskForName(
            Strings.MainVm_NewFolderTitle,
            parent is null ? Strings.MainVm_NewFolderPrompt : Format(Strings.MainVm_NewFolderInPrompt, parent.Name),
            Strings.MainVm_NewFolderDefaultName);
        if (name is null)
        {
            return;
        }

        var folder = new FolderItemViewModel(new FolderNode { Name = name }) { Parent = parent };
        Insert(folder, parent);
        Select(folder);
        Persist();
    }

    /// <summary>Neue Verbindung im Dialog anlegen. Ziel wie bei <see cref="NewFolder"/>.</summary>
    [RelayCommand]
    private void NewConnection(TreeItemViewModel? context)
    {
        var parent = TargetFolder(context);
        var editor = new ConnectionEditorViewModel();
        if (!_dialogs.EditConnection(editor))
        {
            return;
        }

        var model = new ConnectionNode();
        editor.ApplyTo(model);

        var connection = new ConnectionItemViewModel(model) { Parent = parent };
        Insert(connection, parent);
        Select(connection);
        Persist();
    }

    /// <summary>Verbindung im Dialog bearbeiten (auch "Passwort neu eingeben").</summary>
    [RelayCommand]
    private void EditConnection(ConnectionItemViewModel? connection)
    {
        if (connection is null)
        {
            return;
        }

        var editor = new ConnectionEditorViewModel(connection.Model);
        if (!_dialogs.EditConnection(editor))
        {
            return;
        }

        editor.ApplyTo(connection.Model);
        connection.Refresh();
        Persist();
    }

    /// <summary>Kopie einer Verbindung direkt darunter anlegen ("Name (Kopie)").</summary>
    [RelayCommand]
    private void DuplicateConnection(ConnectionItemViewModel? connection)
    {
        if (connection is null)
        {
            return;
        }

        var source = connection.Model;
        var copy = new ConnectionNode
        {
            Name = Format(Strings.MainVm_CopyName, source.Name),
            Protocol = source.Protocol,
            Host = source.Host,
            Port = source.Port,
            UserName = source.UserName,
            Domain = source.Domain,
            Notes = source.Notes,

            // Nur der verschlüsselte Blob wird kopiert, nie ein Klartext
            EncryptedPassword = source.EncryptedPassword is null ? null : [.. source.EncryptedPassword],
            IsPasswordUnreadable = source.IsPasswordUnreadable,
        };

        var duplicate = new ConnectionItemViewModel(copy) { Parent = connection.Parent };
        var siblings = SiblingsOf(connection);
        siblings.Insert(siblings.IndexOf(connection) + 1, duplicate);
        Select(duplicate);
        Persist();
    }

    /// <summary>Ordner oder Verbindung umbenennen.</summary>
    [RelayCommand]
    private void Rename(TreeItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        var name = _dialogs.AskForName(Strings.MainVm_RenameTitle, Strings.MainVm_RenamePrompt, item.Name);
        if (name is null || name == item.Name)
        {
            return;
        }

        item.Name = name;
        RefreshAfterChange();
        Persist();
    }

    /// <summary>Ordner (mit Inhalt) oder Verbindung löschen, nach Rückfrage.</summary>
    [RelayCommand]
    private void Delete(TreeItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        string message;
        if (item is FolderItemViewModel folder)
        {
            var connections = folder.ConnectionCount;
            var subFolders = folder.AllSubFolders().Count();
            message = connections == 0 && subFolders == 0
                ? Format(Strings.MainVm_DeleteEmptyFolder, folder.Name)
                : Format(
                    Strings.MainVm_DeleteFolderWithContent,
                    folder.Name,
                    ConnectionCountText(connections),
                    Format(subFolders == 1 ? Strings.MainVm_SubfolderCountOne : Strings.MainVm_SubfolderCountMany, subFolders));
        }
        else
        {
            message = Format(Strings.MainVm_DeleteConnection, item.Name);
        }

        if (!_dialogs.Confirm(Strings.Common_Delete, Format(Strings.MainVm_DeleteConfirm, message), Strings.Common_Delete))
        {
            return;
        }

        // Offene Tabs und Startseiten-Kacheln der gelöschten Verbindungen entfernen
        var removed = item is FolderItemViewModel f ? f.AllConnections().ToList() : [(ConnectionItemViewModel)item];
        foreach (var tab in OpenTabs.Where(t => removed.Contains(t.Connection)).ToList())
        {
            CloseTab(tab);
        }

        foreach (var connection in removed)
        {
            RecentConnections.Remove(connection);
        }

        SiblingsOf(item).Remove(item);
        RefreshAfterChange();
        Persist();
    }

    // ===== Verschieben (Drag & Drop) =====

    /// <summary>
    /// Darf <paramref name="item"/> nach <paramref name="target"/> verschoben werden?
    /// Null als Ziel bedeutet oberste Ebene.
    /// Nicht erlaubt: gleicher Ort wie bisher, und ein Ordner in sich selbst oder in einen eigenen Unterordner.
    /// </summary>
    public bool CanMove(TreeItemViewModel item, FolderItemViewModel? target)
    {
        if (item.Parent == target)
        {
            return false;
        }

        // Ein Ordner in sich selbst oder einen Unterordner würde aus dem Baum verschwinden
        return !(item is FolderItemViewModel folder && target is not null && target.IsInside(folder));
    }

    /// <summary>
    /// Verschiebt eine Verbindung oder einen Ordner (mit Inhalt) in einen anderen Ordner
    /// oder auf die oberste Ebene (<paramref name="target"/> = null) und speichert.
    /// Offene Tabs bleiben offen, ihr Ordnerpfad wird aktualisiert.
    /// </summary>
    public void Move(TreeItemViewModel item, FolderItemViewModel? target)
    {
        if (!CanMove(item, target))
        {
            return;
        }

        SiblingsOf(item).Remove(item);
        item.Parent = target;
        Insert(item, target);
        Select(item);
        Persist();
    }

    // ===== Tabs =====

    /// <summary>
    /// Öffnet eine Verbindung (RDP oder SSH) in einem Tab. Ist sie schon offen, wird nur ihr Tab aktiviert.
    /// Den Verbindungsaufbau übernimmt die Ansicht im Tab (RdpSessionView bzw. SshSessionView).
    /// </summary>
    [RelayCommand]
    private void OpenConnection(ConnectionItemViewModel? connection)
    {
        if (connection is null)
        {
            return;
        }

        RememberRecent(connection);

        var tab = OpenTabs.FirstOrDefault(t => t.Connection == connection);
        if (tab is null)
        {
            tab = new SessionTabViewModel(connection);
            tab.PropertyChanged += Tab_PropertyChanged;
            OpenTabs.Add(tab);
            connection.IsOpen = true;
        }

        SelectedTab = tab;
    }

    /// <summary>Setzt eine Verbindung an die erste Stelle von "Zuletzt verwendet".</summary>
    private void RememberRecent(ConnectionItemViewModel connection)
    {
        var index = RecentConnections.IndexOf(connection);
        if (index == 0)
        {
            return;
        }

        if (index > 0)
        {
            RecentConnections.Move(index, 0);
            return;
        }

        RecentConnections.Insert(0, connection);
        while (RecentConnections.Count > MaxRecentConnections)
        {
            RecentConnections.RemoveAt(RecentConnections.Count - 1);
        }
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
        tab.PropertyChanged -= Tab_PropertyChanged;

        // Detach gibt der Ansicht Bescheid, damit sie die RDP-Sitzung trennt
        tab.Detach();

        if (wasSelected)
        {
            SelectedTab = OpenTabs.Count == 0 ? null : OpenTabs[Math.Min(index, OpenTabs.Count - 1)];
        }
    }

    /// <summary>Schliesst den aktiven Tab (Ctrl+W).</summary>
    [RelayCommand]
    private void CloseSelectedTab() => CloseTab(SelectedTab);

    /// <summary>Wechselt zum nächsten Tab, nach dem letzten wieder zum ersten (Ctrl+Tab).</summary>
    [RelayCommand]
    private void NextTab() => SwitchTab(+1);

    /// <summary>Wechselt zum vorherigen Tab (Ctrl+Shift+Tab).</summary>
    [RelayCommand]
    private void PreviousTab() => SwitchTab(-1);

    private void SwitchTab(int step)
    {
        if (OpenTabs.Count == 0)
        {
            return;
        }

        var index = SelectedTab is null ? 0 : OpenTabs.IndexOf(SelectedTab);
        SelectedTab = OpenTabs[(index + step + OpenTabs.Count) % OpenTabs.Count];
    }

    /// <summary>Schliesst alle Tabs und trennt damit alle Sitzungen (beim Beenden der App).</summary>
    public void CloseAllTabs()
    {
        foreach (var tab in OpenTabs.ToList())
        {
            CloseTab(tab);
        }
    }

    // ===== Updates (Hinweis in der Statusleiste, Einstellungen → Updates) =====

    private IUpdateService? _updates;

    /// <summary>Beim Start im Hintergrund nach Updates suchen (in den Einstellungen abschaltbar).</summary>
    [ObservableProperty]
    public partial bool CheckForUpdatesOnStart { get; set; } = true;

    /// <summary>Gefundene neue Version (z. B. "1.2.0") oder null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsUpdateAvailable), nameof(UpdateAvailableText))]
    public partial string? AvailableUpdateVersion { get; private set; }

    /// <summary>Zeigt den dezenten Hinweis "Update verfügbar" in der Statusleiste.</summary>
    public bool IsUpdateAvailable => AvailableUpdateVersion is not null;

    /// <summary>Text des Hinweises, z. B. "Update 1.2.0 verfügbar".</summary>
    public string UpdateAvailableText =>
        AvailableUpdateVersion is null ? string.Empty : Format(Strings.Update_AvailableHint, AvailableUpdateVersion);

    /// <summary>Während das Update heruntergeladen wird (Knöpfe gesperrt).</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(InstallUpdateCommand), nameof(CheckForUpdatesCommand))]
    public partial bool IsUpdating { get; private set; }

    /// <summary>Setzt den Dienst für Updates (in der App Velopack, in Tests ein Ersatz).</summary>
    public void UseUpdateService(IUpdateService updates) => _updates = updates;

    /// <summary>
    /// Beim Start: still im Hintergrund nach Updates suchen (wenn eingeschaltet). Es erscheint kein
    /// Fenster, nur bei einem Fund der Hinweis in der Statusleiste. Installiert wird erst nach Klick.
    /// </summary>
    public async Task CheckForUpdatesInBackgroundAsync()
    {
        if (!CheckForUpdatesOnStart || _updates is null)
        {
            return;
        }

        if (await _updates.CheckAsync() == UpdateCheckResult.Available)
        {
            AvailableUpdateVersion = _updates.AvailableVersion;
        }
    }

    /// <summary>"Jetzt nach Updates suchen" in den Einstellungen: mit Rückmeldung in jedem Fall.</summary>
    [RelayCommand(CanExecute = nameof(CanUseUpdates))]
    public async Task CheckForUpdatesAsync()
    {
        if (_updates is null)
        {
            return;
        }

        switch (await _updates.CheckAsync())
        {
            case UpdateCheckResult.Available:
                AvailableUpdateVersion = _updates.AvailableVersion;
                await InstallUpdateAsync();
                break;
            case UpdateCheckResult.UpToDate:
                _dialogs.ShowMessage(Strings.Update_Title, Format(Strings.Update_UpToDate, GetAppVersion()));
                break;
            case UpdateCheckResult.NotInstalled:
                _dialogs.ShowMessage(Strings.Update_Title, Strings.Update_NotInstalled);
                break;
            default:
                _dialogs.ShowMessage(Strings.Update_Title, Strings.Update_CheckFailed);
                break;
        }
    }

    /// <summary>Klick auf den Hinweis: nachfragen, herunterladen, Riftgate beenden, installieren, neu starten.</summary>
    [RelayCommand(CanExecute = nameof(CanUseUpdates))]
    public async Task InstallUpdateAsync()
    {
        if (_updates is null || AvailableUpdateVersion is null)
        {
            return;
        }

        var message = Format(Strings.Update_InstallQuestion, AvailableUpdateVersion, GetAppVersion());
        if (OpenTabs.Count > 0)
        {
            message += "\n\n" + Strings.Update_OpenSessionsWarning;
        }

        if (!_dialogs.Confirm(Strings.Update_Title, message, Strings.Update_Install))
        {
            return;
        }

        IsUpdating = true;
        try
        {
            // Kehrt nur zurück, wenn etwas schiefgegangen ist (sonst startet Riftgate neu)
            if (!await _updates.DownloadAndRestartAsync())
            {
                _dialogs.ShowMessage(Strings.Update_Title, Strings.Update_InstallFailed);
            }
        }
        finally
        {
            IsUpdating = false;
        }
    }

    private bool CanUseUpdates() => !IsUpdating;

    // ===== Export und Import (Einstellungen → Daten & Umzug) =====

    /// <summary>
    /// Exportiert alle Verbindungen in eine Datei: mit Passwörtern (verschlüsselt mit Master-Passwort)
    /// oder ohne Passwörter. Die Verschlüsselung (PBKDF2 mit 600 000 Durchläufen) läuft im Hintergrund.
    /// </summary>
    [RelayCommand]
    public async Task ExportConnectionsAsync()
    {
        var items = CurrentNodes();
        if (items.Count == 0)
        {
            _dialogs.ShowMessage(Strings.Export_Title, Strings.Export_NothingToExport);
            return;
        }

        var options = _dialogs.AskExportOptions();
        if (options is null)
        {
            return;
        }

        var password = options.MasterPassword;
        try
        {
            var path = _dialogs.AskExportFilePath(Format(Strings.Export_DefaultFileName, DateTime.Now));
            if (path is null)
            {
                return;
            }

            var (file, summary) = await Task.Run(() =>
            {
                var bytes = ConnectionExport.Create(items, password, out var result);
                return (bytes, result);
            });
            await File.WriteAllBytesAsync(path, file);

            Log.Info($"Export: {summary.Connections} Verbindungen, {summary.Folders} Ordner, {summary.Passwords} Passwörter " +
                     $"({(password is null ? "ohne Passwörter, unverschlüsselt" : "verschlüsselt")}), " +
                     $"{summary.SkippedPasswords} Passwörter nicht lesbar → {path}");

            var message = Format(Strings.Export_Done, ContentText(summary), path);
            if (password is null)
            {
                message += "\n\n" + Strings.Export_DoneWithoutPasswords;
            }
            else if (summary.SkippedPasswords > 0)
            {
                message += "\n\n" + Format(Strings.Export_SkippedPasswords, summary.SkippedPasswords);
            }

            _dialogs.ShowMessage(Strings.Export_Title, message);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn("Export: Datei konnte nicht geschrieben werden", ex);
            _dialogs.ShowMessage(Strings.Export_Title, Format(Strings.Export_WriteFailed, ex.Message));
        }
        finally
        {
            if (password is not null)
            {
                System.Security.Cryptography.CryptographicOperations.ZeroMemory(password);
            }
        }
    }

    /// <summary>
    /// Importiert Verbindungen aus einer Export-Datei. Gibt es schon Verbindungen, wird gefragt:
    /// alles ersetzen (z. B. beim Umzug) oder in einem neuen Ordner hinzufügen.
    /// </summary>
    [RelayCommand]
    public async Task ImportConnectionsAsync()
    {
        var path = _dialogs.AskImportFilePath();
        if (path is null)
        {
            return;
        }

        ExportFileEnvelope envelope;
        try
        {
            envelope = ConnectionExport.ReadEnvelope(await File.ReadAllBytesAsync(path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn($"Import: Datei konnte nicht gelesen werden: {path}", ex);
            _dialogs.ShowMessage(Strings.Import_Title, Format(Strings.Import_ReadFailed, ex.Message));
            return;
        }
        catch (ExportFormatException ex)
        {
            Log.Warn($"Import: keine gültige Export-Datei: {path}", ex);
            _dialogs.ShowMessage(Strings.Import_Title, Strings.Import_InvalidFile);
            return;
        }

        var opened = await OpenExportFileAsync(envelope);
        if (opened is null)
        {
            return;
        }

        var (items, summary) = opened.Value;
        if (items.Count == 0)
        {
            _dialogs.ShowMessage(Strings.Import_Title, Strings.Import_Empty);
            return;
        }

        var replace = true;
        if (RootItems.Count > 0)
        {
            var choice = _dialogs.Choose(
                Strings.Import_Title,
                Format(Strings.Import_AskMode, ConnectionCountText(AllConnections().Count()), ContentText(summary)),
                Strings.Import_Replace,
                Strings.Import_Add);
            if (choice == DialogChoice.Cancel)
            {
                return;
            }

            replace = choice == DialogChoice.Primary;
        }

        if (replace)
        {
            ReplaceAll(items);
        }
        else
        {
            AddAsFolder(items);
        }

        Persist();
        Log.Info($"Import: {summary.Connections} Verbindungen, {summary.Folders} Ordner, {summary.Passwords} Passwörter " +
                 $"({(replace ? "ersetzt" : "hinzugefügt")}) aus {path}");
        _dialogs.ShowMessage(Strings.Import_Title, Format(Strings.Import_Done, ContentText(summary)));
    }

    /// <summary>
    /// Öffnet den Inhalt der Datei; fragt bei Bedarf nach dem Master-Passwort (bei falschem Passwort erneut).
    /// Null bei Abbrechen oder unlesbarer Datei.
    /// </summary>
    private async Task<(List<TreeNode> Items, ExportSummary Summary)?> OpenExportFileAsync(ExportFileEnvelope envelope)
    {
        var wasWrong = false;
        while (true)
        {
            byte[]? password = null;
            if (envelope.Encryption is not null)
            {
                password = _dialogs.AskMasterPassword(wasWrong);
                if (password is null)
                {
                    return null;
                }
            }

            try
            {
                return await Task.Run(() =>
                {
                    var items = ConnectionExport.Open(envelope, password, out var summary);
                    return (items, summary);
                });
            }
            catch (WrongMasterPasswordException)
            {
                Log.Info("Import: Master-Passwort falsch (oder Datei verändert)");
                wasWrong = true;
            }
            catch (ExportFormatException ex)
            {
                Log.Warn("Import: Inhalt der Datei unlesbar", ex);
                _dialogs.ShowMessage(Strings.Import_Title, Strings.Import_InvalidFile);
                return null;
            }
            finally
            {
                if (password is not null)
                {
                    System.Security.Cryptography.CryptographicOperations.ZeroMemory(password);
                }
            }
        }
    }

    /// <summary>Ersetzt den ganzen Baum (vorher Tabs schliessen). Die IDs aus der Datei bleiben erhalten.</summary>
    private void ReplaceAll(List<TreeNode> items)
    {
        CloseAllTabs();
        SearchText = string.Empty;
        RecentConnections.Clear();
        RootItems.Clear();

        // Wie beim Laden: Verbindungen ohne Ordner oben, dann die Ordner
        foreach (var node in items.OfType<ConnectionNode>().Concat<TreeNode>(items.OfType<FolderNode>()))
        {
            RootItems.Add(TreeItemViewModel.Create(node, parent: null));
        }

        RefreshAfterChange();
    }

    /// <summary>
    /// Fügt die Einträge in einem neuen Ordner "Importiert &lt;Datum&gt;" hinzu. Alle bekommen neue IDs,
    /// damit es keine Überschneidungen mit vorhandenen Einträgen gibt (z. B. bei doppeltem Import).
    /// </summary>
    private void AddAsFolder(List<TreeNode> items)
    {
        AssignNewIds(items);
        var folder = new FolderNode { Name = Format(Strings.Import_FolderName, DateTime.Now) };
        folder.Children.AddRange(items.OfType<ConnectionNode>().Concat<TreeNode>(items.OfType<FolderNode>()));

        var item = TreeItemViewModel.Create(folder, parent: null);
        Insert(item, parent: null);
        item.IsExpanded = true;
        Select(item);
    }

    private static void AssignNewIds(IEnumerable<TreeNode> nodes)
    {
        foreach (var node in nodes)
        {
            node.Id = Guid.NewGuid();
            if (node is FolderNode folder)
            {
                AssignNewIds(folder.Children);
            }
        }
    }

    /// <summary>Inhalt einer Datei als Text, z. B. "3 Verbindungen in 2 Ordnern".</summary>
    private static string ContentText(ExportSummary summary) =>
        Format(
            Strings.Export_Content,
            ConnectionCountText(summary.Connections),
            Format(summary.Folders == 1 ? Strings.Export_FolderCountOne : Strings.Export_FolderCountMany, summary.Folders),
            summary.Passwords);

    // ===== Design =====

    /// <summary>
    /// Gewähltes Design. Die App hört auf Änderungen und wendet sie sofort an
    /// (siehe <see cref="ThemeService"/>); gespeichert wird es in settings.json.
    /// </summary>
    [ObservableProperty]
    public partial AppTheme Theme { get; set; } = AppTheme.Dark;

    // ===== Sprache =====

    /// <summary>
    /// Gewählte Sprache: "de", "en" oder null (= wie Windows). Wird gespeichert,
    /// wirkt aber erst nach einem Neustart (siehe <see cref="LanguageService"/>).
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRestartRequired))]
    public partial string? Language { get; set; }

    /// <summary>Die Sprache, mit der die App gestartet wurde.</summary>
    public string? ActiveLanguage { get; private set; }

    /// <summary>True, wenn eine andere Sprache gewählt wurde, als gerade läuft.</summary>
    public bool IsRestartRequired => Language != ActiveLanguage;

    /// <summary>
    /// Wird ausgelöst, wenn der Benutzer "Jetzt neu starten" wählt. Die App speichert,
    /// startet sich neu und beendet die laufende Instanz.
    /// </summary>
    public event EventHandler? RestartRequested;

    /// <summary>Bittet die App, sich neu zu starten (für den Sprachwechsel).</summary>
    public void RequestRestart() => RestartRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Öffnet das Einstellungsfenster (Zahnrad oder Ctrl+Komma).</summary>
    [RelayCommand]
    private void OpenSettings() => _dialogs.ShowSettings(new SettingsViewModel(this));

    /// <summary>Knopf Hell/Dunkel in der Seitenleiste: wechselt zum jeweils anderen Design.</summary>
    [RelayCommand]
    private void ToggleTheme() =>
        Theme = ThemeService.Resolve(Theme) == AppTheme.Light ? AppTheme.Dark : AppTheme.Light;

    // Beim Tab-Wechsel nur den neuen Tab sichtbar machen
    partial void OnSelectedTabChanged(SessionTabViewModel? oldValue, SessionTabViewModel? newValue)
    {
        oldValue?.IsActive = false;
        newValue?.IsActive = true;
        UpdateStatus();
    }

    // ===== Hilfsfunktionen =====

    /// <summary>In welchen Ordner kommt ein neuer Eintrag? Null = oberste Ebene.</summary>
    private FolderItemViewModel? TargetFolder(TreeItemViewModel? context) =>
        (context ?? SelectedItem) switch
        {
            FolderItemViewModel folder => folder,
            ConnectionItemViewModel connection => connection.Parent,
            _ => null,
        };

    /// <summary>Die Liste, in der ein Eintrag steht (Kinder des Ordners oder oberste Ebene).</summary>
    private ObservableCollection<TreeItemViewModel> SiblingsOf(TreeItemViewModel item) =>
        item.Parent?.Children ?? RootItems;

    /// <summary>
    /// Fügt einen neuen Eintrag ein. In einem Ordner hinten an. Auf oberster Ebene kommen
    /// Verbindungen ans Ende der Verbindungen (also vor die Ordner), Ordner ganz ans Ende.
    /// </summary>
    private void Insert(TreeItemViewModel item, FolderItemViewModel? parent)
    {
        // Ein neuer oder verschobener Eintrag soll sichtbar sein: laufende Suche beenden
        if (IsSearching)
        {
            SearchText = string.Empty;
        }

        if (parent is not null)
        {
            parent.Children.Add(item);
            parent.IsExpanded = true;
        }
        else if (item is ConnectionItemViewModel)
        {
            RootItems.Insert(RootItems.Count(i => i is ConnectionItemViewModel), item);
        }
        else
        {
            RootItems.Add(item);
        }

        RefreshAfterChange();
    }

    /// <summary>Wählt einen Eintrag aus und klappt alle Ordner darüber auf.</summary>
    private void Select(TreeItemViewModel item)
    {
        ClearSelection();
        for (var folder = item.Parent; folder is not null; folder = folder.Parent)
        {
            folder.IsExpanded = true;
        }

        item.IsSelected = true;
    }

    /// <summary>Zähler, Ordnerpfade und Statusleiste nach einer Änderung neu anzeigen.</summary>
    private void RefreshAfterChange()
    {
        foreach (var folder in AllFolders())
        {
            folder.RefreshCount();
        }

        foreach (var connection in AllConnections())
        {
            connection.Refresh();
        }

        OnPropertyChanged(nameof(SummaryText));
        OnPropertyChanged(nameof(RootFolders));

        // Umbenannte oder gelöschte Verbindungen: Trefferliste der laufenden Suche nachführen
        if (IsSearching)
        {
            ApplyFilter();
        }
    }

    /// <summary>
    /// Speichert den ganzen Baum. Ein Fehler (z. B. Datei gesperrt) wird verständlich gemeldet,
    /// die App läuft weiter. Die Änderung bleibt im Speicher und wird beim nächsten Speichern mitgeschrieben.
    /// </summary>
    private void Persist()
    {
        try
        {
            _save(CurrentNodes());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn("Verbindungen konnten nicht gespeichert werden", ex);
            _dialogs.ShowMessage(Strings.MainVm_SaveFailedTitle, Format(Strings.MainVm_SaveFailedMessage, ex.Message));
        }
    }

    /// <summary>Der aktuelle Baum als Daten (Reihenfolge der Ordnerinhalte vorher ins Model übernehmen).</summary>
    private List<TreeNode> CurrentNodes()
    {
        foreach (var folder in RootItems.OfType<FolderItemViewModel>())
        {
            folder.SyncChildrenToModel();
        }

        return [.. RootItems.Select(i => i.Node)];
    }

    /// <summary>Ändert sich der Zustand des aktiven Tabs (verbunden, getrennt ...), die Statusleiste nachführen.</summary>
    private void Tab_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (sender == SelectedTab && e.PropertyName == nameof(SessionTabViewModel.StatusLine))
        {
            UpdateStatus();
        }
    }

    private void UpdateStatus()
    {
        StatusText = SelectedTab?.StatusLine ?? Strings.MainVm_NoOpenConnection;
        SessionCountText = OpenTabs.Count switch
        {
            0 => string.Empty,
            1 => Strings.MainVm_OpenSessionsOne,
            var n => Format(Strings.MainVm_OpenSessionsMany, n),
        };
    }

    /// <summary>Anzahl Verbindungen in Ein- oder Mehrzahl, z. B. "1 Verbindung" oder "3 Verbindungen".</summary>
    private static string ConnectionCountText(int count) =>
        Format(count == 1 ? Strings.MainVm_ConnectionCountOne : Strings.MainVm_ConnectionCountMany, count);

    /// <summary>Setzt Werte in einen Text aus den Sprachdateien ein (Zahlen im Format der aktuellen Sprache).</summary>
    private static string Format(string format, params object?[] args) =>
        string.Format(CultureInfo.CurrentCulture, format, args);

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

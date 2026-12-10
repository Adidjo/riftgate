using CommunityToolkit.Mvvm.ComponentModel;

namespace Riftgate.ViewModels;

/// <summary>
/// Ein geöffneter Tab im Arbeitsbereich. In Phase 3 hängt hier die echte RDP-Sitzung dran.
/// </summary>
public sealed partial class SessionTabViewModel : ObservableObject
{
    public SessionTabViewModel(ConnectionItemViewModel connection)
    {
        Connection = connection;
    }

    /// <summary>Die Verbindung, zu der dieser Tab gehört.</summary>
    public ConnectionItemViewModel Connection { get; }

    public string Title => Connection.Name;

    /// <summary>Name des Ordners, wird im aktiven Tab grau neben dem Titel angezeigt.</summary>
    public string? FolderName => Connection.Parent?.Name;

    /// <summary>
    /// Ob dieser Tab der aktive ist. Alle Sitzungen liegen übereinander in einem Grid,
    /// nur die aktive ist sichtbar. So bleiben Sitzungen beim Tab-Wechsel erhalten.
    /// </summary>
    [ObservableProperty]
    public partial bool IsActive { get; set; }
}

using System.ComponentModel;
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

        // Wird die Verbindung umbenannt oder verschoben, sollen Titel und Ordner im Tab mitziehen
        Connection.PropertyChanged += Connection_PropertyChanged;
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

    /// <summary>Beim Schliessen des Tabs aufrufen, damit keine Ereignis-Verknüpfung übrig bleibt.</summary>
    public void Detach() => Connection.PropertyChanged -= Connection_PropertyChanged;

    private void Connection_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ConnectionItemViewModel.Name))
        {
            OnPropertyChanged(nameof(Title));
        }
        else if (e.PropertyName == nameof(ConnectionItemViewModel.FolderPath))
        {
            OnPropertyChanged(nameof(FolderName));
        }
    }
}

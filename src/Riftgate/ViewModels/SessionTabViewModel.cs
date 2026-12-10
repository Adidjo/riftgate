using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Riftgate.Resources;

namespace Riftgate.ViewModels;

/// <summary>Zustand einer Sitzung in einem Tab.</summary>
public enum SessionState
{
    /// <summary>Noch nicht gestartet.</summary>
    Idle,

    /// <summary>Verbindung wird aufgebaut.</summary>
    Connecting,

    /// <summary>Verbunden und angemeldet.</summary>
    Connected,

    /// <summary>Getrennt (normal oder wegen eines Fehlers).</summary>
    Disconnected,
}

/// <summary>
/// Ein geöffneter Tab im Arbeitsbereich.
/// Die eigentliche RDP-Sitzung (ActiveX-Control) gehört zur Ansicht <c>RdpSessionView</c>;
/// sie meldet ihren Zustand hierher, damit Tab-Leiste und Statusleiste ihn anzeigen können.
/// </summary>
public sealed partial class SessionTabViewModel : ObservableObject
{
    public SessionTabViewModel(ConnectionItemViewModel connection)
    {
        Connection = connection;

        // Wird die Verbindung umbenannt oder verschoben, sollen Titel und Ordner im Tab mitziehen
        Connection.PropertyChanged += Connection_PropertyChanged;
    }

    /// <summary>Die Ansicht soll die Verbindung (erneut) aufbauen.</summary>
    public event EventHandler? ReconnectRequested;

    /// <summary>Der Tab wurde geschlossen: Die Ansicht trennt die Sitzung und räumt auf.</summary>
    public event EventHandler? Closed;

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

    /// <summary>Aktueller Verbindungszustand.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsConnecting), nameof(IsConnected), nameof(IsDisconnected), nameof(StatusLine))]
    public partial SessionState State { get; private set; }

    /// <summary>Meldung nach einer Trennung (verständlicher Text mit Code), sonst leer.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusLine))]
    public partial string Message { get; private set; } = string.Empty;

    /// <summary>Ob die letzte Trennung ein Fehler war (rote statt neutrale Anzeige).</summary>
    [ObservableProperty]
    public partial bool IsError { get; private set; }

    public bool IsConnecting => State == SessionState.Connecting;

    public bool IsConnected => State == SessionState.Connected;

    public bool IsDisconnected => State == SessionState.Disconnected;

    /// <summary>Kurzer Zustandstext für die Statusleiste.</summary>
    public string StatusLine => string.Format(
        CultureInfo.CurrentCulture,
        State switch
        {
            SessionState.Connecting => Strings.Tab_StatusConnecting,
            SessionState.Connected => Strings.Tab_StatusConnected,
            SessionState.Disconnected => Strings.Tab_StatusDisconnected,
            _ => Strings.Tab_StatusOpened,
        },
        Title);

    /// <summary>Die Ansicht meldet: Verbindungsaufbau läuft.</summary>
    public void ReportConnecting()
    {
        Message = string.Empty;
        IsError = false;
        State = SessionState.Connecting;
    }

    /// <summary>Die Ansicht meldet: verbunden und angemeldet.</summary>
    public void ReportConnected()
    {
        Message = string.Empty;
        IsError = false;
        State = SessionState.Connected;
    }

    /// <summary>Die Ansicht meldet: getrennt, mit verständlicher Meldung.</summary>
    public void ReportDisconnected(string message, bool isError)
    {
        Message = message;
        IsError = isError;
        State = SessionState.Disconnected;
    }

    /// <summary>"Erneut verbinden" nach einer Trennung.</summary>
    [RelayCommand]
    private void Reconnect() => ReconnectRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Beim Schliessen des Tabs aufrufen: Ereignis-Verknüpfungen lösen und der Ansicht
    /// Bescheid geben, damit sie die Sitzung trennt.
    /// </summary>
    public void Detach()
    {
        Connection.PropertyChanged -= Connection_PropertyChanged;
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void Connection_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ConnectionItemViewModel.Name))
        {
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(StatusLine));
        }
        else if (e.PropertyName == nameof(ConnectionItemViewModel.FolderPath))
        {
            OnPropertyChanged(nameof(FolderName));
        }
    }
}

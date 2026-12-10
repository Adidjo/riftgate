using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Riftgate.Models;
using Riftgate.Services;
using Riftgate.ViewModels;

namespace Riftgate.Rdp;

/// <summary>
/// Zeigt eine RDP-Sitzung in einem Tab: erzeugt das RDP-Control, baut die Verbindung auf,
/// passt die Auflösung an die Fenstergrösse an und meldet den Zustand an das
/// <see cref="SessionTabViewModel"/>.
/// </summary>
/// <remarks>
/// Diese Klasse ist bewusst Code-Behind: Das ActiveX-Control ist ein Teil der Oberfläche und
/// lässt sich nicht sinnvoll im ViewModel halten. Jeder Fehler wird abgefangen und geloggt,
/// damit ein Verbindungsproblem nie die ganze App abstürzen lässt.
/// </remarks>
public partial class RdpSessionView : UserControl
{
    /// <summary>Wartezeit nach dem letzten Grössenwechsel, bevor die Auflösung angepasst wird.</summary>
    private static readonly TimeSpan ResizeDelay = TimeSpan.FromMilliseconds(400);

    /// <summary>
    /// So oft wird die Auflösung erneut versucht, solange der Server "noch nicht bereit" meldet
    /// (mit <see cref="ResizeDelay"/> ergibt das rund 8 Sekunden).
    /// </summary>
    private const int MaxResizeRetries = 20;

    private readonly DispatcherTimer _resizeTimer;

    /// <summary>Bisherige Wiederholungen für die aktuelle Auflösungsänderung.</summary>
    private int _resizeRetries;

    private RdpClientHost? _rdp;
    private SessionTabViewModel? _tab;

    /// <summary>True, sobald der Tab geschlossen wird: Ab dann keine Meldungen mehr anzeigen.</summary>
    private bool _isClosing;

    /// <summary>Ob die Anmeldung abgeschlossen ist. Erst dann darf die Auflösung angepasst werden.</summary>
    private bool _loginComplete;

    /// <summary>Notlösung aktiv: Der Server kann die Auflösung nicht ändern, das Bild wird skaliert.</summary>
    private bool _useSmartSizing;

    /// <summary>Nach einem schweren Fehler wird das Control beim nächsten Verbinden neu erzeugt.</summary>
    private bool _needsNewControl;

    /// <summary>Aktuelle Auflösung der Sitzung in Pixeln.</summary>
    private System.Drawing.Size _sessionSize;

    public RdpSessionView()
    {
        InitializeComponent();
        _resizeTimer = new DispatcherTimer { Interval = ResizeDelay };
        _resizeTimer.Tick += ResizeTimer_Tick;
    }

    private string ConnectionName => _tab?.Connection.Name ?? "?";

    // ===== Lebenszyklus =====

    private void View_Loaded(object sender, RoutedEventArgs e)
    {
        // Loaded kann mehrfach kommen; die Sitzung wird nur einmal gestartet
        if (_tab is not null || _isClosing || DataContext is not SessionTabViewModel tab)
        {
            return;
        }

        _tab = tab;
        tab.ReconnectRequested += Tab_ReconnectRequested;
        tab.Closed += Tab_Closed;
        LogHint.Text = Log.Directory is null ? string.Empty : $"Details stehen im Log: {Log.Directory}";

        if (CreateControl())
        {
            // Erst verbinden, wenn das Layout steht (dann kennt das Control seine Grösse)
            Dispatcher.BeginInvoke(Connect, DispatcherPriority.Loaded);
        }
    }

    /// <summary>Wird die Ansicht aus dem Fenster entfernt, die Sitzung sicher beenden.</summary>
    private void View_Unloaded(object sender, RoutedEventArgs e) => Release();

    /// <summary>Tab geschlossen: Sitzung trennen und aufräumen.</summary>
    private void Tab_Closed(object? sender, EventArgs e) => Release();

    private void Tab_ReconnectRequested(object? sender, EventArgs e)
    {
        if (_needsNewControl && !CreateControl())
        {
            return;
        }

        Connect();
    }

    // ===== Control erzeugen und verbinden =====

    /// <summary>Erzeugt das RDP-Control (bei Bedarf als Ersatz für ein defektes) und hängt es in den WindowsFormsHost.</summary>
    private bool CreateControl()
    {
        DisposeControl();
        try
        {
            var rdp = new RdpClientHost();
            rdp.Connecting += Rdp_Connecting;
            rdp.Connected += Rdp_Connected;
            rdp.LoginComplete += Rdp_LoginComplete;
            rdp.Disconnected += Rdp_Disconnected;
            rdp.FatalError += Rdp_FatalError;
            rdp.Warning += Rdp_Warning;
            rdp.LogonError += Rdp_LogonError;
            Host.Child = rdp;
            _rdp = rdp;
            _needsNewControl = false;
            return true;
        }
        catch (Exception ex)
        {
            Log.Error("RDP: Das Remotedesktop-Steuerelement von Windows konnte nicht geladen werden", ex);
            _tab?.ReportDisconnected(
                "Das Remotedesktop-Steuerelement von Windows konnte nicht geladen werden.", isError: true);
            _needsNewControl = true;
            return false;
        }
    }

    /// <summary>Prüft die Verbindungsdaten und startet den Aufbau, sobald das Control sichtbar ist.</summary>
    private void Connect()
    {
        if (_rdp is null || _tab is null || _isClosing)
        {
            return;
        }

        var model = _tab.Connection.Model;
        if (string.IsNullOrWhiteSpace(model.Host))
        {
            _tab.ReportDisconnected("Für diese Verbindung ist kein Host eingetragen. Bitte die Verbindung bearbeiten.", isError: true);
            return;
        }

        if (model.IsPasswordUnreadable)
        {
            Log.Warn($"RDP: „{model.Name}“ – gespeichertes Passwort ist auf diesem PC nicht lesbar, Verbindung nicht gestartet");
            _tab.ReportDisconnected(
                "Das gespeicherte Passwort kann auf diesem PC nicht gelesen werden. " +
                "Rechtsklick auf die Verbindung → „Passwort neu eingeben“.",
                isError: true);
            return;
        }

        _loginComplete = false;
        _resizeRetries = 0;

        // Zuerst den Zustand setzen (damit wird das Control sichtbar), dann nach dem Layout verbinden
        _tab.ReportConnecting();
        Dispatcher.BeginInvoke(() => StartConnection(model), DispatcherPriority.Background);
    }

    private void StartConnection(ConnectionNode model)
    {
        if (_rdp is null || _tab is null || _isClosing)
        {
            return;
        }

        try
        {
            if (!_rdp.IsReady)
            {
                _rdp.CreateControl();
            }

            if (!_rdp.IsReady)
            {
                throw new InvalidOperationException("Das RDP-Steuerelement wurde nicht erzeugt.");
            }

            _sessionSize = GetPixelSize();
            var user = string.IsNullOrEmpty(model.Domain) ? model.UserName : $@"{model.Domain}\{model.UserName}";

            // Kein Passwort im Log – nur, ob eines gespeichert ist
            Log.Info($"RDP: Verbinde mit „{model.Name}“ – {model.Host}:{model.Port}, Benutzer „{user}“, " +
                     $"{_sessionSize.Width}x{_sessionSize.Height}, Passwort gespeichert: {(model.HasPassword ? "ja" : "nein")}");

            _rdp.Configure(model.Host, model.Port, model.UserName, model.Domain, _sessionSize.Width, _sessionSize.Height);
            if (_useSmartSizing)
            {
                _rdp.EnableSmartSizing();
            }

            ApplyPassword(model);
            _rdp.Connect();
        }
        catch (Exception ex)
        {
            Log.Error($"RDP: Verbindungsaufbau zu „{model.Name}“ konnte nicht gestartet werden", ex);
            _tab.ReportDisconnected("Die Verbindung konnte nicht gestartet werden.", isError: true);
            _needsNewControl = true;
        }
    }

    /// <summary>
    /// Entschlüsselt das Passwort direkt vor dem Verbinden und übergibt es an das Control.
    /// Der Klartext lebt nur so kurz wie möglich.
    /// </summary>
    private void ApplyPassword(ConnectionNode model)
    {
        if (!model.HasPassword || _rdp is null)
        {
            return;
        }

        byte[]? plain = null;
        try
        {
            plain = CredentialProtector.Unprotect(model.EncryptedPassword!);

            // Ausnahme von der Regel "nur byte[]": ClearTextPassword verlangt einen String.
            // Er wird direkt im Aufruf erzeugt und nirgends gespeichert (siehe RdpClientHost.SetClearTextPassword).
            _rdp.SetClearTextPassword(Encoding.UTF8.GetString(plain));
        }
        catch (CryptographicException ex)
        {
            Log.Warn($"RDP: Passwort für „{model.Name}“ konnte nicht entschlüsselt werden – Verbindung ohne Passwort", ex);
        }
        finally
        {
            if (plain is not null)
            {
                CryptographicOperations.ZeroMemory(plain);
            }
        }
    }

    // ===== Ereignisse des RDP-Controls =====

    private void Rdp_Connecting(object? sender, EventArgs e) => Log.Info($"RDP: „{ConnectionName}“ – Verbindungsaufbau läuft");

    private void Rdp_Connected(object? sender, EventArgs e)
    {
        // Verbunden heisst: Das Bild des Servers ist da (evtl. noch der Anmeldebildschirm)
        Log.Info($"RDP: „{ConnectionName}“ – verbunden");
        _tab?.ReportConnected();
    }

    private void Rdp_LoginComplete(object? sender, EventArgs e)
    {
        Log.Info($"RDP: „{ConnectionName}“ – Anmeldung abgeschlossen");
        _loginComplete = true;
        _tab?.ReportConnected();

        // Falls sich die Fenstergrösse während des Verbindens geändert hat
        RestartResizeTimer();
    }

    private void Rdp_Disconnected(object? sender, int reason)
    {
        _loginComplete = false;
        _resizeTimer.Stop();

        if (_isClosing || _rdp is null || _tab is null)
        {
            Log.Info($"RDP: „{ConnectionName}“ – getrennt (Code {reason})");
            return;
        }

        var extended = _rdp.GetExtendedDisconnectReason();
        var windowsText = _rdp.GetErrorDescription(reason, extended);
        var info = RdpDisconnectReasons.Describe(reason, extended, windowsText);

        var logText = $"RDP: „{ConnectionName}“ – getrennt, Code {reason}, erweitert {extended}, Windows: {windowsText ?? "-"}";
        if (info.IsError)
        {
            Log.Warn(logText);
        }
        else
        {
            Log.Info(logText);
        }

        _tab.ReportDisconnected(info.Message, info.IsError);
    }

    private void Rdp_FatalError(object? sender, int errorCode)
    {
        Log.Error($"RDP: „{ConnectionName}“ – schwerer Fehler im Steuerelement, Code {errorCode}");
        _needsNewControl = true;
        if (!_isClosing)
        {
            _tab?.ReportDisconnected($"Schwerer Fehler im Remotedesktop-Steuerelement (Code {errorCode}).", isError: true);
        }
    }

    private void Rdp_Warning(object? sender, int warningCode) =>
        Log.Warn($"RDP: „{ConnectionName}“ – Warnung des Steuerelements, Code {warningCode}");

    private void Rdp_LogonError(object? sender, int errorCode) =>
        Log.Warn($"RDP: „{ConnectionName}“ – Anmeldefehler, Code {errorCode}");

    // ===== Auflösung an die Fenstergrösse anpassen =====

    private void Host_SizeChanged(object sender, SizeChangedEventArgs e) => RestartResizeTimer();

    /// <summary>Beim Ziehen am Fenster nicht bei jedem Pixel anpassen, sondern erst, wenn Ruhe ist.</summary>
    private void RestartResizeTimer()
    {
        if (!_loginComplete || _isClosing)
        {
            return;
        }

        // Neue Grösse: Wiederholungen neu zählen
        _resizeRetries = 0;
        _resizeTimer.Stop();
        _resizeTimer.Start();
    }

    private void ResizeTimer_Tick(object? sender, EventArgs e)
    {
        _resizeTimer.Stop();
        if (_rdp is null || !_loginComplete || _isClosing || _useSmartSizing)
        {
            return;
        }

        var size = GetPixelSize();
        if (size == _sessionSize || size.Width <= 0 || size.Height <= 0)
        {
            return;
        }

        switch (_rdp.TryUpdateResolution(size.Width, size.Height))
        {
            case ResizeResult.Done:
                if (_resizeRetries > 0)
                {
                    Log.Info($"RDP: „{ConnectionName}“ – Auflösung nach {_resizeRetries} Wiederholung(en) angepasst");
                }

                _resizeRetries = 0;
                _sessionSize = size;
                return;

            case ResizeResult.NotReadyYet when _resizeRetries < MaxResizeRetries:
                // Kurz nach der Anmeldung ist der Server oft noch nicht so weit: später nochmals versuchen
                _resizeRetries++;
                _resizeTimer.Start();
                return;
        }

        Log.Warn($"RDP: „{ConnectionName}“ – Auflösung kann nicht angepasst werden ({size.Width}x{size.Height})");

        // Server kann die Auflösung nicht ändern: ab jetzt das Bild skalieren
        try
        {
            _rdp.EnableSmartSizing();
            _useSmartSizing = true;
            Log.Info($"RDP: „{ConnectionName}“ – Bild wird skaliert (SmartSizing), Auflösung bleibt {_sessionSize.Width}x{_sessionSize.Height}");
        }
        catch (Exception ex)
        {
            Log.Warn($"RDP: „{ConnectionName}“ – SmartSizing konnte nicht eingeschaltet werden", ex);
        }
    }

    /// <summary>Grösse des Sitzungsbereichs in echten Bildschirmpixeln (WPF rechnet in geräteunabhängigen Einheiten).</summary>
    private System.Drawing.Size GetPixelSize()
    {
        if (_rdp is { ClientSize: { Width: > 0, Height: > 0 } clientSize })
        {
            return clientSize;
        }

        var dpi = VisualTreeHelper.GetDpi(this);
        return new System.Drawing.Size(
            (int)Math.Round(Host.ActualWidth * dpi.DpiScaleX),
            (int)Math.Round(Host.ActualHeight * dpi.DpiScaleY));
    }

    // ===== Aufräumen =====

    /// <summary>Trennt die Sitzung und gibt das Control frei. Darf mehrfach aufgerufen werden.</summary>
    private void Release()
    {
        if (_isClosing)
        {
            return;
        }

        _isClosing = true;
        _resizeTimer.Stop();

        if (_tab is not null)
        {
            _tab.ReconnectRequested -= Tab_ReconnectRequested;
            _tab.Closed -= Tab_Closed;
        }

        DisposeControl();
    }

    /// <summary>Trennt (falls verbunden) und entsorgt das aktuelle Control.</summary>
    private void DisposeControl()
    {
        var rdp = _rdp;
        if (rdp is null)
        {
            return;
        }

        _rdp = null;
        try
        {
            if (rdp.IsReady && rdp.ConnectionState != 0)
            {
                Log.Info($"RDP: „{ConnectionName}“ – wird getrennt");
                rdp.Disconnect();
            }
        }
        catch (Exception ex)
        {
            Log.Warn($"RDP: „{ConnectionName}“ – Trennen fehlgeschlagen", ex);
        }

        rdp.Connecting -= Rdp_Connecting;
        rdp.Connected -= Rdp_Connected;
        rdp.LoginComplete -= Rdp_LoginComplete;
        rdp.Disconnected -= Rdp_Disconnected;
        rdp.FatalError -= Rdp_FatalError;
        rdp.Warning -= Rdp_Warning;
        rdp.LogonError -= Rdp_LogonError;

        try
        {
            Host.Child = null;
            rdp.Dispose();
        }
        catch (Exception ex)
        {
            Log.Warn($"RDP: „{ConnectionName}“ – Steuerelement konnte nicht sauber freigegeben werden", ex);
        }
    }
}

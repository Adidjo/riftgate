using System.Runtime.InteropServices;
using System.Windows.Forms;
using Riftgate.Services;

namespace Riftgate.Rdp;

/// <summary>Ergebnis von <see cref="RdpClientHost.TryUpdateResolution"/>.</summary>
public enum ResizeResult
{
    /// <summary>Auflösung wurde angepasst.</summary>
    Done,

    /// <summary>Server noch nicht bereit, später erneut versuchen.</summary>
    NotReadyYet,

    /// <summary>Server kann die Auflösung nicht ändern.</summary>
    NotSupported,
}

/// <summary>
/// Windows-Forms-Hülle um das RDP-ActiveX-Control von Windows (mstscax.dll,
/// MsRdpClient9NotSafeForScripting). Wird in WPF über einen WindowsFormsHost angezeigt.
/// </summary>
/// <remarks>
/// Bewusst ohne COMReference/AxImp (funktioniert mit "dotnet build" nicht zuverlässig):
/// Das Control wird über seine CLSID erzeugt und per <c>dynamic</c> (Late Binding) angesprochen.
/// Tippfehler in Eigenschaftsnamen fallen deshalb erst zur Laufzeit auf – alle Aufrufe
/// stehen gesammelt in dieser Klasse.
/// Die Klasse ist public, damit der verschachtelte Ereignis-Empfänger für COM sichtbar ist.
/// </remarks>
public sealed class RdpClientHost : AxHost
{
    /// <summary>CLSID von MsRdpClient9NotSafeForScripting.</summary>
    private const string ClsId = "8B918B82-7985-4C24-89DF-C33AD2BBFBCD";

    /// <summary>Kleinste und grösste Desktopgrösse, die das Control akzeptiert.</summary>
    private const int MinDesktopSize = 200;
    private const int MaxDesktopSize = 8192;

    private ConnectionPointCookie? _eventCookie;
    private RdpEventSink? _eventSink;

    public RdpClientHost()
        : base(ClsId)
    {
    }

    public event EventHandler? Connecting;

    public event EventHandler? Connected;

    public event EventHandler? LoginComplete;

    /// <summary>Getrennt; Argument ist der Grund-Code (discReason).</summary>
    public event EventHandler<int>? Disconnected;

    public event EventHandler<int>? FatalError;

    public event EventHandler<int>? Warning;

    public event EventHandler<int>? LogonError;

    /// <summary>Ob das ActiveX-Control erzeugt wurde und angesprochen werden kann.</summary>
    public bool IsReady => GetOcx() is not null;

    /// <summary>0 = getrennt, 1 = verbunden, 2 = verbindet gerade.</summary>
    public int ConnectionState => (int)Ocx.Connected;

    private dynamic Ocx => GetOcx() ?? throw new InvalidOperationException("Das RDP-Steuerelement ist noch nicht bereit.");

    /// <summary>
    /// Setzt alle Verbindungsdaten ausser dem Passwort. Nur im getrennten Zustand aufrufen.
    /// </summary>
    public void Configure(string host, int port, string userName, string domain, int width, int height)
    {
        var ocx = Ocx;
        ocx.Server = host;
        ocx.UserName = userName;
        ocx.Domain = domain;
        ocx.DesktopWidth = ClampSize(width);
        ocx.DesktopHeight = ClampSize(height);
        ocx.ColorDepth = 32;

        var advanced = ocx.AdvancedSettings9;
        advanced.RDPPort = port;

        // CredSSP ist nötig für die Netzwerkebenen-Authentifizierung (NLA)
        advanced.EnableCredSspSupport = true;

        // 2 = Warnen, wenn sich der Server nicht ausweisen kann (Zertifikatsabfrage wie bei mstsc)
        advanced.AuthenticationLevel = 2;
        advanced.EnableAutoReconnect = true;
        advanced.RedirectClipboard = true;
        advanced.SmartSizing = false;

        // Tastenkombinationen (Windows-Taste, Alt+Tab, Win+E ...) an den Server schicken,
        // solange die Sitzung den Fokus hat. 1 = immer, 2 = nur im Vollbild (Standard), 0 = nie.
        // Nicht kritisch: Klappt es nicht, wird trotzdem verbunden.
        try
        {
            ocx.SecuredSettings2.KeyboardHookMode = 1;
        }
        catch (Exception ex) when (ex is COMException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
        {
            Log.Warn("RDP: Tastenkombinationen können nicht an den Server weitergegeben werden", ex);
        }
    }

    /// <summary>
    /// Übergibt das Passwort an das Control.
    /// </summary>
    /// <remarks>
    /// <b>Bekannte Einschränkung:</b> ClearTextPassword verlangt zwingend einen String, und ein
    /// .NET-String lässt sich nicht gezielt aus dem Speicher löschen. Der Aufrufer erzeugt den
    /// String deshalb direkt im Aufruf (keine Variable, kein Feld), sodass er sofort unerreichbar
    /// wird und vom Garbage Collector entfernt werden kann. Nie loggen, nie zwischenspeichern.
    /// </remarks>
    public void SetClearTextPassword(string password) => Ocx.AdvancedSettings9.ClearTextPassword = password;

    public void Connect() => Ocx.Connect();

    public void Disconnect() => Ocx.Disconnect();

    /// <summary>
    /// Passt die Auflösung der laufenden Sitzung an die neue Fenstergrösse an.
    /// </summary>
    /// <returns>
    /// <see cref="ResizeResult.NotReadyYet"/>, wenn der Server noch nicht bereit ist (typisch in den ersten
    /// Sekunden nach der Anmeldung) – dann später erneut versuchen. <see cref="ResizeResult.NotSupported"/>,
    /// wenn der Server das gar nicht kann (z. B. ältere Windows-Versionen).
    /// </returns>
    public ResizeResult TryUpdateResolution(int width, int height)
    {
        try
        {
            var w = (uint)ClampSize(width);
            var h = (uint)ClampSize(height);

            // Parameter: Desktop-Breite/-Höhe, physische Breite/Höhe, Ausrichtung, Desktop- und Geräteskalierung
            Ocx.UpdateSessionDisplaySettings(w, h, w, h, 0u, 100u, 100u);
            return ResizeResult.Done;
        }
        catch (COMException ex) when (ex.HResult == UnexpectedHResult)
        {
            // E_UNEXPECTED: Der Kanal für die Bildschirmanpassung ist noch nicht aufgebaut
            return ResizeResult.NotReadyYet;
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
        {
            Log.Warn($"RDP: Auflösung lässt sich nicht dynamisch anpassen ({width}x{height})", ex);
            return ResizeResult.NotSupported;
        }
    }

    /// <summary>HRESULT E_UNEXPECTED (0x8000FFFF).</summary>
    private const int UnexpectedHResult = unchecked((int)0x8000FFFF);

    /// <summary>Notlösung, wenn die Auflösung nicht angepasst werden kann: Bild skalieren.</summary>
    public void EnableSmartSizing() => Ocx.AdvancedSettings9.SmartSizing = true;

    /// <summary>Erweiterter Trenngrund des Servers (z. B. "Leerlauf-Zeitüberschreitung"), 0 wenn unbekannt.</summary>
    public int GetExtendedDisconnectReason()
    {
        try
        {
            return (int)Ocx.ExtendedDisconnectReason;
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
        {
            return 0;
        }
    }

    /// <summary>Beschreibung von Windows zu einem Trenngrund (in der Sprache von Windows) oder null.</summary>
    public string? GetErrorDescription(int reason, int extendedReason)
    {
        try
        {
            string? text = Ocx.GetErrorDescription((uint)reason, (uint)extendedReason);
            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
        {
            return null;
        }
    }

    /// <summary>Verbindet unsere Ereignis-Empfänger mit dem Control (wird von AxHost aufgerufen).</summary>
    protected override void CreateSink()
    {
        try
        {
            _eventSink = new RdpEventSink(this);
            _eventCookie = new ConnectionPointCookie(GetOcx()!, _eventSink, typeof(IMsTscAxEvents));
        }
        catch (Exception ex)
        {
            Log.Error("RDP: Ereignisse des Steuerelements konnten nicht verbunden werden", ex);
        }
    }

    /// <summary>Trennt die Ereignis-Empfänger wieder (wird von AxHost aufgerufen).</summary>
    protected override void DetachSink()
    {
        try
        {
            _eventCookie?.Disconnect();
        }
        catch (Exception ex)
        {
            Log.Warn("RDP: Ereignisse konnten nicht sauber getrennt werden", ex);
        }

        _eventCookie = null;
        _eventSink = null;
    }

    /// <summary>Gerade Zahl zwischen 200 und 8192 (Vorgabe des Controls).</summary>
    private static int ClampSize(int value) => Math.Clamp(value, MinDesktopSize, MaxDesktopSize) & ~1;

    /// <summary>
    /// Führt ein Ereignis aus. Ein Fehler im eigenen Code darf nicht ins ActiveX-Control
    /// zurücklaufen (das würde ihn verschlucken oder das Control stören), darum hier abfangen und loggen.
    /// </summary>
    private static void Raise(string name, Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Log.Error($"RDP: Fehler bei der Verarbeitung von {name}", ex);
        }
    }

    /// <summary>
    /// Empfängt die Ereignisse des ActiveX-Controls und gibt sie als .NET-Ereignisse weiter.
    /// Muss für COM sichtbar sein, damit das Control die Methoden aufrufen kann.
    /// </summary>
    [ComVisible(true)]
    [ClassInterface(ClassInterfaceType.None)]
    public sealed class RdpEventSink(RdpClientHost owner) : IMsTscAxEvents
    {
        public void OnConnecting() => Raise(nameof(OnConnecting), () => owner.Connecting?.Invoke(owner, EventArgs.Empty));

        public void OnConnected() => Raise(nameof(OnConnected), () => owner.Connected?.Invoke(owner, EventArgs.Empty));

        public void OnLoginComplete() => Raise(nameof(OnLoginComplete), () => owner.LoginComplete?.Invoke(owner, EventArgs.Empty));

        public void OnDisconnected(int discReason) => Raise(nameof(OnDisconnected), () => owner.Disconnected?.Invoke(owner, discReason));

        public void OnFatalError(int errorCode) => Raise(nameof(OnFatalError), () => owner.FatalError?.Invoke(owner, errorCode));

        public void OnWarning(int warningCode) => Raise(nameof(OnWarning), () => owner.Warning?.Invoke(owner, warningCode));

        public void OnLogonError(int lError) => Raise(nameof(OnLogonError), () => owner.LogonError?.Invoke(owner, lError));
    }
}

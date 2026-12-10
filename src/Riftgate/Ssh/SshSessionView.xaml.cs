using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Riftgate.Models;
using Riftgate.Resources;
using Riftgate.Services;
using Riftgate.ViewModels;
using Riftgate.Views;

namespace Riftgate.Ssh;

/// <summary>
/// Zeigt eine SSH-Sitzung in einem Tab: Terminal-Anzeige (xterm.js in WebView2) plus
/// SSH-Verbindung (<see cref="SshConnection"/>). Meldet den Zustand an das <see cref="SessionTabViewModel"/>.
/// </summary>
/// <remarks>
/// <para>Ablauf: WebView2 starten → terminal.html laden → die Seite meldet "ready" mit ihrer Grösse →
/// Passwort holen (gespeichert oder Abfrage) → im Hintergrund verbinden (Server-Schlüssel prüfen) →
/// Ausgaben des Servers an die Seite, Tastatureingaben der Seite an den Server.</para>
/// <para>Wie bei RDP ist das bewusst Code-Behind: WebView2 ist Teil der Oberfläche. Jeder Fehler wird
/// abgefangen und geloggt, damit ein Verbindungsproblem nie die App abstürzen lässt. Kein Passwort im Log.</para>
/// </remarks>
public partial class SshSessionView : UserControl
{
    /// <summary>Erfundene Adresse, unter der WebView2 den Ordner "Terminal" der App bereitstellt (kein Internet).</summary>
    private const string VirtualHost = "riftgate-terminal.example";

    private const string PageOrigin = "https://" + VirtualHost + "/";

    /// <summary>Eine gemeinsame WebView2-Umgebung für alle SSH-Tabs (spart Speicher und Startzeit).</summary>
    private static Task<CoreWebView2Environment>? _environment;

    private readonly IDialogService _dialogs = new DialogService();

    /// <summary>Ausgaben des Servers, die noch nicht an die Seite geschickt wurden.</summary>
    private readonly Lock _outputLock = new();
    private readonly MemoryStream _pendingOutput = new();
    private bool _flushScheduled;

    private SessionTabViewModel? _tab;
    private SshConnection? _connection;

    /// <summary>True, sobald die Terminal-Seite geladen ist und "ready" gemeldet hat.</summary>
    private bool _pageReady;

    /// <summary>WebView2 konnte nicht gestartet werden: beim "Erneut verbinden" nochmals versuchen.</summary>
    private bool _webViewFailed;

    /// <summary>Ein Verbindungsaufbau läuft gerade (gegen doppelte Versuche).</summary>
    private bool _connecting;

    /// <summary>Schon einmal verbunden: Beim nächsten Verbinden den Bildschirm leeren.</summary>
    private bool _hadSession;

    /// <summary>True, sobald der Tab geschlossen wird: Ab dann keine Meldungen mehr anzeigen.</summary>
    private bool _isClosing;

    /// <summary>Aktuelle Terminal-Grösse in Zeichen und Zeilen (meldet die Seite).</summary>
    private int _columns = 120;
    private int _rows = 30;

    public SshSessionView()
    {
        InitializeComponent();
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
        ThemeService.Applied += ThemeService_Applied;

        // Zustand gleich auf "Verbinde …", damit der Balken schon beim Laden der Anzeige erscheint
        tab.ReportConnecting();
        _ = InitializeWebViewAsync();
    }

    /// <summary>Wird die Ansicht aus dem Fenster entfernt, die Sitzung sicher beenden.</summary>
    private void View_Unloaded(object sender, RoutedEventArgs e) => Release();

    /// <summary>Tab geschlossen: Sitzung trennen und aufräumen.</summary>
    private void Tab_Closed(object? sender, EventArgs e) => Release();

    private void Tab_ReconnectRequested(object? sender, EventArgs e)
    {
        if (_webViewFailed)
        {
            _tab?.ReportConnecting();
            _ = InitializeWebViewAsync();
            return;
        }

        if (_pageReady)
        {
            _ = ConnectAsync();
        }
    }

    // ===== Terminal-Anzeige (WebView2) =====

    /// <summary>Startet WebView2 und lädt die Terminal-Seite. Danach meldet die Seite "ready".</summary>
    private async Task InitializeWebViewAsync()
    {
        _webViewFailed = false;
        try
        {
            // Gleiche Hintergrundfarbe wie das Terminal, damit beim Laden nichts weiss aufblitzt
            WebView.DefaultBackgroundColor = ToDrawingColor(GetColor("SessionBackgroundBrush"));
            WebView.AllowExternalDrop = false;

            await WebView.EnsureCoreWebView2Async(await GetEnvironmentAsync());
            if (_isClosing)
            {
                return;
            }

            var core = WebView.CoreWebView2;
            ConfigureSettings(core.Settings);

            // Nur die eigene Seite aus dem Ordner "Terminal" der App, sonst nichts
            core.SetVirtualHostNameToFolderMapping(
                VirtualHost,
                Path.Combine(AppContext.BaseDirectory, "Terminal"),
                CoreWebView2HostResourceAccessKind.Deny);
            core.NavigationStarting += (_, args) =>
            {
                if (!args.Uri.StartsWith(PageOrigin, StringComparison.OrdinalIgnoreCase))
                {
                    Log.Warn($"SSH: Terminal wollte zu einer fremden Adresse wechseln – blockiert");
                    args.Cancel = true;
                }
            };
            core.NewWindowRequested += (_, args) => args.Handled = true;
            core.ProcessFailed += Core_ProcessFailed;
            core.WebMessageReceived += Core_WebMessageReceived;
            core.Navigate(PageOrigin + "terminal.html");
        }
        catch (WebView2RuntimeNotFoundException ex)
        {
            Log.Error("SSH: Die WebView2-Laufzeit von Microsoft ist nicht installiert", ex);
            ShowWebViewError(Strings.Ssh_WebViewMissing);
        }
        catch (Exception ex)
        {
            Log.Error("SSH: Die Terminal-Anzeige (WebView2) konnte nicht gestartet werden", ex);
            ShowWebViewError(Strings.Ssh_TerminalLoadFailed);
        }
    }

    private void ShowWebViewError(string message)
    {
        _webViewFailed = true;

        // Beim nächsten Versuch die Umgebung neu erzeugen (z. B. nachdem die Laufzeit installiert wurde)
        _environment = null;
        if (!_isClosing)
        {
            _tab?.ReportDisconnected(message, isError: true);
        }
    }

    /// <summary>Gemeinsame WebView2-Umgebung; Arbeitsordner unter %LocalAppData%\Riftgate\WebView2.</summary>
    private static Task<CoreWebView2Environment> GetEnvironmentAsync() =>
        _environment ??= CoreWebView2Environment.CreateAsync(
            browserExecutableFolder: null,
            userDataFolder: Path.Combine(AppPaths.LocalCacheDirectory, "WebView2"));

    /// <summary>Alles abschalten, was ein Terminal nicht braucht (Browser-Menüs, Zoom, Entwicklertools …).</summary>
    private static void ConfigureSettings(CoreWebView2Settings settings)
    {
#if DEBUG
        settings.AreDevToolsEnabled = true;
#else
        settings.AreDevToolsEnabled = false;
#endif
        settings.AreDefaultContextMenusEnabled = false;
        settings.AreBrowserAcceleratorKeysEnabled = false;
        settings.AreDefaultScriptDialogsEnabled = false;
        settings.AreHostObjectsAllowed = false;
        settings.IsStatusBarEnabled = false;
        settings.IsZoomControlEnabled = false;
        settings.IsPinchZoomEnabled = false;
        settings.IsSwipeNavigationEnabled = false;
        settings.IsGeneralAutofillEnabled = false;
        settings.IsPasswordAutosaveEnabled = false;
        settings.IsWebMessageEnabled = true;
    }

    private void Core_ProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs e)
    {
        Log.Error($"SSH: „{ConnectionName}“ – Terminal-Anzeige abgestürzt ({e.ProcessFailedKind}, {e.Reason})");
        if (_isClosing)
        {
            return;
        }

        // Die Verbindung kann ohne Anzeige nicht weiterlaufen
        _pageReady = false;
        CloseConnection();
        WebView.Reload();
    }

    // ===== Nachrichten der Terminal-Seite =====

    private void Core_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        // Nur Nachrichten der eigenen Seite annehmen
        if (_isClosing || !e.Source.StartsWith(PageOrigin, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            using var document = JsonDocument.Parse(e.WebMessageAsJson);
            var message = document.RootElement;
            switch (GetString(message, "type"))
            {
                case "ready":
                    _columns = GetInt(message, "cols", _columns);
                    _rows = GetInt(message, "rows", _rows);
                    _pageReady = true;
                    SendTheme();
                    _ = ConnectAsync();
                    break;

                case "input":
                    _connection?.Send(Encoding.UTF8.GetBytes(GetString(message, "data") ?? string.Empty));
                    break;

                case "binary":
                    // Rohe Bytes (z. B. Mausmeldungen): jedes Zeichen ist genau ein Byte
                    _connection?.Send(Encoding.Latin1.GetBytes(GetString(message, "data") ?? string.Empty));
                    break;

                case "resize":
                    _columns = GetInt(message, "cols", _columns);
                    _rows = GetInt(message, "rows", _rows);
                    _connection?.Resize(_columns, _rows);
                    break;

                case "copy":
                    CopyToClipboard(GetString(message, "text"));
                    break;

                case "paste":
                    PasteFromClipboard();
                    break;

                case "shortcut":
                    SwitchTab(GetString(message, "name") == "nextTab");
                    break;
            }
        }
        catch (JsonException ex)
        {
            Log.Warn("SSH: Unlesbare Nachricht der Terminal-Anzeige", ex);
        }
    }

    private static string? GetString(JsonElement message, string name) =>
        message.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static int GetInt(JsonElement message, string name, int fallback) =>
        message.TryGetProperty(name, out var value) && value.TryGetInt32(out var number) && number > 0 ? number : fallback;

    /// <summary>Schickt eine Nachricht an die Terminal-Seite (nur im UI-Thread).</summary>
    private void Post(object message)
    {
        if (_isClosing || !_pageReady || WebView.CoreWebView2 is null)
        {
            return;
        }

        try
        {
            WebView.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(message));
        }
        catch (Exception ex) when (ex is InvalidOperationException or COMException)
        {
            Log.Warn("SSH: Nachricht an die Terminal-Anzeige fehlgeschlagen", ex);
        }
    }

    // ===== Verbinden =====

    /// <summary>Holt das Passwort und baut die Verbindung im Hintergrund auf.</summary>
    private async Task ConnectAsync()
    {
        if (_tab is null || _isClosing || _connecting || _connection is not null)
        {
            return;
        }

        var model = _tab.Connection.Model;
        if (!CanConnect(model, out var problem))
        {
            _tab.ReportDisconnected(problem, isError: true);
            return;
        }

        var password = GetPassword(model);
        if (password is null)
        {
            // Passwortabfrage abgebrochen: kein Fehler, einfach nicht verbunden
            Log.Info($"SSH: „{model.Name}“ – Passwortabfrage abgebrochen");
            _tab.ReportDisconnected(Strings.Ssh_PasswordCanceled, isError: false);
            return;
        }

        _connecting = true;
        _tab.ReportConnecting();
        if (_hadSession)
        {
            // Nach "Erneut verbinden" mit leerem Bildschirm beginnen
            Post(new { type = "reset" });
        }

        var host = model.Host.Trim();
        var port = model.Port;
        var user = model.UserName.Trim();
        var hostKeyRejected = false;

        // Kein Passwort im Log – nur, ob eines gespeichert ist
        Log.Info($"SSH: Verbinde mit „{model.Name}“ – {host}:{port}, Benutzer „{user}“, " +
                 $"{_columns}x{_rows}, Passwort gespeichert: {(model.HasPassword ? "ja" : "nein")}");

        try
        {
            var connection = await Task.Run(() => SshConnection.Open(
                host,
                port,
                user,
                password,
                key =>
                {
                    // Kommt aus dem Hintergrund: Rückfrage im UI-Thread zeigen und auf die Antwort warten
                    var accepted = Dispatcher.Invoke(() => !_isClosing && HostKeyVerifier.Verify(key, KnownHostsStore.Shared, _dialogs));
                    hostKeyRejected = !accepted;
                    return accepted;
                },
                _columns,
                _rows));

            if (_isClosing)
            {
                _ = Task.Run(connection.Dispose);
                return;
            }

            _connection = connection;
            _hadSession = true;
            connection.DataReceived += Connection_DataReceived;
            connection.Closed += error => Dispatcher.BeginInvoke(() => Connection_Closed(connection, error));

            // Falls sich die Grösse während des Verbindens geändert hat
            connection.Resize(_columns, _rows);

            Log.Info($"SSH: „{model.Name}“ – verbunden");
            _tab.ReportConnected();
            if (_tab.IsActive)
            {
                WebView.Focus();
                Post(new { type = "focus" });
            }
        }
        catch (Exception ex)
        {
            // Jeder Fehler beim Verbinden wird verständlich gemeldet, die App läuft weiter
            var message = hostKeyRejected ? Strings.Ssh_HostKeyRejected : SshErrorMessages.Describe(ex, host, port);
            Log.Warn($"SSH: „{model.Name}“ – Verbindung fehlgeschlagen: {message}", ex);
            if (!_isClosing)
            {
                _tab.ReportDisconnected(message, isError: !hostKeyRejected);
            }
        }
        finally
        {
            // Klartext-Passwort sofort überschreiben (SSH.NET hat dasselbe Array verwendet)
            CryptographicOperations.ZeroMemory(password);
            _connecting = false;
        }
    }

    /// <summary>Prüft, ob die Verbindungsdaten für SSH reichen. Sonst eine verständliche Meldung.</summary>
    private static bool CanConnect(ConnectionNode model, out string problem)
    {
        problem = string.Empty;
        if (string.IsNullOrWhiteSpace(model.Host))
        {
            problem = Strings.Rdp_NoHost;
        }
        else if (string.IsNullOrWhiteSpace(model.UserName))
        {
            problem = Strings.Ssh_NoUser;
        }
        else if (model.IsPasswordUnreadable)
        {
            Log.Warn($"SSH: „{model.Name}“ – gespeichertes Passwort ist auf diesem PC nicht lesbar, Verbindung nicht gestartet");
            problem = Strings.Rdp_PasswordUnreadable;
        }

        return problem.Length == 0;
    }

    /// <summary>
    /// Gespeichertes Passwort entschlüsseln oder, wenn keines gespeichert ist, einmalig nachfragen.
    /// Liefert UTF-8-Bytes, die nach dem Verbinden überschrieben werden; null bei Abbrechen.
    /// </summary>
    private byte[]? GetPassword(ConnectionNode model)
    {
        if (model.HasPassword)
        {
            try
            {
                return CredentialProtector.Unprotect(model.EncryptedPassword!);
            }
            catch (CryptographicException ex)
            {
                Log.Warn($"SSH: Passwort für „{model.Name}“ konnte nicht entschlüsselt werden – es wird nachgefragt", ex);
            }
        }

        var target = $"{model.UserName.Trim()}@{model.Host.Trim()}";
        return _dialogs.AskForPassword(
            Strings.Ssh_PasswordTitle,
            string.Format(CultureInfo.CurrentCulture, Strings.Ssh_PasswordPrompt, target));
    }

    // ===== Laufende Sitzung =====

    /// <summary>
    /// Ausgabe des Servers (Hintergrund-Thread). Wird gesammelt und gebündelt an die Seite geschickt,
    /// damit bei viel Ausgabe (z. B. "cat" einer grossen Datei) die Oberfläche flüssig bleibt.
    /// </summary>
    private void Connection_DataReceived(byte[] data)
    {
        lock (_outputLock)
        {
            _pendingOutput.Write(data);
            if (_flushScheduled)
            {
                return;
            }

            _flushScheduled = true;
        }

        Dispatcher.BeginInvoke(FlushOutput, DispatcherPriority.Background);
    }

    private void FlushOutput()
    {
        byte[] chunk;
        lock (_outputLock)
        {
            chunk = _pendingOutput.ToArray();
            _pendingOutput.SetLength(0);
            _flushScheduled = false;
        }

        if (chunk.Length > 0)
        {
            // Als Base64: Die Seite gibt die Bytes direkt an xterm.js (UTF-8 auch über Paketgrenzen korrekt)
            Post(new { type = "output", data = Convert.ToBase64String(chunk) });
        }
    }

    /// <summary>Sitzung beendet ("exit") oder abgerissen (UI-Thread).</summary>
    private void Connection_Closed(SshConnection connection, Exception? error)
    {
        if (connection != _connection)
        {
            return;
        }

        // Letzte Ausgabe noch anzeigen (z. B. "logout")
        FlushOutput();
        CloseConnection();
        if (_isClosing || _tab is null)
        {
            return;
        }

        if (error is null)
        {
            Log.Info($"SSH: „{ConnectionName}“ – Sitzung beendet");
            _tab.ReportDisconnected(Strings.Ssh_SessionEnded, isError: false);
        }
        else
        {
            var message = SshErrorMessages.Describe(error, _tab.Connection.Model.Host, _tab.Connection.Model.Port);
            Log.Warn($"SSH: „{ConnectionName}“ – Verbindung getrennt: {message}", error);
            _tab.ReportDisconnected(message, isError: true);
        }
    }

    /// <summary>Trennt die aktuelle Verbindung im Hintergrund (Trennen kann kurz dauern).</summary>
    private void CloseConnection()
    {
        var connection = _connection;
        if (connection is null)
        {
            return;
        }

        _connection = null;
        connection.DataReceived -= Connection_DataReceived;
        _ = Task.Run(connection.Dispose);
    }

    // ===== Zwischenablage, Tabs, Design =====

    private static void CopyToClipboard(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        try
        {
            Clipboard.SetText(text);
        }
        catch (ExternalException ex)
        {
            // Zwischenablage gerade von einem anderen Programm belegt
            Log.Warn("SSH: Kopieren in die Zwischenablage fehlgeschlagen", ex);
        }
    }

    private void PasteFromClipboard()
    {
        try
        {
            if (Clipboard.ContainsText())
            {
                Post(new { type = "paste", text = Clipboard.GetText() });
            }
        }
        catch (ExternalException ex)
        {
            Log.Warn("SSH: Einfügen aus der Zwischenablage fehlgeschlagen", ex);
        }
    }

    /// <summary>Ctrl+Tab / Ctrl+Shift+Tab im Terminal: Tab in Riftgate wechseln.</summary>
    private void SwitchTab(bool forward)
    {
        if (Window.GetWindow(this) is MainWindow window)
        {
            window.SwitchTabFromSession(forward);
        }
    }

    private void ThemeService_Applied(object? sender, EventArgs e) => SendTheme();

    /// <summary>Schickt die Farben des aktuellen Designs an das Terminal.</summary>
    private void SendTheme()
    {
        var background = GetColor("SessionBackgroundBrush");
        var accent = GetColor("AccentBrush");
        WebView.DefaultBackgroundColor = ToDrawingColor(background);

        // Dunkles Design, wenn der Hintergrund dunkel ist (dann passt die helle Schrift-Palette)
        var isDark = (0.299 * background.R) + (0.587 * background.G) + (0.114 * background.B) < 128;
        Post(new
        {
            type = "theme",
            dark = isDark,
            background = ToHex(background),
            foreground = ToHex(GetColor("TextPrimaryBrush")),
            cursor = ToHex(accent),
            selection = ToHex(accent) + "66",
        });
    }

    private Color GetColor(string brushKey) =>
        TryFindResource(brushKey) is SolidColorBrush brush ? brush.Color : Colors.Black;

    private static string ToHex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    private static System.Drawing.Color ToDrawingColor(Color color) => System.Drawing.Color.FromArgb(color.R, color.G, color.B);

    // ===== Aufräumen =====

    /// <summary>Trennt die Sitzung und gibt WebView2 frei. Darf mehrfach aufgerufen werden.</summary>
    private void Release()
    {
        if (_isClosing)
        {
            return;
        }

        _isClosing = true;
        ThemeService.Applied -= ThemeService_Applied;
        if (_tab is not null)
        {
            _tab.ReconnectRequested -= Tab_ReconnectRequested;
            _tab.Closed -= Tab_Closed;
        }

        if (_connection is not null)
        {
            Log.Info($"SSH: „{ConnectionName}“ – wird getrennt");
        }

        CloseConnection();
        try
        {
            WebView.Dispose();
        }
        catch (Exception ex)
        {
            Log.Warn($"SSH: „{ConnectionName}“ – Terminal-Anzeige konnte nicht sauber freigegeben werden", ex);
        }
    }
}

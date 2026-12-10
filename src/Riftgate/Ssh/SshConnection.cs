using Renci.SshNet;
using Renci.SshNet.Common;
using Riftgate.Services;

namespace Riftgate.Ssh;

/// <summary>Der Schlüssel, mit dem sich ein Server beim Verbinden ausweist.</summary>
/// <param name="Host">Host, wie er in der Verbindung steht.</param>
/// <param name="Port">Port der Verbindung.</param>
/// <param name="KeyType">Art des Schlüssels, z. B. "ssh-ed25519".</param>
/// <param name="Fingerprint">SHA256-Fingerabdruck (Base64 ohne "=", ohne "SHA256:").</param>
public sealed record ServerKey(string Host, int Port, string KeyType, string Fingerprint);

/// <summary>
/// Eine SSH-Sitzung mit interaktiver Shell (SSH.NET), ohne Oberfläche.
/// </summary>
/// <remarks>
/// <para>Ablauf: <see cref="Open"/> (blockiert, darum im Hintergrund aufrufen) baut die Verbindung
/// auf, prüft den Server-Schlüssel, meldet sich an und öffnet ein Terminal ("xterm-256color").
/// Danach liest ein eigener Hintergrund-Thread laufend die Ausgabe und meldet sie per
/// <see cref="DataReceived"/>. Endet die Sitzung, kommt <see cref="Closed"/>.</para>
/// <para>Beide Ereignisse kommen aus einem Hintergrund-Thread – die Oberfläche muss sie selbst in
/// ihren Thread holen.</para>
/// </remarks>
public sealed class SshConnection : IDisposable
{
    /// <summary>So lange wird höchstens auf den Server gewartet.</summary>
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(15);

    /// <summary>Lebenszeichen, damit eine tote Verbindung (z. B. Netz weg) bemerkt wird.</summary>
    private static readonly TimeSpan KeepAliveInterval = TimeSpan.FromSeconds(30);

    private readonly SshClient _client;
    private readonly ShellStream _shell;
    private readonly Lock _writeLock = new();

    /// <summary>Letzter Fehler, den SSH.NET im Hintergrund gemeldet hat (z. B. Verbindung abgerissen).</summary>
    private Exception? _backgroundError;

    private volatile bool _disposed;

    private SshConnection(SshClient client, ShellStream shell)
    {
        _client = client;
        _shell = shell;
        _client.ErrorOccurred += (_, e) => _backgroundError ??= e.Exception;
    }

    /// <summary>Neue Ausgabe des Servers (rohe Bytes, meist UTF-8). Kommt aus einem Hintergrund-Thread.</summary>
    public event Action<byte[]>? DataReceived;

    /// <summary>
    /// Die Sitzung ist zu Ende. Null = normal beendet (z. B. "exit"), sonst der Fehler.
    /// Kommt aus einem Hintergrund-Thread; nicht nach <see cref="Dispose"/>.
    /// </summary>
    public event Action<Exception?>? Closed;

    /// <summary>
    /// Baut die Verbindung auf und öffnet eine Shell. <b>Blockiert</b> bis zur Anmeldung.
    /// </summary>
    /// <param name="host">Hostname oder IP.</param>
    /// <param name="port">SSH-Port (meist 22).</param>
    /// <param name="userName">Benutzername auf dem Server.</param>
    /// <param name="password">
    /// Passwort als UTF-8-Bytes. SSH.NET verwendet dieses Array direkt (keine Kopie als String).
    /// Der Aufrufer überschreibt es nach der Rückkehr mit Nullen – die Anmeldung ist dann vorbei.
    /// </param>
    /// <param name="verifyHostKey">
    /// Entscheidet, ob dem Server-Schlüssel vertraut wird. Wird während des Aufbaus aus einem
    /// Hintergrund-Thread aufgerufen. False bricht die Verbindung ab.
    /// </param>
    /// <param name="columns">Breite des Terminals in Zeichen.</param>
    /// <param name="rows">Höhe des Terminals in Zeilen.</param>
    public static SshConnection Open(
        string host,
        int port,
        string userName,
        byte[] password,
        Func<ServerKey, bool> verifyHostKey,
        int columns,
        int rows)
    {
        using var passwordMethod = new PasswordAuthenticationMethod(userName, password);
        var info = new ConnectionInfo(host, port, userName, passwordMethod) { Timeout = ConnectTimeout };

        var client = new SshClient(info) { KeepAliveInterval = KeepAliveInterval };
        client.HostKeyReceived += (_, e) =>
            e.CanTrust = verifyHostKey(new ServerKey(host, port, e.HostKeyName, e.FingerPrintSHA256));

        try
        {
            client.Connect();
            var shell = client.CreateShellStream("xterm-256color", (uint)Math.Max(columns, 1), (uint)Math.Max(rows, 1), 0, 0, 64 * 1024);
            var connection = new SshConnection(client, shell);
            connection.StartReading();
            return connection;
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    /// <summary>Schickt Tastatureingaben an den Server. Fehler (Verbindung schon weg) werden nur geloggt.</summary>
    public void Send(byte[] data)
    {
        if (_disposed || data.Length == 0)
        {
            return;
        }

        try
        {
            lock (_writeLock)
            {
                _shell.Write(data, 0, data.Length);
                _shell.Flush();
            }
        }
        catch (Exception ex) when (ex is SshException or ObjectDisposedException or System.IO.IOException or InvalidOperationException)
        {
            Log.Warn("SSH: Eingabe konnte nicht gesendet werden (Verbindung getrennt?)", ex);
        }
    }

    /// <summary>Meldet dem Server die neue Grösse des Terminals (z. B. nach einer Fenster-Änderung).</summary>
    public void Resize(int columns, int rows)
    {
        if (_disposed || columns <= 0 || rows <= 0)
        {
            return;
        }

        try
        {
            _shell.ChangeWindowSize((uint)columns, (uint)rows, 0, 0);
        }
        catch (Exception ex) when (ex is SshException or ObjectDisposedException or InvalidOperationException)
        {
            Log.Warn("SSH: Neue Terminal-Grösse konnte nicht gemeldet werden", ex);
        }
    }

    /// <summary>Trennt die Verbindung. Kann kurz blockieren, darum möglichst im Hintergrund aufrufen.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        try
        {
            _shell.Dispose();
            if (_client.IsConnected)
            {
                _client.Disconnect();
            }
        }
        catch (Exception ex)
        {
            // Beim Aufräumen nie abstürzen
            Log.Warn("SSH: Trennen fehlgeschlagen", ex);
        }
        finally
        {
            _client.Dispose();
        }
    }

    /// <summary>Startet den Lese-Thread. Read() blockiert, bis Daten da sind oder die Shell endet.</summary>
    private void StartReading()
    {
        var thread = new Thread(ReadLoop) { IsBackground = true, Name = "SSH lesen" };
        thread.Start();
    }

    private void ReadLoop()
    {
        var buffer = new byte[16 * 1024];
        Exception? error = null;
        try
        {
            int count;
            while ((count = _shell.Read(buffer, 0, buffer.Length)) > 0)
            {
                DataReceived?.Invoke(buffer.AsSpan(0, count).ToArray());
            }
        }
        catch (Exception ex)
        {
            // Nach Dispose ist ein Fehler hier normal (Stream wurde geschlossen)
            error = ex;
        }

        if (!_disposed)
        {
            Closed?.Invoke(_backgroundError ?? error);
        }
    }
}

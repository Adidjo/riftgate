using System.Globalization;

namespace Riftgate.Rdp;

/// <summary>Verständliche Meldung zu einer RDP-Trennung.</summary>
/// <param name="Message">Text für den Benutzer (ohne technische Details ausser dem Code).</param>
/// <param name="IsError">False bei normalem Ende (selbst getrennt, abgemeldet), sonst true.</param>
public sealed record RdpDisconnectInfo(string Message, bool IsError);

/// <summary>
/// Übersetzt die Trenn-Codes des RDP-Controls (discReason und ExtendedDisconnectReason)
/// in verständliche Meldungen auf Deutsch und Englisch.
/// </summary>
/// <remarks>
/// Die Texte wandern in Phase 5 in die Sprachdateien (resx). Für Codes, die hier fehlen,
/// wird die Beschreibung von Windows verwendet (in der Sprache von Windows).
/// </remarks>
public static class RdpDisconnectReasons
{
    /// <summary>Selbst getrennt (Tab geschlossen, "Trennen").</summary>
    public const int LocalDisconnect = 1;

    /// <summary>Auf dem Server getrennt oder abgemeldet.</summary>
    public const int RemoteByUser = 2;

    /// <summary>Vom Server getrennt; Details stehen im erweiterten Grund.</summary>
    public const int RemoteByServer = 3;

    /// <summary>Meldungen zu discReason: Code → (Deutsch, Englisch, ist Fehler).</summary>
    private static readonly Dictionary<int, (string De, string En, bool IsError)> Reasons = new()
    {
        [LocalDisconnect] = ("Die Verbindung wurde getrennt.", "The connection was closed.", false),
        [RemoteByUser] = ("Die Sitzung wurde auf dem Server getrennt oder abgemeldet.", "The session was disconnected or logged off on the server.", false),
        [RemoteByServer] = ("Der Server hat die Verbindung getrennt.", "The server closed the connection.", true),
        [260] = ("Der Servername konnte nicht gefunden werden. Bitte Host/IP prüfen.", "The server name could not be found. Please check the host/IP.", true),
        [520] = ("Der Server wurde nicht gefunden. Bitte Host/IP prüfen.", "The server was not found. Please check the host/IP.", true),
        [516] = ("Der Server ist nicht erreichbar. Läuft er, ist Remotedesktop aktiviert, stimmt der Port und lässt die Firewall die Verbindung zu?",
                 "The server cannot be reached. Is it running, is Remote Desktop enabled, is the port correct and does the firewall allow the connection?", true),
        [264] = ("Zeitüberschreitung beim Verbinden. Der Server antwortet nicht.", "The connection timed out. The server does not respond.", true),
        [1796] = ("Zeitüberschreitung beim Verbinden. Der Server antwortet nicht.", "The connection timed out. The server does not respond.", true),
        [776] = ("Die IP-Adresse ist ungültig.", "The IP address is invalid.", true),
        [1028] = ("Die Netzwerkverbindung wurde unterbrochen.", "The network connection was interrupted.", true),
        [2308] = ("Die Netzwerkverbindung wurde unterbrochen.", "The network connection was interrupted.", true),
        [1030] = ("Sicherheitsfehler beim Verbindungsaufbau (Verschlüsselung oder Zertifikat).", "A security error occurred while connecting (encryption or certificate).", true),
        [2055] = ("Anmeldung fehlgeschlagen: Benutzername oder Passwort ist falsch.", "Logon failed: the user name or password is incorrect.", true),
        [2567] = ("Anmeldung fehlgeschlagen: Diesen Benutzer gibt es nicht.", "Logon failed: this user does not exist.", true),
        [2823] = ("Das Benutzerkonto ist deaktiviert.", "The user account is disabled.", true),
        [3079] = ("Das Benutzerkonto unterliegt Einschränkungen (z. B. Anmeldezeiten).", "The user account is restricted (e.g. logon hours).", true),
        [3335] = ("Das Benutzerkonto ist gesperrt.", "The user account is locked out.", true),
        [3591] = ("Das Benutzerkonto ist abgelaufen.", "The user account has expired.", true),
        [3847] = ("Das Passwort ist abgelaufen und muss geändert werden.", "The password has expired and must be changed.", true),
        [4615] = ("Das Passwort muss vor der ersten Anmeldung geändert werden.", "The password must be changed before the first logon.", true),
        [2056] = ("Problem mit der Remotedesktop-Lizenzierung auf dem Server.", "Remote Desktop licensing problem on the server.", true),
        [2312] = ("Problem mit der Remotedesktop-Lizenzierung auf dem Server (Zeitüberschreitung).", "Remote Desktop licensing problem on the server (timeout).", true),
    };

    /// <summary>Meldungen zum erweiterten Grund (ExtendedDisconnectReason) des Servers.</summary>
    private static readonly Dictionary<int, (string De, string En, bool IsError)> ExtendedReasons = new()
    {
        [1] = ("Die Sitzung wurde von einem Administrator oder Programm getrennt.", "The session was disconnected by an administrator or program.", false),
        [2] = ("Die Sitzung wurde von einem Administrator oder Programm abgemeldet.", "The session was logged off by an administrator or program.", false),
        [3] = ("Die Sitzung wurde wegen Inaktivität getrennt.", "The session was disconnected because it was idle.", false),
        [4] = ("Die Anmeldung hat zu lange gedauert.", "The logon took too long.", true),
        [5] = ("Jemand anderes hat sich mit dieser Sitzung verbunden.", "Another user connected to this session.", false),
        [6] = ("Dem Server fehlt Arbeitsspeicher.", "The server is out of memory.", true),
        [7] = ("Der Server hat die Verbindung abgelehnt.", "The server denied the connection.", true),
        [9] = ("Dieser Benutzer darf sich nicht per Remotedesktop an diesem Server anmelden.", "This user is not allowed to log on to this server via Remote Desktop.", true),
        [11] = ("Die Sitzung wurde auf dem Server getrennt.", "The session was disconnected on the server.", false),
        [12] = ("Der Benutzer hat sich abgemeldet.", "The user logged off.", false),
    };

    /// <summary>
    /// Liefert die Meldung zu einem Trenn-Code.
    /// </summary>
    /// <param name="reason">discReason aus dem Ereignis OnDisconnected.</param>
    /// <param name="extendedReason">ExtendedDisconnectReason des Controls (0 = keiner).</param>
    /// <param name="windowsDescription">Beschreibung von Windows (GetErrorDescription) als Ersatz, falls bekannt.</param>
    /// <param name="culture">Sprache; null = Sprache der Oberfläche.</param>
    public static RdpDisconnectInfo Describe(int reason, int extendedReason, string? windowsDescription, CultureInfo? culture = null)
    {
        var german = (culture ?? CultureInfo.CurrentUICulture).TwoLetterISOLanguageName == "de";
        string Pick((string De, string En, bool) entry) => german ? entry.De : entry.En;

        // Ein bekannter Grund vom Server ist genauer als der allgemeine Code
        if (reason is RemoteByUser or RemoteByServer && ExtendedReasons.TryGetValue(extendedReason, out var ext))
        {
            return new RdpDisconnectInfo(Pick(ext), ext.IsError);
        }

        if (Reasons.TryGetValue(reason, out var known))
        {
            var message = Pick(known);
            return new RdpDisconnectInfo(known.IsError ? $"{message} ({Code(reason, extendedReason)})" : message, known.IsError);
        }

        // Unbekannter Code: Text von Windows, sonst allgemeine Meldung – immer mit Code für die Fehlersuche
        var fallback = !string.IsNullOrWhiteSpace(windowsDescription)
            ? windowsDescription
            : german ? "Die Verbindung wurde unerwartet getrennt." : "The connection was closed unexpectedly.";
        return new RdpDisconnectInfo($"{fallback} ({Code(reason, extendedReason)})", true);
    }

    private static string Code(int reason, int extendedReason) =>
        extendedReason == 0 ? $"Code {reason}" : $"Code {reason}/{extendedReason}";
}

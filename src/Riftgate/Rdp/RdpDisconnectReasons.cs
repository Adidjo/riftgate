using System.Globalization;
using Riftgate.Resources;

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
/// Die Texte stehen in den Sprachdateien (Resources/Strings*.resx): pro Code ein Schlüssel
/// "RdpReason_&lt;Code&gt;" bzw. "RdpReason_Ext_&lt;Code&gt;". Hier steht nur, welche Codes bekannt sind
/// und ob sie als Fehler gelten. Für Codes, die hier fehlen, wird die Beschreibung von Windows
/// verwendet (in der Sprache von Windows).
/// </remarks>
public static class RdpDisconnectReasons
{
    /// <summary>Selbst getrennt (Tab geschlossen, "Trennen").</summary>
    public const int LocalDisconnect = 1;

    /// <summary>Auf dem Server getrennt oder abgemeldet.</summary>
    public const int RemoteByUser = 2;

    /// <summary>Vom Server getrennt; Details stehen im erweiterten Grund.</summary>
    public const int RemoteByServer = 3;

    /// <summary>Bekannte discReason-Codes: Code → ist Fehler. Text unter "RdpReason_&lt;Code&gt;".</summary>
    private static readonly Dictionary<int, bool> Reasons = new()
    {
        [LocalDisconnect] = false,
        [RemoteByUser] = false,
        [RemoteByServer] = true,
        [260] = true,
        [520] = true,
        [516] = true,
        [264] = true,
        [1796] = true,
        [776] = true,
        [1028] = true,
        [2308] = true,
        [1030] = true,
        [2055] = true,
        [2567] = true,
        [2823] = true,
        [3079] = true,
        [3335] = true,
        [3591] = true,
        [3847] = true,
        [4615] = true,
        [2056] = true,
        [2312] = true,
    };

    /// <summary>Bekannte erweiterte Gründe (ExtendedDisconnectReason): Code → ist Fehler. Text unter "RdpReason_Ext_&lt;Code&gt;".</summary>
    private static readonly Dictionary<int, bool> ExtendedReasons = new()
    {
        [1] = false,
        [2] = false,
        [3] = false,
        [4] = true,
        [5] = false,
        [6] = true,
        [7] = true,
        [9] = true,
        [11] = false,
        [12] = false,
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
        var uiCulture = culture ?? CultureInfo.CurrentUICulture;

        // Text aus der Sprachdatei; fehlt er (sollte nie passieren), wenigstens den Schlüssel zeigen
        string Text(string key) => Strings.ResourceManager.GetString(key, uiCulture) ?? key;

        // Ein bekannter Grund vom Server ist genauer als der allgemeine Code
        if (reason is RemoteByUser or RemoteByServer && ExtendedReasons.TryGetValue(extendedReason, out var extIsError))
        {
            return new RdpDisconnectInfo(Text($"RdpReason_Ext_{extendedReason.ToString(CultureInfo.InvariantCulture)}"), extIsError);
        }

        if (Reasons.TryGetValue(reason, out var isError))
        {
            var message = Text($"RdpReason_{reason.ToString(CultureInfo.InvariantCulture)}");
            return new RdpDisconnectInfo(isError ? $"{message} ({Code(reason, extendedReason)})" : message, isError);
        }

        // Unbekannter Code: Text von Windows, sonst allgemeine Meldung – immer mit Code für die Fehlersuche
        var fallback = !string.IsNullOrWhiteSpace(windowsDescription)
            ? windowsDescription
            : Text("RdpReason_Unexpected");
        return new RdpDisconnectInfo($"{fallback} ({Code(reason, extendedReason)})", true);
    }

    private static string Code(int reason, int extendedReason) =>
        extendedReason == 0 ? $"Code {reason}" : $"Code {reason}/{extendedReason}";
}

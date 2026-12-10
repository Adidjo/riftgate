using System.Text.Json.Serialization;

namespace Riftgate.Models;

/// <summary>
/// Verbindungsprotokoll einer Verbindung. Im JSON als Text ("Rdp"/"Ssh") gespeichert,
/// damit die Datei lesbar bleibt und eine neue Reihenfolge der Werte nichts kaputt macht.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<Protocol>))]
public enum Protocol
{
    /// <summary>Remote Desktop (Windows), Standard-Port 3389.</summary>
    Rdp,

    /// <summary>Secure Shell (Linux, Netzwerkgeräte), Standard-Port 22.</summary>
    Ssh,
}

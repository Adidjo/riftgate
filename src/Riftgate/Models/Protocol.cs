namespace Riftgate.Models;

/// <summary>
/// Verbindungsprotokoll einer Verbindung.
/// </summary>
public enum Protocol
{
    /// <summary>Remote Desktop (Windows), Standard-Port 3389.</summary>
    Rdp,

    /// <summary>Secure Shell (Linux, Netzwerkgeräte), Standard-Port 22.</summary>
    Ssh,
}

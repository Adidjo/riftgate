namespace Riftgate.Models;

/// <summary>
/// Eine gespeicherte Verbindung (RDP oder SSH).
/// Das Passwort fehlt hier absichtlich: Es kommt in Phase 2 dazu und wird dann
/// nur verschlüsselt (DPAPI) gehalten, nie als Klartext.
/// </summary>
public sealed class ConnectionNode : TreeNode
{
    public Protocol Protocol { get; set; } = Protocol.Rdp;

    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = 3389;

    public string UserName { get; set; } = string.Empty;

    public string Domain { get; set; } = string.Empty;

    public string Notes { get; set; } = string.Empty;
}

using System.Text.Json.Serialization;

namespace Riftgate.Models;

/// <summary>
/// Eine gespeicherte Verbindung (RDP oder SSH).
/// Das Passwort liegt nur verschlüsselt (DPAPI) vor, nie als Klartext.
/// </summary>
public sealed class ConnectionNode : TreeNode
{
    public Protocol Protocol { get; set; } = Protocol.Rdp;

    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = 3389;

    public string UserName { get; set; } = string.Empty;

    public string Domain { get; set; } = string.Empty;

    public string Notes { get; set; } = string.Empty;

    /// <summary>
    /// Mit DPAPI verschlüsseltes Passwort oder null, wenn keines gespeichert ist.
    /// System.Text.Json schreibt ein byte[] automatisch als Base64 in die Datei.
    /// Entschlüsseln nur über <see cref="Services.CredentialProtector"/> direkt vor dem Verbinden.
    /// </summary>
    public byte[]? EncryptedPassword { get; set; }

    /// <summary>Ob ein (verschlüsseltes) Passwort gespeichert ist.</summary>
    [JsonIgnore]
    public bool HasPassword => EncryptedPassword is { Length: > 0 };

    /// <summary>
    /// True, wenn das gespeicherte Passwort auf diesem PC/Benutzerkonto nicht entschlüsselt
    /// werden kann (z. B. nach einem PC-Wechsel). Wird beim Laden ermittelt, nicht gespeichert.
    /// </summary>
    [JsonIgnore]
    public bool IsPasswordUnreadable { get; set; }
}

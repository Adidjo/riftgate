using System.Security.Cryptography;
using System.Text;

namespace Riftgate.Services;

/// <summary>
/// Ver- und entschlüsselt Passwörter mit Windows DPAPI (an Benutzerkonto und PC gebunden).
/// </summary>
/// <remarks>
/// Regeln:
/// <list type="bullet">
/// <item>Im Speicher und in der Datei liegt nur der verschlüsselte Blob (byte[]).</item>
/// <item>Entschlüsseln erst direkt vor dem Verbindungsaufbau. Das Ergebnis ist ein byte[] (UTF-8),
/// das der Aufrufer danach mit <see cref="CryptographicOperations.ZeroMemory"/> überschreiben muss.</item>
/// <item>Kein SecureString (von Microsoft für neuen Code nicht mehr empfohlen).</item>
/// </list>
/// </remarks>
public static class CredentialProtector
{
    /// <summary>
    /// App-spezifische Zusatzdaten ("Entropy") für DPAPI. Ein anderes Programm desselben
    /// Benutzers kann unsere Blobs damit nicht einfach entschlüsseln. Nie ändern, sonst
    /// sind alle gespeicherten Passwörter unlesbar.
    /// </summary>
    private static readonly byte[] Entropy = "Riftgate.Credentials.v1"u8.ToArray();

    /// <summary>
    /// Verschlüsselt ein Passwort. Der übergebene String lässt sich in .NET nicht löschen;
    /// er stammt aus der PasswordBox und sollte vom Aufrufer nicht länger als nötig gehalten werden.
    /// Die UTF-8-Kopie, die hier entsteht, wird sofort überschrieben.
    /// </summary>
    public static byte[] Protect(string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        var plain = Encoding.UTF8.GetBytes(password);
        try
        {
            return ProtectedData.Protect(plain, Entropy, DataProtectionScope.CurrentUser);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
        }
    }

    /// <summary>
    /// Verschlüsselt ein Passwort, das schon als UTF-8-Bytes vorliegt (z. B. aus einer Import-Datei).
    /// Die übergebenen Bytes werden nicht verändert; der Aufrufer überschreibt sie danach selbst.
    /// </summary>
    public static byte[] Protect(byte[] plainUtf8)
    {
        ArgumentNullException.ThrowIfNull(plainUtf8);
        return ProtectedData.Protect(plainUtf8, Entropy, DataProtectionScope.CurrentUser);
    }

    /// <summary>
    /// Entschlüsselt einen Blob. Liefert das Passwort als UTF-8-Bytes.
    /// <b>Der Aufrufer muss das Ergebnis nach Gebrauch mit
    /// <see cref="CryptographicOperations.ZeroMemory"/> überschreiben.</b>
    /// </summary>
    /// <exception cref="CryptographicException">Der Blob stammt von einem anderen PC/Benutzer oder ist beschädigt.</exception>
    public static byte[] Unprotect(byte[] encrypted)
    {
        ArgumentNullException.ThrowIfNull(encrypted);
        return ProtectedData.Unprotect(encrypted, Entropy, DataProtectionScope.CurrentUser);
    }

    /// <summary>
    /// Prüft, ob ein Blob auf diesem PC mit diesem Benutzerkonto entschlüsselt werden kann.
    /// Der Klartext wird dabei sofort wieder überschrieben.
    /// </summary>
    public static bool CanUnprotect(byte[] encrypted)
    {
        try
        {
            var plain = Unprotect(encrypted);
            CryptographicOperations.ZeroMemory(plain);
            return true;
        }
        catch (CryptographicException)
        {
            // Typisch nach einem PC-Wechsel: DPAPI-Schlüssel gehört zu einem anderen Konto/PC
            return false;
        }
    }
}

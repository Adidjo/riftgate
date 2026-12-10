using System.Buffers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Riftgate.Models;

namespace Riftgate.Services;

/// <summary>Was in einer Export-Datei steckt (für die Meldung nach Export und Import).</summary>
/// <param name="Connections">Anzahl Verbindungen.</param>
/// <param name="Folders">Anzahl Ordner (auch verschachtelte).</param>
/// <param name="Passwords">Anzahl Verbindungen mit Passwort in der Datei.</param>
/// <param name="SkippedPasswords">Passwörter, die nicht mitgenommen werden konnten (auf diesem PC nicht lesbar).</param>
public sealed record ExportSummary(int Connections, int Folders, int Passwords, int SkippedPasswords);

/// <summary>Die Datei ist keine (lesbare) Riftgate-Export-Datei.</summary>
public sealed class ExportFormatException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>Das Master-Passwort ist falsch (oder die Datei wurde verändert).</summary>
public sealed class WrongMasterPasswordException() : Exception("Master-Passwort falsch oder Datei verändert");

/// <summary>Kopf einer Export-Datei. Der eigentliche Inhalt steht verschlüsselt in <see cref="Data"/>.</summary>
public sealed class ExportFileEnvelope
{
    public string Format { get; set; } = string.Empty;

    public int SchemaVersion { get; set; }

    public DateTimeOffset ExportedAt { get; set; }

    /// <summary>Ob Passwörter enthalten sind (dann ist der Inhalt immer verschlüsselt).</summary>
    public bool ContainsPasswords { get; set; }

    /// <summary>Verfahren und Zufallswerte der Verschlüsselung; null bei "Export ohne Passwörter".</summary>
    public ExportEncryption? Encryption { get; set; }

    /// <summary>Verschlüsselter Inhalt (bei Verschlüsselung).</summary>
    public byte[]? Data { get; set; }

    /// <summary>Unverschlüsselter Inhalt (nur bei "Export ohne Passwörter").</summary>
    public List<TreeNode>? Items { get; set; }
}

/// <summary>Angaben zur Verschlüsselung einer Export-Datei (alles öffentlich, nichts davon ist geheim).</summary>
public sealed class ExportEncryption
{
    public string Kdf { get; set; } = string.Empty;

    public int Iterations { get; set; }

    public byte[] Salt { get; set; } = [];

    public string Cipher { get; set; } = string.Empty;

    public byte[] Nonce { get; set; } = [];

    public byte[] Tag { get; set; } = [];
}

/// <summary>
/// Export und Import aller Verbindungen als Datei, z. B. für den Umzug auf einen neuen PC.
/// </summary>
/// <remarks>
/// <para><b>Mit Passwörtern:</b> Der Inhalt wird mit AES-256-GCM verschlüsselt. Den Schlüssel liefert
/// PBKDF2-SHA256 mit <see cref="Iterations"/> Durchläufen aus dem Master-Passwort; Salt (16 Byte) und
/// Nonce (12 Byte) sind bei jedem Export neu und zufällig. GCM erkennt auch jede Veränderung der Datei.
/// Die Kopfdaten (Format, Version, Durchläufe) sind als "Associated Data" mit geschützt.</para>
/// <para>Die DPAPI-Passwörter werden dafür entschlüsselt und als Bytes (nie als String) direkt in den
/// Inhalt geschrieben. Alle Klartext-Puffer werden danach mit Nullen überschrieben.</para>
/// <para><b>Ohne Passwörter:</b> nicht verschlüsselt, enthält nur Namen, Hosts, Benutzer und Notizen.</para>
/// </remarks>
public static class ConnectionExport
{
    /// <summary>Kennung im Feld "format".</summary>
    public const string FormatName = "riftgate-export";

    /// <summary>Aktuelle Version des Export-Formats.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>PBKDF2-Durchläufe (Empfehlung OWASP 2023 für PBKDF2-HMAC-SHA256: 600 000).</summary>
    public const int Iterations = 600_000;

    /// <summary>Höchstwert beim Import, damit eine manipulierte Datei die App nicht minutenlang blockiert.</summary>
    private const int MaxIterations = 10_000_000;

    private const string KdfName = "PBKDF2-SHA256";
    private const string CipherName = "AES-256-GCM";
    private const int KeySize = 32;
    private const int SaltSize = 16;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    /// <summary>Mindestlänge des Master-Passworts in Zeichen.</summary>
    public const int MinMasterPasswordLength = 8;

    /// <summary>
    /// Erzeugt den Inhalt einer Export-Datei.
    /// </summary>
    /// <param name="items">Einträge der obersten Ebene (werden nicht verändert).</param>
    /// <param name="masterPassword">
    /// Master-Passwort als UTF-8-Bytes: Export mit Passwörtern, verschlüsselt. Null: Export ohne Passwörter,
    /// unverschlüsselt. Der Aufrufer überschreibt die Bytes danach.
    /// </param>
    /// <param name="summary">Was exportiert wurde.</param>
    public static byte[] Create(IReadOnlyList<TreeNode> items, byte[]? masterPassword, out ExportSummary summary)
    {
        // Kopie ohne DPAPI-Blobs: Die sind auf einem anderen PC ohnehin nicht lesbar
        var copy = CloneWithoutPasswords(items);
        var connections = TreeNode.AllConnections(items).ToList();
        var folderCount = CountFolders(items);

        if (masterPassword is null)
        {
            summary = new ExportSummary(connections.Count, folderCount, 0, 0);
            var plainEnvelope = new ExportFileEnvelope
            {
                Format = FormatName,
                SchemaVersion = CurrentSchemaVersion,
                ExportedAt = DateTimeOffset.Now,
                ContainsPasswords = false,
                Items = copy,
            };
            return JsonSerializer.SerializeToUtf8Bytes(plainEnvelope, JsonDefaults.Options);
        }

        // Grosser Startpuffer: Muss er nicht wachsen, bleiben keine alten Kopien mit Passwörtern im Speicher liegen
        var payload = new ArrayBufferWriter<byte>(256 * 1024);
        try
        {
            var (passwords, skipped) = WritePayload(payload, copy, connections);
            summary = new ExportSummary(connections.Count, folderCount, passwords, skipped);

            var encryption = new ExportEncryption
            {
                Kdf = KdfName,
                Iterations = Iterations,
                Salt = RandomNumberGenerator.GetBytes(SaltSize),
                Cipher = CipherName,
                Nonce = RandomNumberGenerator.GetBytes(NonceSize),
                Tag = new byte[TagSize],
            };

            var cipherText = new byte[payload.WrittenCount];
            Encrypt(masterPassword, encryption, payload.WrittenSpan, cipherText);

            var envelope = new ExportFileEnvelope
            {
                Format = FormatName,
                SchemaVersion = CurrentSchemaVersion,
                ExportedAt = DateTimeOffset.Now,
                ContainsPasswords = true,
                Encryption = encryption,
                Data = cipherText,
            };
            return JsonSerializer.SerializeToUtf8Bytes(envelope, JsonDefaults.Options);
        }
        finally
        {
            // Klartext (mit Passwörtern) überschreiben: Clear() füllt den beschriebenen Teil mit Nullen
            payload.Clear();
        }
    }

    /// <summary>Liest den Kopf einer Export-Datei (ohne zu entschlüsseln).</summary>
    /// <exception cref="ExportFormatException">Keine gültige Riftgate-Export-Datei.</exception>
    public static ExportFileEnvelope ReadEnvelope(byte[] file)
    {
        ExportFileEnvelope? envelope;
        try
        {
            envelope = JsonSerializer.Deserialize<ExportFileEnvelope>(file, JsonDefaults.Options);
        }
        catch (JsonException ex)
        {
            throw new ExportFormatException("Kein gültiges JSON", ex);
        }

        if (envelope is null || envelope.Format != FormatName)
        {
            throw new ExportFormatException("Keine Riftgate-Export-Datei");
        }

        if (envelope.SchemaVersion is < 1 or > CurrentSchemaVersion)
        {
            throw new ExportFormatException($"Version {envelope.SchemaVersion} wird nicht unterstützt");
        }

        var encrypted = envelope.Encryption is not null;
        if (encrypted ? envelope.Data is null : envelope.Items is null)
        {
            throw new ExportFormatException("Inhalt fehlt");
        }

        return envelope;
    }

    /// <summary>
    /// Liest die Einträge aus einer Export-Datei. Passwörter werden dabei sofort für diesen PC
    /// mit DPAPI verschlüsselt. Alle Einträge bekommen ihre IDs aus der Datei.
    /// </summary>
    /// <param name="envelope">Ergebnis von <see cref="ReadEnvelope"/>.</param>
    /// <param name="masterPassword">Master-Passwort (UTF-8), nötig wenn <see cref="ExportFileEnvelope.Encryption"/> gesetzt ist.</param>
    /// <param name="summary">Was importiert wurde.</param>
    /// <exception cref="WrongMasterPasswordException">Master-Passwort falsch oder Datei verändert.</exception>
    /// <exception cref="ExportFormatException">Inhalt unlesbar oder Verfahren unbekannt.</exception>
    public static List<TreeNode> Open(ExportFileEnvelope envelope, byte[]? masterPassword, out ExportSummary summary)
    {
        if (envelope.Encryption is null)
        {
            var plainItems = envelope.Items ?? [];
            foreach (var connection in TreeNode.AllConnections(plainItems))
            {
                // Sollte nicht vorkommen; sicherheitshalber keine fremden Blobs übernehmen
                connection.EncryptedPassword = null;
            }

            summary = new ExportSummary(TreeNode.AllConnections(plainItems).Count(), CountFolders(plainItems), 0, 0);
            return plainItems;
        }

        ArgumentNullException.ThrowIfNull(masterPassword);
        var encryption = envelope.Encryption;
        if (encryption.Kdf != KdfName || encryption.Cipher != CipherName ||
            encryption.Iterations is < Iterations or > MaxIterations ||
            encryption.Salt.Length != SaltSize || encryption.Nonce.Length != NonceSize || encryption.Tag.Length != TagSize)
        {
            throw new ExportFormatException("Unbekanntes Verschlüsselungsverfahren");
        }

        var cipherText = envelope.Data!;
        var payload = new byte[cipherText.Length];
        try
        {
            Decrypt(masterPassword, encryption, cipherText, payload);
            var items = ReadPayload(payload, out var passwordCount);
            summary = new ExportSummary(TreeNode.AllConnections(items).Count(), CountFolders(items), passwordCount, 0);
            return items;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(payload);
        }
    }

    // ===== Verschlüsselung =====

    private static void Encrypt(byte[] masterPassword, ExportEncryption encryption, ReadOnlySpan<byte> plain, byte[] cipherText)
    {
        var key = DeriveKey(masterPassword, encryption);
        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Encrypt(encryption.Nonce, plain, cipherText, encryption.Tag, AssociatedData(encryption));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    private static void Decrypt(byte[] masterPassword, ExportEncryption encryption, byte[] cipherText, byte[] plain)
    {
        var key = DeriveKey(masterPassword, encryption);
        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Decrypt(encryption.Nonce, cipherText, encryption.Tag, plain, AssociatedData(encryption));
        }
        catch (AuthenticationTagMismatchException)
        {
            // Bei GCM nicht unterscheidbar: falsches Passwort oder veränderte Datei
            throw new WrongMasterPasswordException();
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    private static byte[] DeriveKey(byte[] masterPassword, ExportEncryption encryption) =>
        Rfc2898DeriveBytes.Pbkdf2(masterPassword, encryption.Salt, encryption.Iterations, HashAlgorithmName.SHA256, KeySize);

    /// <summary>Kopfdaten, die mit geschützt werden: Ändert jemand z. B. die Durchläufe, schlägt das Entschlüsseln fehl.</summary>
    private static byte[] AssociatedData(ExportEncryption encryption) =>
        Encoding.UTF8.GetBytes($"{FormatName}|{CurrentSchemaVersion}|{encryption.Kdf}|{encryption.Iterations}|{encryption.Cipher}");

    // ===== Inhalt (Klartext innerhalb der Verschlüsselung) =====
    // Aufbau: { "items": [ … wie in connections.json, ohne Passwörter … ], "passwords": { "<id>": "<Base64>" } }

    /// <summary>Schreibt den Inhalt. Passwörter gehen als Bytes direkt in den Puffer, ohne String.</summary>
    private static (int Written, int Skipped) WritePayload(IBufferWriter<byte> buffer, List<TreeNode> items, List<ConnectionNode> originals)
    {
        var written = 0;
        var skipped = 0;
        using var writer = new Utf8JsonWriter(buffer);
        writer.WriteStartObject();
        writer.WritePropertyName("items");
        JsonSerializer.Serialize(writer, items, JsonDefaults.Options);

        writer.WriteStartObject("passwords");
        foreach (var connection in originals.Where(c => c.HasPassword))
        {
            byte[]? plain = null;
            try
            {
                plain = CredentialProtector.Unprotect(connection.EncryptedPassword!);
                writer.WriteBase64String(connection.Id.ToString(), plain);
                written++;
            }
            catch (CryptographicException)
            {
                // Passwort ist auf diesem PC nicht lesbar: Verbindung ohne Passwort exportieren
                skipped++;
            }
            finally
            {
                if (plain is not null)
                {
                    CryptographicOperations.ZeroMemory(plain);
                }
            }
        }

        writer.WriteEndObject();
        writer.WriteEndObject();
        writer.Flush();
        return (written, skipped);
    }

    /// <summary>Liest den entschlüsselten Inhalt und verschlüsselt die Passwörter mit DPAPI für diesen PC.</summary>
    private static List<TreeNode> ReadPayload(byte[] payload, out int passwordCount)
    {
        passwordCount = 0;
        try
        {
            using var document = JsonDocument.Parse(payload);
            var root = document.RootElement;
            var items = root.GetProperty("items").Deserialize<List<TreeNode>>(JsonDefaults.Options) ?? [];
            var byId = TreeNode.AllConnections(items).GroupBy(c => c.Id).ToDictionary(g => g.Key, g => g.First());

            foreach (var connection in byId.Values)
            {
                connection.EncryptedPassword = null;
            }

            if (root.TryGetProperty("passwords", out var passwords))
            {
                foreach (var entry in passwords.EnumerateObject())
                {
                    if (!Guid.TryParse(entry.Name, out var id) || !byId.TryGetValue(id, out var connection))
                    {
                        continue;
                    }

                    var plain = entry.Value.GetBytesFromBase64();
                    try
                    {
                        connection.EncryptedPassword = CredentialProtector.Protect(plain);
                        passwordCount++;
                    }
                    finally
                    {
                        CryptographicOperations.ZeroMemory(plain);
                    }
                }
            }

            return items;
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            throw new ExportFormatException("Inhalt unlesbar", ex);
        }
    }

    // ===== Hilfsfunktionen =====

    /// <summary>Tiefe Kopie aller Einträge, bei der keine Verbindung ein (DPAPI-)Passwort hat.</summary>
    private static List<TreeNode> CloneWithoutPasswords(IReadOnlyList<TreeNode> items)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(items, JsonDefaults.Options);
        var copy = JsonSerializer.Deserialize<List<TreeNode>>(json, JsonDefaults.Options) ?? [];
        foreach (var connection in TreeNode.AllConnections(copy))
        {
            connection.EncryptedPassword = null;
        }

        return copy;
    }

    private static int CountFolders(IEnumerable<TreeNode> items) =>
        items.OfType<FolderNode>().Sum(f => 1 + CountFolders(f.Children));
}

using System.Globalization;
using System.IO;
using System.Text.Json;
using Riftgate.Services;

namespace Riftgate.Ssh;

/// <summary>Ergebnis der Prüfung eines Server-Schlüssels.</summary>
public enum HostKeyStatus
{
    /// <summary>Genau dieser Schlüssel wurde für diesen Server schon bestätigt.</summary>
    Trusted,

    /// <summary>Für diesen Server (und diese Schlüsselart) ist noch nichts gespeichert.</summary>
    Unknown,

    /// <summary>
    /// Für diesen Server ist ein <b>anderer</b> Schlüssel derselben Art gespeichert. Das kann eine
    /// Neuinstallation sein – oder jemand gibt sich als der Server aus.
    /// </summary>
    Changed,
}

/// <summary>Ein bestätigter Server-Schlüssel.</summary>
public sealed class KnownHost
{
    /// <summary>Hostname oder IP, klein geschrieben und ohne Leerzeichen.</summary>
    public string Host { get; set; } = string.Empty;

    public int Port { get; set; }

    /// <summary>Art des Schlüssels, z. B. "ssh-ed25519".</summary>
    public string KeyType { get; set; } = string.Empty;

    /// <summary>SHA256-Fingerabdruck wie bei ssh (Base64 ohne "="), ohne das Präfix "SHA256:".</summary>
    public string Fingerprint { get; set; } = string.Empty;

    /// <summary>Wann der Schlüssel bestätigt wurde.</summary>
    public DateTimeOffset Added { get; set; }
}

/// <summary>Inhalt der Datei known_hosts.json.</summary>
public sealed class KnownHostsFile
{
    public int SchemaVersion { get; set; } = 1;

    public List<KnownHost> Hosts { get; set; } = [];
}

/// <summary>
/// Merkt sich, welchen Server-Schlüsseln der Benutzer vertraut (wie ~/.ssh/known_hosts bei OpenSSH),
/// in <c>%AppData%\Riftgate\known_hosts.json</c>.
/// </summary>
/// <remarks>
/// Schutz vor "Man in the Middle": Beim ersten Verbinden bestätigt der Benutzer den Fingerabdruck.
/// Meldet sich der Server später mit einem anderen Schlüssel, warnt Riftgate deutlich.
/// Die Datei enthält nur öffentliche Fingerabdrücke, keine Geheimnisse.
/// Alle Methoden sind threadsicher (mehrere SSH-Tabs können gleichzeitig verbinden).
/// </remarks>
public sealed class KnownHostsStore
{
    private static readonly Lazy<KnownHostsStore> SharedInstance = new(() => new KnownHostsStore(AppPaths.DataDirectory));

    private readonly Lock _lock = new();
    private KnownHostsFile? _data;

    public KnownHostsStore(string dataDirectory)
    {
        DataDirectory = dataDirectory;
        FilePath = Path.Combine(dataDirectory, "known_hosts.json");
    }

    /// <summary>Die gemeinsame Liste der App (für alle SSH-Tabs).</summary>
    public static KnownHostsStore Shared => SharedInstance.Value;

    public string DataDirectory { get; }

    public string FilePath { get; }

    /// <summary>Prüft, ob der Schlüssel, den der Server gerade zeigt, schon bekannt ist.</summary>
    public HostKeyStatus Check(string host, int port, string keyType, string fingerprint)
    {
        lock (_lock)
        {
            var key = NormalizeHost(host);
            var sameType = Load().Hosts.Where(h => h.Host == key && h.Port == port && h.KeyType == keyType).ToList();
            if (sameType.Count == 0)
            {
                // Hinweis: Hat der Server nur einen Schlüssel einer anderen Art gespeichert, gilt er als
                // unbekannt (nicht als geändert). Server haben oft mehrere Schlüsselarten.
                return HostKeyStatus.Unknown;
            }

            return sameType.Any(h => h.Fingerprint == fingerprint) ? HostKeyStatus.Trusted : HostKeyStatus.Changed;
        }
    }

    /// <summary>
    /// Speichert einen bestätigten Schlüssel. Ein bisheriger Schlüssel derselben Art für diesen
    /// Server wird dabei ersetzt.
    /// </summary>
    /// <exception cref="IOException">Die Datei konnte nicht geschrieben werden.</exception>
    public void Trust(string host, int port, string keyType, string fingerprint)
    {
        lock (_lock)
        {
            var data = Load();
            var key = NormalizeHost(host);
            data.Hosts.RemoveAll(h => h.Host == key && h.Port == port && h.KeyType == keyType);
            data.Hosts.Add(new KnownHost
            {
                Host = key,
                Port = port,
                KeyType = keyType,
                Fingerprint = fingerprint,
                Added = DateTimeOffset.Now,
            });

            Directory.CreateDirectory(DataDirectory);
            AtomicFile.WriteAllText(FilePath, JsonSerializer.Serialize(data, JsonDefaults.Options));
        }
    }

    /// <summary>Gross/Klein spielt bei Hostnamen keine Rolle.</summary>
    private static string NormalizeHost(string host) => host.Trim().ToLowerInvariant();

    /// <summary>Lädt die Datei beim ersten Zugriff. Eine beschädigte Datei wird beiseitegelegt.</summary>
    private KnownHostsFile Load()
    {
        if (_data is not null)
        {
            return _data;
        }

        try
        {
            if (File.Exists(FilePath))
            {
                _data = JsonSerializer.Deserialize<KnownHostsFile>(File.ReadAllText(FilePath), JsonDefaults.Options);
            }
        }
        catch (JsonException ex)
        {
            // Nicht einfach überschreiben: Die Datei bleibt zur Kontrolle erhalten
            var brokenPath = Path.Combine(
                DataDirectory,
                $"known_hosts.broken-{DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}.json");
            Log.Warn($"SSH: known_hosts.json ist beschädigt und wird nach {brokenPath} verschoben", ex);
            try
            {
                File.Move(FilePath, brokenPath, overwrite: true);
            }
            catch (IOException moveError)
            {
                Log.Warn("SSH: Beschädigte known_hosts.json konnte nicht verschoben werden", moveError);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Datei gerade nicht lesbar: Dann gilt jeder Server als unbekannt (sicherer Fall, es wird nachgefragt)
            Log.Warn("SSH: known_hosts.json konnte nicht gelesen werden", ex);
        }

        _data ??= new KnownHostsFile();
        _data.Hosts ??= [];
        return _data;
    }
}

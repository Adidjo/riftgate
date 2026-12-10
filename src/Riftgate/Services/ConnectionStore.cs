using System.IO;
using System.Text.Json;
using Riftgate.Models;

namespace Riftgate.Services;

/// <summary>Inhalt der Datei connections.json.</summary>
public sealed class ConnectionsDocument
{
    /// <summary>Version des Dateiformats. Bei Änderungen am Format erhöhen und beim Laden umwandeln.</summary>
    public int SchemaVersion { get; set; } = ConnectionStore.CurrentSchemaVersion;

    /// <summary>
    /// Einträge auf oberster Ebene: Verbindungen ohne Ordner und Ordner (mit allen Unterordnern
    /// und Verbindungen darin).
    /// </summary>
    public List<TreeNode> Items { get; set; } = [];
}

/// <summary>Wie das Laden der Verbindungen ausgegangen ist.</summary>
public enum ConnectionLoadStatus
{
    /// <summary>Normal geladen.</summary>
    Loaded,

    /// <summary>Noch keine Datei vorhanden (erster Start).</summary>
    FirstStart,

    /// <summary>Die Datei war beschädigt, das neueste lesbare Backup wurde wiederhergestellt.</summary>
    RestoredFromBackup,

    /// <summary>Datei und alle Backups unlesbar. Die App startet leer, die kaputte Datei bleibt erhalten.</summary>
    Unreadable,
}

/// <summary>Ergebnis von <see cref="ConnectionStore.Load"/>.</summary>
/// <param name="Items">Die geladenen Einträge der obersten Ebene (leer bei erstem Start oder unlesbarer Datei).</param>
/// <param name="Status">Wie das Laden ausgegangen ist.</param>
/// <param name="UnreadablePasswordCount">Anzahl Verbindungen, deren Passwort hier nicht entschlüsselt werden kann.</param>
/// <param name="BrokenFilePath">Wohin die beschädigte Datei verschoben wurde, sonst null.</param>
public sealed record ConnectionLoadResult(
    List<TreeNode> Items,
    ConnectionLoadStatus Status,
    int UnreadablePasswordCount,
    string? BrokenFilePath);

/// <summary>
/// Lädt und speichert alle Ordner und Verbindungen in connections.json.
/// Speichert atomar und hält die letzten <see cref="MaxBackups"/> Versionen als Backup.
/// </summary>
public sealed class ConnectionStore
{
    /// <summary>Aktuelle Version des Dateiformats.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>Wie viele ältere Versionen aufbewahrt werden.</summary>
    public const int MaxBackups = 5;

    private const string FileName = "connections.json";

    public ConnectionStore(string dataDirectory)
    {
        DataDirectory = dataDirectory;
        FilePath = Path.Combine(dataDirectory, FileName);
        BackupDirectory = Path.Combine(dataDirectory, "backups");
    }

    public string DataDirectory { get; }

    /// <summary>Pfad der Datei connections.json.</summary>
    public string FilePath { get; }

    /// <summary>Ordner mit den Backups connections.1.json (neuestes) bis connections.5.json (ältestes).</summary>
    public string BackupDirectory { get; }

    /// <summary>
    /// Lädt die Verbindungen. Stürzt nie wegen einer kaputten Datei ab: Dann wird das neueste
    /// lesbare Backup verwendet, und die kaputte Datei wird zur Analyse beiseitegelegt.
    /// </summary>
    public ConnectionLoadResult Load()
    {
        if (!File.Exists(FilePath))
        {
            return new ConnectionLoadResult([], ConnectionLoadStatus.FirstStart, 0, null);
        }

        if (TryRead(FilePath, out var items))
        {
            return CreateResult(items, ConnectionLoadStatus.Loaded, null);
        }

        // Datei beschädigt: beiseitelegen (nicht löschen), dann Backups vom neuesten an probieren
        var brokenPath = Path.Combine(DataDirectory, $"connections.broken-{DateTime.Now:yyyyMMdd-HHmmss}.json");
        File.Move(FilePath, brokenPath, overwrite: true);

        for (var i = 1; i <= MaxBackups; i++)
        {
            var backupPath = BackupPath(i);
            if (File.Exists(backupPath) && TryRead(backupPath, out var restored))
            {
                // Sofort als Hauptdatei zurückkopieren, sonst gälte der nächste Start als "erster Start"
                File.Copy(backupPath, FilePath, overwrite: true);
                return CreateResult(restored, ConnectionLoadStatus.RestoredFromBackup, brokenPath);
            }
        }

        return new ConnectionLoadResult([], ConnectionLoadStatus.Unreadable, 0, brokenPath);
    }

    /// <summary>
    /// Speichert alle Einträge. Die bisherige Datei wird vorher als Backup Nr. 1 abgelegt,
    /// ältere Backups rücken nach hinten, mehr als <see cref="MaxBackups"/> werden gelöscht.
    /// </summary>
    public void Save(IEnumerable<TreeNode> items)
    {
        Directory.CreateDirectory(DataDirectory);

        var document = new ConnectionsDocument { Items = [.. items] };
        var json = JsonSerializer.Serialize(document, JsonDefaults.Options);

        RotateBackups();
        AtomicFile.WriteAllText(FilePath, json);
    }

    /// <summary>Pfad von Backup Nr. <paramref name="number"/> (1 = neuestes).</summary>
    public string BackupPath(int number) => Path.Combine(BackupDirectory, $"connections.{number}.json");

    /// <summary>
    /// Backups verschieben: 4 → 5, 3 → 4, ... 1 → 2, dann die aktuelle Datei → 1.
    /// Das bisher älteste (5) fällt dabei weg.
    /// </summary>
    private void RotateBackups()
    {
        if (!File.Exists(FilePath))
        {
            return;
        }

        Directory.CreateDirectory(BackupDirectory);

        File.Delete(BackupPath(MaxBackups));
        for (var i = MaxBackups - 1; i >= 1; i--)
        {
            if (File.Exists(BackupPath(i)))
            {
                File.Move(BackupPath(i), BackupPath(i + 1));
            }
        }

        File.Copy(FilePath, BackupPath(1));
    }

    /// <summary>Liest eine Datei. Liefert false statt einer Ausnahme, wenn sie kein gültiges JSON ist.</summary>
    private static bool TryRead(string path, out List<TreeNode> items)
    {
        items = [];
        try
        {
            var json = File.ReadAllText(path);
            var document = JsonSerializer.Deserialize<ConnectionsDocument>(json, JsonDefaults.Options);
            if (document is null)
            {
                return false;
            }

            // Hier kommen später Umwandlungen hin, falls document.SchemaVersion < CurrentSchemaVersion
            items = document.Items;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>Prüft alle Passwörter auf Lesbarkeit und baut das Ergebnis zusammen.</summary>
    private static ConnectionLoadResult CreateResult(List<TreeNode> items, ConnectionLoadStatus status, string? brokenPath)
    {
        var unreadable = 0;
        foreach (var connection in TreeNode.AllConnections(items))
        {
            connection.IsPasswordUnreadable =
                connection.HasPassword && !CredentialProtector.CanUnprotect(connection.EncryptedPassword!);
            if (connection.IsPasswordUnreadable)
            {
                unreadable++;
            }
        }

        return new ConnectionLoadResult(items, status, unreadable, brokenPath);
    }
}

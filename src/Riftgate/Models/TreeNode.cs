using System.Text.Json.Serialization;

namespace Riftgate.Models;

/// <summary>
/// Gemeinsame Basis für alles, was im Verbindungsbaum steht (Ordner und Verbindungen).
/// Die Models sind reine Daten ohne UI-Logik und werden als JSON gespeichert.
/// </summary>
/// <remarks>
/// Im JSON steht bei jedem Eintrag ein Feld "type" ("folder" oder "connection"),
/// damit beim Laden klar ist, welche Klasse erzeugt werden muss.
/// </remarks>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(FolderNode), "folder")]
[JsonDerivedType(typeof(ConnectionNode), "connection")]
public abstract class TreeNode
{
    /// <summary>Eindeutige ID, bleibt beim Umbenennen und Verschieben gleich.</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = string.Empty;

    /// <summary>Liefert alle Verbindungen in den angegebenen Einträgen, auch in Unterordnern.</summary>
    public static IEnumerable<ConnectionNode> AllConnections(IEnumerable<TreeNode> nodes)
    {
        foreach (var node in nodes)
        {
            if (node is ConnectionNode connection)
            {
                yield return connection;
            }
            else if (node is FolderNode folder)
            {
                foreach (var nested in AllConnections(folder.Children))
                {
                    yield return nested;
                }
            }
        }
    }
}

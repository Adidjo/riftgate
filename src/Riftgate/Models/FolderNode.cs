using System.Text.Json.Serialization;

namespace Riftgate.Models;

/// <summary>
/// Ein Ordner im Verbindungsbaum. Kann Verbindungen und weitere Ordner enthalten.
/// </summary>
public sealed class FolderNode : TreeNode
{
    /// <summary>
    /// Ob der Ordner im Baum aufgeklappt ist. Steht absichtlich nicht in connections.json,
    /// sondern in settings.json (<see cref="Services.AppSettings.ExpandedFolderIds"/>):
    /// Reines Auf-/Zuklappen soll keine neue Backup-Version der Verbindungen erzeugen.
    /// </summary>
    [JsonIgnore]
    public bool IsExpanded { get; set; }

    /// <summary>Unterordner und Verbindungen in Anzeigereihenfolge.</summary>
    public List<TreeNode> Children { get; set; } = [];

    /// <summary>Liefert alle Verbindungen in diesem Ordner und allen Unterordnern.</summary>
    public IEnumerable<ConnectionNode> AllConnections() => AllConnections(Children);
}

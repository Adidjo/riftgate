namespace Riftgate.Models;

/// <summary>
/// Ein Ordner im Verbindungsbaum. Kann Verbindungen und weitere Ordner enthalten.
/// </summary>
public sealed class FolderNode : TreeNode
{
    /// <summary>Ob der Ordner im Baum aufgeklappt ist (wird ab Phase 2 gespeichert).</summary>
    public bool IsExpanded { get; set; }

    /// <summary>Unterordner und Verbindungen in Anzeigereihenfolge.</summary>
    public List<TreeNode> Children { get; set; } = [];
}

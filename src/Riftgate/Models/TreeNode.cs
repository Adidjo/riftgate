namespace Riftgate.Models;

/// <summary>
/// Gemeinsame Basis für alles, was im Verbindungsbaum steht (Ordner und Verbindungen).
/// Die Models sind reine Daten ohne UI-Logik. In Phase 2 werden sie als JSON gespeichert.
/// </summary>
public abstract class TreeNode
{
    /// <summary>Eindeutige ID, bleibt beim Umbenennen und Verschieben gleich.</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = string.Empty;
}

using CommunityToolkit.Mvvm.ComponentModel;
using Riftgate.Models;

namespace Riftgate.ViewModels;

/// <summary>
/// Basis für einen Eintrag im Verbindungsbaum (Ordner oder Verbindung).
/// Ein ViewModel umhüllt ein Model und liefert alles, was die Oberfläche zum Anzeigen braucht.
/// </summary>
public abstract partial class TreeItemViewModel : ObservableObject
{
    /// <summary>Angezeigter Name. Änderungen werden direkt ins Model übernommen.</summary>
    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;

    /// <summary>Ob der Eintrag im Baum ausgewählt ist.</summary>
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>
    /// Ob der Eintrag im Baum aufgeklappt ist. Hat nur bei Ordnern eine Wirkung, liegt aber hier,
    /// damit der Baum diese Eigenschaft für jeden Eintrag gleich binden kann.
    /// </summary>
    [ObservableProperty]
    public partial bool IsExpanded { get; set; }

    /// <summary>Übergeordneter Ordner oder null für Einträge auf oberster Ebene.</summary>
    public FolderItemViewModel? Parent { get; internal set; }

    /// <summary>Das zugrunde liegende Model (Ordner oder Verbindung).</summary>
    public abstract TreeNode Node { get; }

    /// <summary>True für Ordner. Die Oberfläche wählt damit z. B. das passende Kontextmenü.</summary>
    public abstract bool IsFolder { get; }

    /// <summary>Erzeugt das passende ViewModel für ein Model (Ordner rekursiv mit Inhalt).</summary>
    public static TreeItemViewModel Create(TreeNode node, FolderItemViewModel? parent)
    {
        TreeItemViewModel vm = node switch
        {
            FolderNode folder => new FolderItemViewModel(folder),
            ConnectionNode connection => new ConnectionItemViewModel(connection),
            _ => throw new NotSupportedException($"Unbekannter Knotentyp: {node.GetType().Name}"),
        };
        vm.Parent = parent;
        return vm;
    }

    /// <summary>Ist dieser Eintrag <paramref name="folder"/> selbst oder liegt er (auch tief) darin?</summary>
    public bool IsInside(FolderItemViewModel folder)
    {
        for (TreeItemViewModel? current = this; current is not null; current = current.Parent)
        {
            if (current == folder)
            {
                return true;
            }
        }

        return false;
    }

    partial void OnNameChanged(string value) => Node.Name = value;

    partial void OnIsExpandedChanged(bool value) => OnExpandedChanged(value);

    /// <summary>Wird aufgerufen, wenn sich <see cref="IsExpanded"/> ändert.</summary>
    protected virtual void OnExpandedChanged(bool value)
    {
    }
}

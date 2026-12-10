using CommunityToolkit.Mvvm.ComponentModel;

namespace Riftgate.ViewModels;

/// <summary>
/// Basis für einen Eintrag im Verbindungsbaum (Ordner oder Verbindung).
/// Ein ViewModel umhüllt ein Model und liefert alles, was die Oberfläche zum Anzeigen braucht.
/// </summary>
public abstract partial class TreeItemViewModel : ObservableObject
{
    /// <summary>Angezeigter Name.</summary>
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

    partial void OnIsExpandedChanged(bool value) => OnExpandedChanged(value);

    /// <summary>Wird aufgerufen, wenn sich <see cref="IsExpanded"/> ändert.</summary>
    protected virtual void OnExpandedChanged(bool value)
    {
    }
}

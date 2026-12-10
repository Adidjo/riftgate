using System.Collections.ObjectModel;
using Riftgate.Models;

namespace Riftgate.ViewModels;

/// <summary>
/// Ein Ordner im Baum. Kann Unterordner und Verbindungen enthalten.
/// </summary>
public sealed class FolderItemViewModel : TreeItemViewModel
{
    public FolderItemViewModel(FolderNode model)
    {
        Model = model;
        Name = model.Name;
        IsExpanded = model.IsExpanded;

        // Kinder rekursiv in ViewModels umwandeln
        foreach (var child in model.Children)
        {
            Children.Add(Create(child, this));
        }
    }

    public FolderNode Model { get; }

    public override TreeNode Node => Model;

    public override bool IsFolder => true;

    private bool _isDropTarget;

    /// <summary>
    /// Ob gerade ein gezogener Eintrag über diesem Ordner schwebt und hier abgelegt werden kann.
    /// Die Oberfläche hebt den Ordner dann hervor.
    /// </summary>
    public bool IsDropTarget
    {
        get => _isDropTarget;
        set => SetProperty(ref _isDropTarget, value);
    }

    /// <summary>Unterordner und Verbindungen dieses Ordners.</summary>
    public ObservableCollection<TreeItemViewModel> Children { get; } = [];

    /// <summary>Anzahl aller Verbindungen in diesem Ordner inklusive Unterordnern (für das Zähler-Badge).</summary>
    public int ConnectionCount => AllConnections().Count();

    /// <summary>Liefert alle Verbindungen in diesem Ordner und allen Unterordnern.</summary>
    public IEnumerable<ConnectionItemViewModel> AllConnections()
    {
        foreach (var child in Children)
        {
            if (child is ConnectionItemViewModel connection)
            {
                yield return connection;
            }
            else if (child is FolderItemViewModel folder)
            {
                foreach (var nested in folder.AllConnections())
                {
                    yield return nested;
                }
            }
        }
    }

    /// <summary>Liefert alle Unterordner (rekursiv), ohne diesen Ordner selbst.</summary>
    public IEnumerable<FolderItemViewModel> AllSubFolders()
    {
        foreach (var folder in Children.OfType<FolderItemViewModel>())
        {
            yield return folder;
            foreach (var nested in folder.AllSubFolders())
            {
                yield return nested;
            }
        }
    }

    /// <summary>Zähler-Badge neu anzeigen (nach Hinzufügen oder Löschen).</summary>
    public void RefreshCount() => OnPropertyChanged(nameof(ConnectionCount));

    /// <summary>
    /// Überträgt die aktuelle Reihenfolge der Kinder ins Model (vor dem Speichern).
    /// Die ViewModels sind die "Wahrheit", solange die App läuft.
    /// </summary>
    public void SyncChildrenToModel()
    {
        Model.Children = [.. Children.Select(c => c.Node)];
        foreach (var folder in Children.OfType<FolderItemViewModel>())
        {
            folder.SyncChildrenToModel();
        }
    }

    // Aufklapp-Zustand auch im Model nachführen (gespeichert wird er über settings.json)
    protected override void OnExpandedChanged(bool value) => Model.IsExpanded = value;
}

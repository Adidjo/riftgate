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
            TreeItemViewModel childVm = child switch
            {
                FolderNode folder => new FolderItemViewModel(folder),
                ConnectionNode connection => new ConnectionItemViewModel(connection),
                _ => throw new NotSupportedException($"Unbekannter Knotentyp: {child.GetType().Name}"),
            };
            childVm.Parent = this;
            Children.Add(childVm);
        }
    }

    public FolderNode Model { get; }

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

    // Aufklapp-Zustand ins Model zurückschreiben, damit er ab Phase 2 gespeichert wird
    protected override void OnExpandedChanged(bool value) => Model.IsExpanded = value;
}

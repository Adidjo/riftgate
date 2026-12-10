using CommunityToolkit.Mvvm.ComponentModel;
using Riftgate.Models;
using Riftgate.Resources;

namespace Riftgate.ViewModels;

/// <summary>
/// Eine Verbindung im Baum.
/// Host/IP wird absichtlich nirgends angezeigt ausser im Bearbeiten-Dialog.
/// </summary>
public sealed partial class ConnectionItemViewModel : TreeItemViewModel
{
    public ConnectionItemViewModel(ConnectionNode model)
    {
        Model = model;
        Name = model.Name;
    }

    public ConnectionNode Model { get; }

    public override TreeNode Node => Model;

    public override bool IsFolder => false;

    public Protocol Protocol => Model.Protocol;

    /// <summary>True für SSH, damit die Oberfläche das passende Icon wählen kann.</summary>
    public bool IsSsh => Model.Protocol == Protocol.Ssh;

    /// <summary>
    /// Ob das gespeicherte Passwort auf diesem PC nicht entschlüsselt werden kann
    /// (z. B. nach einem PC-Wechsel). Der Baum zeigt dann ein Warn-Symbol.
    /// </summary>
    public bool IsPasswordUnreadable => Model.IsPasswordUnreadable;

    /// <summary>Ob zu dieser Verbindung gerade ein Tab offen ist (grüner Punkt im Baum).</summary>
    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    /// <summary>
    /// Ordnerpfad für Startseite, Tabs und Tooltips, z. B. "Kunden › Bergtal Logistik".
    /// "Ohne Ordner" für Verbindungen auf oberster Ebene.
    /// </summary>
    public string FolderPath
    {
        get
        {
            var names = new List<string>();
            for (var folder = Parent; folder is not null; folder = folder.Parent)
            {
                names.Insert(0, folder.Name);
            }

            return names.Count == 0 ? Strings.Tree_NoFolder : string.Join(" › ", names);
        }
    }

    /// <summary>Nach dem Bearbeiten: Name und alle abgeleiteten Anzeigen neu aus dem Model lesen.</summary>
    public void Refresh()
    {
        Name = Model.Name;
        OnPropertyChanged(nameof(Protocol));
        OnPropertyChanged(nameof(IsSsh));
        OnPropertyChanged(nameof(IsPasswordUnreadable));
        OnPropertyChanged(nameof(FolderPath));
    }
}

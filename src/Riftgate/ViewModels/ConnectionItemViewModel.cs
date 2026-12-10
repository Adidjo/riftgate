using CommunityToolkit.Mvvm.ComponentModel;
using Riftgate.Models;

namespace Riftgate.ViewModels;

/// <summary>
/// Eine Verbindung im Baum.
/// </summary>
public sealed partial class ConnectionItemViewModel : TreeItemViewModel
{
    public ConnectionItemViewModel(ConnectionNode model)
    {
        Model = model;
        Name = model.Name;
    }

    public ConnectionNode Model { get; }

    public Protocol Protocol => Model.Protocol;

    public string Host => Model.Host;

    /// <summary>True für SSH, damit die Oberfläche das passende Icon wählen kann.</summary>
    public bool IsSsh => Model.Protocol == Protocol.Ssh;

    /// <summary>Ob zu dieser Verbindung gerade ein Tab offen ist (grüner Punkt im Baum).</summary>
    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    /// <summary>Kurzbeschreibung für Startseite und Tooltips, z. B. "Bergtal Logistik · 10.10.0.11".</summary>
    public string Location => Parent is null ? Host : $"{Parent.Name} · {Host}";
}

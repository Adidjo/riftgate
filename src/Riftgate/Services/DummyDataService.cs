using Riftgate.Models;

namespace Riftgate.Services;

/// <summary>
/// Liefert Beispieldaten für Phase 1, damit Baum, Tabs und Startseite etwas anzeigen.
/// Wird in Phase 2 durch den ConnectionStore (JSON-Speicherung) ersetzt.
/// </summary>
public static class DummyDataService
{
    /// <summary>Erzeugt einen Beispielbaum ähnlich wie in den Design-Vorlagen.</summary>
    public static List<FolderNode> CreateSampleTree() =>
    [
        Folder("Kunden", expanded: true,
            Folder("Bergtal Logistik", expanded: true,
                Rdp("srv-dc01", "10.10.0.11"),
                Rdp("srv-file01", "10.10.0.12"),
                Rdp("srv-sql01", "10.10.0.20"),
                Ssh("fw-edge", "10.10.0.1")),
            Folder("Seeblick Treuhand", expanded: false,
                Rdp("st-dc01", "10.20.0.10"),
                Rdp("st-app01", "10.20.0.21"),
                Rdp("st-app02", "10.20.0.22"),
                Rdp("st-file01", "10.20.0.30"),
                Ssh("st-nas", "10.20.0.40"),
                Ssh("st-fw", "10.20.0.1")),
            Folder("Alpenhof Hotels", expanded: false,
                Rdp("ah-dc01", "10.30.0.10"),
                Rdp("ah-pms01", "10.30.0.20"),
                Rdp("ah-pms02", "10.30.0.21"),
                Rdp("ah-rds01", "10.30.0.30"),
                Ssh("ah-web01", "10.30.0.50"),
                Ssh("ah-backup", "10.30.0.60"),
                Ssh("ah-fw", "10.30.0.1"))),
        Folder("Intern", expanded: true,
            Rdp("srv-web02", "192.168.1.30"),
            Ssh("build-agent", "192.168.1.44"),
            Rdp("jump-host", "192.168.1.5")),
        Folder("Labor", expanded: false,
            Rdp("lab-dc01", "172.16.0.10"),
            Rdp("lab-win11", "172.16.0.21"),
            Rdp("lab-win10", "172.16.0.22"),
            Rdp("lab-srv2025", "172.16.0.30"),
            Ssh("lab-debian", "172.16.0.40"),
            Ssh("lab-ubuntu", "172.16.0.41"),
            Ssh("lab-alma", "172.16.0.42"),
            Ssh("lab-router", "172.16.0.1")),
    ];

    private static FolderNode Folder(string name, bool expanded, params TreeNode[] children) =>
        new() { Name = name, IsExpanded = expanded, Children = [.. children] };

    private static ConnectionNode Rdp(string name, string host) =>
        new() { Name = name, Host = host, Protocol = Protocol.Rdp, Port = 3389 };

    private static ConnectionNode Ssh(string name, string host) =>
        new() { Name = name, Host = host, Protocol = Protocol.Ssh, Port = 22 };
}

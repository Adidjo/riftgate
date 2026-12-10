using Riftgate.Models;
using Riftgate.ViewModels;

namespace Riftgate.Tests;

/// <summary>
/// Tests für den Verbindungszustand eines Tabs und dessen Anzeige in der Statusleiste.
/// Die echte RDP-Verbindung wird hier nicht aufgebaut (braucht einen Server).
/// </summary>
public class SessionTabTests
{
    private static MainViewModel CreateViewModel(params TreeNode[] items) =>
        new(items, new FakeDialogService(), _ => { });

    [Fact]
    public void States_ChangeStatusLineAndFlags()
    {
        var tab = new SessionTabViewModel(new ConnectionItemViewModel(new ConnectionNode { Name = "srv" }));

        tab.ReportConnecting();
        Assert.True(tab.IsConnecting);
        Assert.Equal("Verbinde mit srv …", tab.StatusLine);

        tab.ReportConnected();
        Assert.True(tab.IsConnected);
        Assert.Equal("Verbunden: srv", tab.StatusLine);

        tab.ReportDisconnected("Passwort falsch (Code 2055)", isError: true);
        Assert.True(tab.IsDisconnected);
        Assert.True(tab.IsError);
        Assert.Equal("Passwort falsch (Code 2055)", tab.Message);

        // Neuer Versuch setzt die alte Meldung zurück
        tab.ReportConnecting();
        Assert.False(tab.IsError);
        Assert.Empty(tab.Message);
    }

    [Fact]
    public void Reconnect_RaisesEventForTheView()
    {
        var tab = new SessionTabViewModel(new ConnectionItemViewModel(new ConnectionNode { Name = "srv" }));
        var raised = 0;
        tab.ReconnectRequested += (_, _) => raised++;

        tab.ReconnectCommand.Execute(null);

        Assert.Equal(1, raised);
    }

    [Fact]
    public void StatusBar_FollowsStateOfActiveTab()
    {
        var vm = CreateViewModel(new ConnectionNode { Name = "srv" });
        vm.OpenConnectionCommand.Execute(vm.AllConnections().Single());
        var tab = vm.SelectedTab!;

        tab.ReportConnected();
        Assert.Equal("Verbunden: srv", vm.StatusText);

        tab.ReportDisconnected("weg", isError: false);
        Assert.Equal("Getrennt: srv", vm.StatusText);
    }

    [Fact]
    public void CloseTab_TellsTheViewToDisconnect()
    {
        var vm = CreateViewModel(new ConnectionNode { Name = "srv" });
        vm.OpenConnectionCommand.Execute(vm.AllConnections().Single());
        var tab = vm.SelectedTab!;
        var closed = 0;
        tab.Closed += (_, _) => closed++;

        vm.CloseTabCommand.Execute(tab);

        Assert.Equal(1, closed);
    }

    [Fact]
    public void CloseAllTabs_ClosesEverySession()
    {
        var vm = CreateViewModel(new ConnectionNode { Name = "a" }, new ConnectionNode { Name = "b" });
        foreach (var connection in vm.AllConnections().ToList())
        {
            vm.OpenConnectionCommand.Execute(connection);
        }

        var closed = 0;
        foreach (var tab in vm.OpenTabs)
        {
            tab.Closed += (_, _) => closed++;
        }

        vm.CloseAllTabs();

        Assert.Empty(vm.OpenTabs);
        Assert.Equal(2, closed);
        Assert.All(vm.AllConnections(), c => Assert.False(c.IsOpen));
    }
}

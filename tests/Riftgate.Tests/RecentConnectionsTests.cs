using Riftgate.Models;
using Riftgate.Services;
using Riftgate.ViewModels;

namespace Riftgate.Tests;

/// <summary>
/// Tests für "Zuletzt verwendet" auf der Startseite.
/// </summary>
public class RecentConnectionsTests
{
    private static MainViewModel CreateViewModel() =>
        new(SampleData.CreateSampleTree(), new FakeDialogService(), _ => { });

    [Fact]
    public void NewApp_HasNoRecentConnections()
    {
        var vm = CreateViewModel();

        Assert.Empty(vm.RecentConnections);
        Assert.False(vm.HasRecentConnections);
    }

    [Fact]
    public void OpeningConnections_PutsNewestFirstWithoutDuplicates()
    {
        var vm = CreateViewModel();
        var connections = vm.AllConnections().Take(3).ToList();

        vm.OpenConnectionCommand.Execute(connections[0]);
        vm.OpenConnectionCommand.Execute(connections[1]);
        vm.OpenConnectionCommand.Execute(connections[2]);
        vm.OpenConnectionCommand.Execute(connections[0]);

        Assert.Equal([connections[0], connections[2], connections[1]], vm.RecentConnections);
        Assert.True(vm.HasRecentConnections);
    }

    [Fact]
    public void RecentConnections_AreLimited()
    {
        var vm = CreateViewModel();
        foreach (var connection in vm.AllConnections().Where(c => !c.IsSsh).Take(10))
        {
            vm.OpenConnectionCommand.Execute(connection);
        }

        Assert.Equal(MainViewModel.MaxRecentConnections, vm.RecentConnections.Count);
    }

    [Fact]
    public void RecentConnections_SurviveRestartViaSettings()
    {
        var tree = SampleData.CreateSampleTree();
        var vm = new MainViewModel(tree, new FakeDialogService(), _ => { });
        var second = vm.AllConnections().Skip(1).First();
        var first = vm.AllConnections().First();
        vm.OpenConnectionCommand.Execute(second);
        vm.OpenConnectionCommand.Execute(first);

        var settings = new AppSettings();
        vm.WriteSettings(settings);

        // "Neustart": neues ViewModel mit denselben Daten, Einstellungen anwenden
        var restarted = new MainViewModel(tree, new FakeDialogService(), _ => { });
        restarted.ApplySettings(settings);

        Assert.Equal([first.Name, second.Name], restarted.RecentConnections.Select(c => c.Name));
    }

    [Fact]
    public void ApplySettings_SkipsDeletedConnections()
    {
        var vm = new MainViewModel([new ConnectionNode { Name = "da" }], new FakeDialogService(), _ => { });
        var settings = new AppSettings
        {
            RecentConnectionIds = [Guid.NewGuid(), vm.AllConnections().Single().Model.Id],
        };

        vm.ApplySettings(settings);

        Assert.Equal("da", Assert.Single(vm.RecentConnections).Name);
    }
}

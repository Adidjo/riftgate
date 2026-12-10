using Riftgate.Models;
using Riftgate.ViewModels;

namespace Riftgate.Tests;

/// <summary>
/// Erste Tests für das Hauptfenster-ViewModel: Seitenleiste und Tab-Verwaltung.
/// </summary>
public class MainViewModelTests
{
    private static MainViewModel CreateViewModel() => new(SampleData.CreateSampleTree(), new FakeDialogService(), _ => { });

    [Fact]
    public void ToggleSidebar_SwitchesExpandedState()
    {
        var vm = CreateViewModel();
        Assert.True(vm.IsSidebarExpanded);

        vm.ToggleSidebarCommand.Execute(null);
        Assert.False(vm.IsSidebarExpanded);

        vm.ToggleSidebarCommand.Execute(null);
        Assert.True(vm.IsSidebarExpanded);
    }

    [Fact]
    public void OpenConnection_AddsTabAndActivatesIt()
    {
        var vm = CreateViewModel();
        var connection = vm.AllConnections().First();

        vm.OpenConnectionCommand.Execute(connection);

        var tab = Assert.Single(vm.OpenTabs);
        Assert.Same(tab, vm.SelectedTab);
        Assert.True(tab.IsActive);
        Assert.True(connection.IsOpen);
        Assert.True(vm.HasOpenTabs);
    }

    [Fact]
    public void OpenConnection_Twice_ReusesExistingTab()
    {
        var vm = CreateViewModel();
        var first = vm.AllConnections().First();
        var second = vm.AllConnections().Skip(1).First();

        vm.OpenConnectionCommand.Execute(first);
        vm.OpenConnectionCommand.Execute(second);
        vm.OpenConnectionCommand.Execute(first);

        Assert.Equal(2, vm.OpenTabs.Count);
        Assert.Same(first, vm.SelectedTab?.Connection);
    }

    [Fact]
    public void SwitchingTabs_OnlyOneTabIsActive()
    {
        var vm = CreateViewModel();
        foreach (var connection in vm.AllConnections().Take(3))
        {
            vm.OpenConnectionCommand.Execute(connection);
        }

        vm.SelectedTab = vm.OpenTabs[0];

        Assert.Single(vm.OpenTabs, t => t.IsActive);
        Assert.True(vm.OpenTabs[0].IsActive);
    }

    [Fact]
    public void CloseTab_SelectsNeighbourAndShowsStartPageWhenEmpty()
    {
        var vm = CreateViewModel();
        foreach (var connection in vm.AllConnections().Take(2))
        {
            vm.OpenConnectionCommand.Execute(connection);
        }

        var second = vm.OpenTabs[1];
        vm.CloseTabCommand.Execute(second);

        Assert.Same(vm.OpenTabs[0], vm.SelectedTab);
        Assert.False(second.Connection.IsOpen);

        vm.CloseTabCommand.Execute(vm.OpenTabs[0]);

        Assert.Null(vm.SelectedTab);
        Assert.False(vm.HasOpenTabs);
        Assert.Equal("Keine offene Verbindung", vm.StatusText);
    }

    [Fact]
    public void Welcome_ShownOnlyWithoutConnections()
    {
        var dialogs = new FakeDialogService();
        var empty = new MainViewModel([], dialogs, _ => { });
        Assert.True(empty.HasNoConnections);

        // Nach der ersten Verbindung verschwindet der Willkommensbildschirm (Oberfläche wird benachrichtigt)
        var changed = false;
        empty.PropertyChanged += (_, e) => changed |= e.PropertyName == nameof(MainViewModel.HasNoConnections);
        dialogs.OnEditConnection = editor =>
        {
            editor.Name = "erste";
            editor.Host = "h";
            return editor.Validate();
        };
        empty.NewConnectionCommand.Execute(null);
        Assert.False(empty.HasNoConnections);
        Assert.True(changed);

        var vm = CreateViewModel();
        Assert.False(vm.HasNoConnections);
    }

    [Fact]
    public void ToggleTheme_SwitchesBetweenDarkAndLightAndIsSaved()
    {
        var vm = CreateViewModel();
        Assert.Equal(Riftgate.Services.AppTheme.Dark, vm.Theme);

        vm.ToggleThemeCommand.Execute(null);
        Assert.Equal(Riftgate.Services.AppTheme.Light, vm.Theme);

        var settings = new Riftgate.Services.AppSettings();
        vm.WriteSettings(settings);
        Assert.Equal(Riftgate.Services.AppTheme.Light, settings.Theme);

        vm.ToggleThemeCommand.Execute(null);
        Assert.Equal(Riftgate.Services.AppTheme.Dark, vm.Theme);
    }

    [Fact]
    public void FolderCount_IncludesNestedConnections()
    {
        var tree = new List<FolderNode>
        {
            new()
            {
                Name = "Root",
                Children =
                [
                    new ConnectionNode { Name = "a" },
                    new FolderNode { Name = "Sub", Children = [new ConnectionNode { Name = "b" }, new ConnectionNode { Name = "c" }] },
                ],
            },
        };

        var vm = new MainViewModel(tree, new FakeDialogService(), _ => { });

        Assert.Equal(3, vm.RootFolders.First().ConnectionCount);
        Assert.Equal("3 Verbindungen in 2 Ordnern", vm.SummaryText);
    }
}

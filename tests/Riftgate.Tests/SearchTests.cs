using Riftgate.Models;
using Riftgate.ViewModels;

namespace Riftgate.Tests;

/// <summary>
/// Tests für die Suche (flache Trefferliste ohne Ordner) und den Tab-Wechsel per Tastatur.
/// </summary>
public class SearchTests
{
    private readonly FakeDialogService _dialogs = new();

    private MainViewModel CreateViewModel() => new(SampleData.CreateSampleTree(), _dialogs, _ => { });

    private static string[] Results(MainViewModel vm) => [.. vm.SearchResults.Select(c => c.Name)];

    [Fact]
    public void Search_ByName_ListsOnlyMatchingConnections()
    {
        var vm = CreateViewModel();

        vm.SearchText = "sql";

        Assert.True(vm.IsSearching);
        Assert.Equal(["srv-sql01"], Results(vm));
        Assert.False(vm.HasNoSearchResults);
    }

    [Fact]
    public void Search_ByHost_FindsConnection()
    {
        var vm = CreateViewModel();

        vm.SearchText = "172.16.0.40";

        Assert.Equal(["lab-debian"], Results(vm));
    }

    [Fact]
    public void Search_IgnoresCase()
    {
        var vm = CreateViewModel();

        vm.SearchText = "JUMP";

        Assert.Equal(["jump-host"], Results(vm));
    }

    [Fact]
    public void Search_DoesNotListFolders()
    {
        var vm = CreateViewModel();

        // "Labor" ist nur ein Ordnername – Ordner erscheinen nicht in den Treffern
        vm.SearchText = "Labor";

        Assert.Empty(Results(vm));
        Assert.True(vm.HasNoSearchResults);
    }

    [Fact]
    public void Search_DoesNotChangeTheTree()
    {
        var vm = CreateViewModel();
        var expandedBefore = vm.AllFolders().Where(f => f.IsExpanded).Select(f => f.Name).ToList();

        vm.SearchText = "lab";
        vm.SearchText = string.Empty;

        Assert.False(vm.IsSearching);
        Assert.Empty(vm.SearchResults);
        Assert.Equal(expandedBefore, vm.AllFolders().Where(f => f.IsExpanded).Select(f => f.Name));
    }

    [Fact]
    public void OpenFirstSearchResult_OpensFirstMatch()
    {
        var vm = CreateViewModel();
        vm.SearchText = "dc01";

        vm.OpenFirstSearchResult();

        Assert.Equal("srv-dc01", vm.SelectedTab?.Title);
    }

    [Fact]
    public void DeletingAResult_UpdatesTheList()
    {
        var vm = CreateViewModel();
        vm.SearchText = "dc01";
        var first = vm.SearchResults[0];

        vm.DeleteCommand.Execute(first);

        Assert.DoesNotContain(first, vm.SearchResults);
        Assert.True(vm.IsSearching);
    }

    [Fact]
    public void NewConnection_DuringSearch_EndsSearchSoItIsVisible()
    {
        var vm = new MainViewModel([new FolderNode { Name = "F" }], _dialogs, _ => { });
        vm.SearchText = "xyz";
        _dialogs.OnEditConnection = editor =>
        {
            editor.Name = "neu";
            editor.Host = "h";
            return editor.Validate();
        };

        vm.NewConnectionCommand.Execute(null);

        Assert.False(vm.IsSearching);
        Assert.Empty(vm.SearchText);
    }

    [Fact]
    public void NextAndPreviousTab_WrapAround()
    {
        var vm = CreateViewModel();
        foreach (var connection in vm.AllConnections().Take(3))
        {
            vm.OpenConnectionCommand.Execute(connection);
        }

        // Der dritte Tab ist aktiv; "weiter" springt zum ersten
        vm.NextTabCommand.Execute(null);
        Assert.Same(vm.OpenTabs[0], vm.SelectedTab);

        // "zurück" vom ersten springt zum letzten
        vm.PreviousTabCommand.Execute(null);
        Assert.Same(vm.OpenTabs[2], vm.SelectedTab);
    }

    [Fact]
    public void CloseSelectedTab_ClosesActiveTab()
    {
        var vm = CreateViewModel();
        vm.OpenConnectionCommand.Execute(vm.AllConnections().First());

        vm.CloseSelectedTabCommand.Execute(null);

        Assert.Empty(vm.OpenTabs);
    }
}

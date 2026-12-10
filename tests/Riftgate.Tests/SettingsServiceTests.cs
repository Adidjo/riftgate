using System.IO;
using Riftgate.Models;
using Riftgate.Services;
using Riftgate.ViewModels;

namespace Riftgate.Tests;

/// <summary>
/// Tests für settings.json und die Übernahme der Einstellungen ins Hauptfenster-ViewModel.
/// </summary>
public sealed class SettingsServiceTests : IDisposable
{
    private readonly TempDirectory _temp = new();

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void SaveThenLoad_KeepsValues()
    {
        var service = new SettingsService(_temp.Path);
        var id = Guid.NewGuid();

        service.Save(new AppSettings { SidebarWidth = 412, IsSidebarExpanded = false, ExpandedFolderIds = [id] });
        var loaded = service.Load();

        Assert.Equal(412, loaded.SidebarWidth);
        Assert.False(loaded.IsSidebarExpanded);
        Assert.Equal([id], loaded.ExpandedFolderIds);
    }

    [Fact]
    public void Load_BrokenFile_ReturnsDefaults()
    {
        var service = new SettingsService(_temp.Path);
        File.WriteAllText(service.FilePath, "kein json");

        var loaded = service.Load();

        Assert.Equal(300, loaded.SidebarWidth);
        Assert.True(loaded.IsSidebarExpanded);
    }

    [Fact]
    public void ViewModel_AppliesAndWritesExpandedFolders()
    {
        var sub = new FolderNode { Name = "Sub" };
        var root = new FolderNode { Name = "Root", Children = [sub] };
        var vm = new MainViewModel([root], new FakeDialogService(), _ => { });

        vm.ApplySettings(new AppSettings { SidebarWidth = 350, ExpandedFolderIds = [sub.Id] });

        Assert.Equal(350, vm.SidebarWidth);
        Assert.False(vm.RootFolders.First().IsExpanded);
        Assert.True(vm.AllFolders().Single(f => f.Name == "Sub").IsExpanded);

        vm.RootFolders.First().IsExpanded = true;
        var written = new AppSettings();
        vm.WriteSettings(written);

        Assert.Equal(2, written.ExpandedFolderIds.Count);
        Assert.Contains(root.Id, written.ExpandedFolderIds);
    }
}

using System.IO;
using Riftgate.Models;
using Riftgate.Services;
using Riftgate.ViewModels;

namespace Riftgate.Tests;

/// <summary>
/// Tests für das Verwalten des Baums: anlegen, bearbeiten, duplizieren, umbenennen, löschen.
/// </summary>
public class TreeManagementTests
{
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeSaver _saver = new();

    private MainViewModel CreateViewModel(params TreeNode[] items) => new(items, _dialogs, _saver.Save);

    /// <summary>Simuliert einen ausgefüllten Verbindungsdialog mit "Speichern".</summary>
    private void AnswerConnectionDialog(string name, string host, string? password = null)
    {
        _dialogs.OnEditConnection = editor =>
        {
            editor.Name = name;
            editor.Host = host;
            if (password is not null)
            {
                editor.SetNewPassword(password);
            }

            return editor.Validate();
        };
    }

    [Fact]
    public void Constructor_PutsRootConnectionsAboveFolders()
    {
        var vm = CreateViewModel(
            new FolderNode { Name = "Ordner" },
            new ConnectionNode { Name = "ohne-ordner" });

        Assert.Equal(["ohne-ordner", "Ordner"], vm.RootItems.Select(i => i.Name));
    }

    [Fact]
    public void NewConnection_WithoutSelection_GoesToTopOfRootAboveFolders()
    {
        var vm = CreateViewModel(new ConnectionNode { Name = "a" }, new FolderNode { Name = "Ordner" });
        AnswerConnectionDialog("b", "10.0.0.2", "geheim");

        vm.NewConnectionCommand.Execute(null);

        Assert.Equal(["a", "b", "Ordner"], vm.RootItems.Select(i => i.Name));
        var created = Assert.IsType<ConnectionItemViewModel>(vm.RootItems[1]);
        Assert.True(created.IsSelected);
        Assert.True(created.Model.HasPassword);
        Assert.Equal(1, _saver.SaveCount);
        Assert.Equal(3, _saver.LastSaved!.Count);
    }

    [Fact]
    public void NewConnection_InFolder_IsAddedThereAndSaved()
    {
        var folderNode = new FolderNode { Name = "Kunden" };
        var vm = CreateViewModel(folderNode);
        var folder = vm.RootFolders.First();
        AnswerConnectionDialog("srv", "srv.local");

        vm.NewConnectionCommand.Execute(folder);

        Assert.Equal("srv", Assert.Single(folder.Children).Name);
        Assert.True(folder.IsExpanded);
        Assert.Equal(1, folder.ConnectionCount);

        // Das gespeicherte Model enthält die neue Verbindung im Ordner
        var savedFolder = Assert.IsType<FolderNode>(Assert.Single(_saver.LastSaved!));
        Assert.Equal("srv", Assert.Single(savedFolder.Children).Name);
    }

    [Fact]
    public void NewConnection_Cancelled_ChangesNothing()
    {
        var vm = CreateViewModel();
        _dialogs.OnEditConnection = _ => false;

        vm.NewConnectionCommand.Execute(null);

        Assert.Empty(vm.RootItems);
        Assert.Equal(0, _saver.SaveCount);
    }

    [Fact]
    public void NewFolder_InsideSelectedConnectionsFolder()
    {
        var vm = CreateViewModel(new FolderNode { Name = "Kunden", Children = [new ConnectionNode { Name = "x" }] });
        var connection = vm.AllConnections().Single();
        connection.IsSelected = true;
        _dialogs.NameAnswer = "Neu";

        vm.NewFolderCommand.Execute(null);

        var parent = vm.RootFolders.First();
        Assert.Contains(parent.Children, c => c is FolderItemViewModel { Name: "Neu" });
        Assert.Equal(1, _saver.SaveCount);
    }

    [Fact]
    public void EditConnection_UpdatesModelAndSaves()
    {
        var vm = CreateViewModel(new ConnectionNode { Name = "alt", Host = "1.1.1.1" });
        var connection = vm.AllConnections().Single();
        _dialogs.OnEditConnection = editor =>
        {
            editor.Name = "neu";
            editor.IsSsh = true;
            return editor.Validate();
        };

        vm.EditConnectionCommand.Execute(connection);

        Assert.Equal("neu", connection.Name);
        Assert.True(connection.IsSsh);
        Assert.Equal(22, connection.Model.Port);
        Assert.Equal(1, _saver.SaveCount);
    }

    [Fact]
    public void EditConnection_NewPasswordClearsUnreadableMark()
    {
        var model = new ConnectionNode { Name = "x", Host = "h", EncryptedPassword = [1, 2, 3], IsPasswordUnreadable = true };
        var vm = CreateViewModel(model);
        _dialogs.OnEditConnection = editor =>
        {
            editor.SetNewPassword("neu");
            return editor.Validate();
        };

        vm.EditConnectionCommand.Execute(vm.AllConnections().Single());

        Assert.False(model.IsPasswordUnreadable);
        Assert.False(vm.AllConnections().Single().IsPasswordUnreadable);
        Assert.True(CredentialProtector.CanUnprotect(model.EncryptedPassword!));
    }

    [Fact]
    public void Duplicate_CreatesCopyBelowWithNewIdAndOwnPasswordBlob()
    {
        var original = new ConnectionNode { Name = "srv", Host = "h", EncryptedPassword = CredentialProtector.Protect("pw") };
        var vm = CreateViewModel(new FolderNode { Name = "F", Children = [original, new ConnectionNode { Name = "z" }] });

        vm.DuplicateConnectionCommand.Execute(vm.AllConnections().First());

        var children = vm.RootFolders.First().Children;
        Assert.Equal(["srv", "srv (Kopie)", "z"], children.Select(c => c.Name));
        var copy = ((ConnectionItemViewModel)children[1]).Model;
        Assert.NotEqual(original.Id, copy.Id);
        Assert.Equal(original.EncryptedPassword, copy.EncryptedPassword);
        Assert.NotSame(original.EncryptedPassword, copy.EncryptedPassword);
    }

    [Fact]
    public void Rename_ChangesNameInModel()
    {
        var folder = new FolderNode { Name = "Alt" };
        var vm = CreateViewModel(folder);
        _dialogs.NameAnswer = "Neu";

        vm.RenameCommand.Execute(vm.RootFolders.First());

        Assert.Equal("Neu", folder.Name);
        Assert.Equal(1, _saver.SaveCount);
    }

    [Fact]
    public void DeleteFolder_RemovesContentAndClosesItsTabs()
    {
        var vm = CreateViewModel(
            new FolderNode { Name = "Weg", Children = [new ConnectionNode { Name = "a" }] },
            new FolderNode { Name = "Bleibt", Children = [new ConnectionNode { Name = "b" }] });
        foreach (var connection in vm.AllConnections().ToList())
        {
            vm.OpenConnectionCommand.Execute(connection);
        }

        vm.DeleteCommand.Execute(vm.RootFolders.First(f => f.Name == "Weg"));

        Assert.Equal(["Bleibt"], vm.RootItems.Select(i => i.Name));
        Assert.Equal("b", Assert.Single(vm.OpenTabs).Title);
        Assert.DoesNotContain(vm.RecentConnections, c => c.Name == "a");
        Assert.Equal(1, _saver.SaveCount);
    }

    [Fact]
    public void Delete_NotConfirmed_KeepsEverything()
    {
        var vm = CreateViewModel(new ConnectionNode { Name = "a" });
        _dialogs.ConfirmAnswer = false;

        vm.DeleteCommand.Execute(vm.RootItems[0]);

        Assert.Single(vm.RootItems);
        Assert.Equal(0, _saver.SaveCount);
    }

    [Fact]
    public void SaveError_IsReportedAndAppKeepsRunning()
    {
        var vm = new MainViewModel([], _dialogs, _ => throw new IOException("Datei gesperrt"));
        _dialogs.NameAnswer = "Ordner";

        vm.NewFolderCommand.Execute(null);

        Assert.Single(vm.RootItems);
        Assert.Contains("Speichern fehlgeschlagen", _dialogs.ShownMessages);
    }

    [Fact]
    public void Move_ConnectionIntoFolder_UpdatesTreePathAndSaves()
    {
        var vm = CreateViewModel(new ConnectionNode { Name = "srv" }, new FolderNode { Name = "Kunden" });
        var connection = vm.AllConnections().Single();
        var folder = vm.RootFolders.Single();

        vm.Move(connection, folder);

        Assert.Equal(["Kunden"], vm.RootItems.Select(i => i.Name));
        Assert.Same(connection, Assert.Single(folder.Children));
        Assert.Same(folder, connection.Parent);
        Assert.Equal("Kunden", connection.FolderPath);
        Assert.Equal(1, folder.ConnectionCount);
        Assert.True(connection.IsSelected);

        // Auch im gespeicherten Model liegt die Verbindung jetzt im Ordner
        var savedFolder = Assert.IsType<FolderNode>(Assert.Single(_saver.LastSaved!));
        Assert.Equal("srv", Assert.Single(savedFolder.Children).Name);
    }

    [Fact]
    public void Move_ConnectionToRoot_GoesAboveFolders()
    {
        var vm = CreateViewModel(
            new ConnectionNode { Name = "a" },
            new FolderNode { Name = "Ordner", Children = [new ConnectionNode { Name = "b" }] });
        var b = vm.AllConnections().Single(c => c.Name == "b");

        vm.Move(b, null);

        Assert.Equal(["a", "b", "Ordner"], vm.RootItems.Select(i => i.Name));
        Assert.Null(b.Parent);
        Assert.Equal("Ohne Ordner", b.FolderPath);
        Assert.Equal(0, vm.RootFolders.Single().ConnectionCount);
    }

    [Fact]
    public void Move_FolderWithContentIntoOtherFolder()
    {
        var vm = CreateViewModel(
            new FolderNode { Name = "A", Children = [new ConnectionNode { Name = "x" }] },
            new FolderNode { Name = "B" });
        var a = vm.RootFolders.Single(f => f.Name == "A");
        var b = vm.RootFolders.Single(f => f.Name == "B");

        vm.Move(a, b);

        Assert.Equal(["B"], vm.RootItems.Select(i => i.Name));
        Assert.Same(a, Assert.Single(b.Children));
        Assert.Equal("B › A", vm.AllConnections().Single().FolderPath);
        Assert.Equal(1, b.ConnectionCount);
    }

    [Fact]
    public void Move_FolderIntoItselfOrSubFolder_IsRefused()
    {
        var vm = CreateViewModel(new FolderNode { Name = "A", Children = [new FolderNode { Name = "Unter" }] });
        var a = vm.RootFolders.Single();
        var sub = (FolderItemViewModel)a.Children.Single();

        Assert.False(vm.CanMove(a, a));
        Assert.False(vm.CanMove(a, sub));

        vm.Move(a, sub);

        Assert.Same(a, Assert.Single(vm.RootItems));
        Assert.Same(sub, Assert.Single(a.Children));
        Assert.Equal(0, _saver.SaveCount);
    }

    [Fact]
    public void Move_ToSamePlace_DoesNothing()
    {
        var vm = CreateViewModel(new FolderNode { Name = "F", Children = [new ConnectionNode { Name = "x" }] });
        var connection = vm.AllConnections().Single();

        Assert.False(vm.CanMove(connection, connection.Parent));
        vm.Move(connection, connection.Parent);

        Assert.Equal(0, _saver.SaveCount);
    }

    [Fact]
    public void Move_OpenConnection_KeepsTabOpen()
    {
        var vm = CreateViewModel(new ConnectionNode { Name = "srv" }, new FolderNode { Name = "Kunden" });
        var connection = vm.AllConnections().Single();
        vm.OpenConnectionCommand.Execute(connection);

        vm.Move(connection, vm.RootFolders.Single());

        Assert.Same(connection, Assert.Single(vm.OpenTabs).Connection);
        Assert.True(connection.IsOpen);
    }

    [Fact]
    public void FolderPath_ShowsFolderNamesButNeverHost()
    {
        var vm = CreateViewModel(
            new ConnectionNode { Name = "root-srv", Host = "10.0.0.1" },
            new FolderNode { Name = "Kunden", Children = [new FolderNode { Name = "Bergtal", Children = [new ConnectionNode { Name = "x", Host = "10.0.0.2" }] }] });

        var connections = vm.AllConnections().ToDictionary(c => c.Name);

        Assert.Equal("Ohne Ordner", connections["root-srv"].FolderPath);
        Assert.Equal("Kunden › Bergtal", connections["x"].FolderPath);
    }
}

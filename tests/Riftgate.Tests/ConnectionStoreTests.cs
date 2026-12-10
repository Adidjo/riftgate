using System.IO;
using System.Security.Cryptography;
using Riftgate.Models;
using Riftgate.Services;

namespace Riftgate.Tests;

/// <summary>
/// Tests für das Speichern und Laden der Verbindungen (connections.json und Backups).
/// </summary>
public sealed class ConnectionStoreTests : IDisposable
{
    private readonly TempDirectory _temp = new();
    private readonly ConnectionStore _store;

    public ConnectionStoreTests()
    {
        _store = new ConnectionStore(_temp.Path);
    }

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void Load_WithoutFile_IsFirstStartAndEmpty()
    {
        var result = _store.Load();

        Assert.Equal(ConnectionLoadStatus.FirstStart, result.Status);
        Assert.Empty(result.Items);
    }

    [Fact]
    public void SaveThenLoad_KeepsNestedStructureAndAllFields()
    {
        var connection = new ConnectionNode
        {
            Name = "srv-dc01",
            Protocol = Protocol.Ssh,
            Host = "10.0.0.1",
            Port = 2222,
            UserName = "admin",
            Domain = "FIRMA",
            Notes = "Notiz",
            EncryptedPassword = CredentialProtector.Protect("geheim"),
        };
        var root = new FolderNode
        {
            Name = "Kunden",
            Children = [new FolderNode { Name = "Sub", Children = [connection] }],
        };

        _store.Save([root]);
        var result = _store.Load();

        Assert.Equal(ConnectionLoadStatus.Loaded, result.Status);
        var loadedRoot = Assert.IsType<FolderNode>(Assert.Single(result.Items));
        Assert.Equal(root.Id, loadedRoot.Id);
        var sub = Assert.IsType<FolderNode>(Assert.Single(loadedRoot.Children));
        var loaded = Assert.IsType<ConnectionNode>(Assert.Single(sub.Children));
        Assert.Equal(connection.Id, loaded.Id);
        Assert.Equal("srv-dc01", loaded.Name);
        Assert.Equal(Protocol.Ssh, loaded.Protocol);
        Assert.Equal("10.0.0.1", loaded.Host);
        Assert.Equal(2222, loaded.Port);
        Assert.Equal("admin", loaded.UserName);
        Assert.Equal("FIRMA", loaded.Domain);
        Assert.Equal("Notiz", loaded.Notes);
        Assert.Equal(connection.EncryptedPassword, loaded.EncryptedPassword);
        Assert.False(loaded.IsPasswordUnreadable);
        Assert.Equal(0, result.UnreadablePasswordCount);
    }

    [Fact]
    public void Save_FileContainsNoPlainTextPassword()
    {
        const string password = "MeinKlartextPasswort123!";
        var folder = new FolderNode
        {
            Name = "Ordner",
            Children = [new ConnectionNode { Name = "a", EncryptedPassword = CredentialProtector.Protect(password) }],
        };

        _store.Save([folder]);

        var json = File.ReadAllText(_store.FilePath);
        Assert.DoesNotContain(password, json);
        Assert.Contains("\"encryptedPassword\"", json);
    }

    [Fact]
    public void Save_WritesSchemaVersionAndLeavesNoTempFile()
    {
        _store.Save([new FolderNode { Name = "x" }]);

        var json = File.ReadAllText(_store.FilePath);
        Assert.Contains("\"schemaVersion\": 1", json);
        Assert.False(File.Exists(_store.FilePath + ".tmp"));
    }

    [Fact]
    public void Save_KeepsAtMostFiveBackups_NewestFirst()
    {
        for (var i = 1; i <= 8; i++)
        {
            _store.Save([new FolderNode { Name = $"Version {i}" }]);
        }

        Assert.Equal(ConnectionStore.MaxBackups, Directory.GetFiles(_store.BackupDirectory).Length);

        // Backup 1 ist der Stand vor dem letzten Speichern (Version 7), Backup 5 ist Version 3
        Assert.Contains("Version 7", File.ReadAllText(_store.BackupPath(1)));
        Assert.Contains("Version 3", File.ReadAllText(_store.BackupPath(5)));
    }

    [Fact]
    public void Load_BrokenFile_RestoresNewestBackupAndKeepsBrokenFile()
    {
        _store.Save([new FolderNode { Name = "Alt" }]);
        _store.Save([new FolderNode { Name = "Neu" }]);
        File.WriteAllText(_store.FilePath, "{ das ist kein gültiges JSON");

        var result = _store.Load();

        Assert.Equal(ConnectionLoadStatus.RestoredFromBackup, result.Status);
        Assert.Equal("Alt", Assert.Single(result.Items).Name);
        Assert.True(File.Exists(result.BrokenFilePath));

        // Die wiederhergestellte Datei ist wieder die Hauptdatei
        Assert.Equal(ConnectionLoadStatus.Loaded, _store.Load().Status);
    }

    [Fact]
    public void Load_BrokenFileWithoutBackup_StartsEmptyAndKeepsBrokenFile()
    {
        File.WriteAllText(_store.FilePath, "kaputt");

        var result = _store.Load();

        Assert.Equal(ConnectionLoadStatus.Unreadable, result.Status);
        Assert.Empty(result.Items);
        Assert.Equal("kaputt", File.ReadAllText(result.BrokenFilePath!));
    }

    [Fact]
    public void Load_PasswordFromOtherPc_IsMarkedUnreadable()
    {
        var folder = new FolderNode
        {
            Name = "Ordner",
            Children =
            [
                new ConnectionNode { Name = "fremd", EncryptedPassword = RandomNumberGenerator.GetBytes(100) },
                new ConnectionNode { Name = "eigen", EncryptedPassword = CredentialProtector.Protect("ok") },
                new ConnectionNode { Name = "ohne" },
            ],
        };
        _store.Save([folder]);

        var result = _store.Load();

        Assert.Equal(1, result.UnreadablePasswordCount);
        var connections = TreeNode.AllConnections(result.Items).ToDictionary(c => c.Name);
        Assert.True(connections["fremd"].IsPasswordUnreadable);
        Assert.False(connections["eigen"].IsPasswordUnreadable);
        Assert.False(connections["ohne"].IsPasswordUnreadable);
    }
}

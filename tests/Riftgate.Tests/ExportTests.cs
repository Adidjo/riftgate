using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Riftgate.Models;
using Riftgate.Services;
using Riftgate.ViewModels;

namespace Riftgate.Tests;

/// <summary>
/// Tests für Export und Import (Umzug auf einen neuen PC): Verschlüsselung, Roundtrip, Fehlerfälle
/// und die Abläufe im MainViewModel (ohne echte Fenster).
/// </summary>
public sealed class ExportTests : IDisposable
{
    private const string Secret = "Geheim-äöü-123!";
    private const string Master = "Umzug-2026!";

    private readonly TempDirectory _directory = new();
    private readonly FakeDialogService _dialogs = new();

    public void Dispose() => _directory.Dispose();

    private static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);

    /// <summary>Ordner "Kunde" mit Unterordner "Web" und zwei Verbindungen, eine davon mit Passwort; dazu eine Verbindung ohne Ordner.</summary>
    private static List<TreeNode> CreateItems()
    {
        var web = new FolderNode { Name = "Web" };
        web.Children.Add(new ConnectionNode { Name = "web01", Host = "10.1.0.5", UserName = "admin", Protocol = Protocol.Ssh, Port = 22 });
        var customer = new FolderNode { Name = "Kunde" };
        customer.Children.Add(new ConnectionNode
        {
            Name = "dc01",
            Host = "dc01.kunde.local",
            UserName = "administrator",
            Domain = "KUNDE",
            Notes = "Hauptserver",
            EncryptedPassword = CredentialProtector.Protect(Secret),
        });
        customer.Children.Add(web);
        return [new ConnectionNode { Name = "lokal", Host = "127.0.0.1" }, customer];
    }

    private static string DecryptPassword(ConnectionNode connection)
    {
        var plain = CredentialProtector.Unprotect(connection.EncryptedPassword!);
        try
        {
            return Encoding.UTF8.GetString(plain);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
        }
    }

    // ===== Verschlüsselte Datei =====

    [Fact]
    public void ExportWithPasswords_ThenImport_RestoresEverything()
    {
        var items = CreateItems();

        var file = ConnectionExport.Create(items, Utf8(Master), out var exported);
        var imported = ConnectionExport.Open(ConnectionExport.ReadEnvelope(file), Utf8(Master), out var summary);

        Assert.Equal(new ExportSummary(3, 2, 1, 0), exported);
        Assert.Equal(new ExportSummary(3, 2, 1, 0), summary);

        var dc01 = TreeNode.AllConnections(imported).Single(c => c.Name == "dc01");
        Assert.Equal("dc01.kunde.local", dc01.Host);
        Assert.Equal("KUNDE", dc01.Domain);
        Assert.Equal("Hauptserver", dc01.Notes);
        Assert.Equal(Secret, DecryptPassword(dc01));

        // Struktur und IDs bleiben erhalten
        var customer = Assert.IsType<FolderNode>(imported[1]);
        Assert.Equal("Kunde", customer.Name);
        Assert.Equal("Web", Assert.IsType<FolderNode>(customer.Children[1]).Name);
        Assert.Equal(items[1].Id, customer.Id);
        Assert.Equal(Protocol.Ssh, TreeNode.AllConnections(imported).Single(c => c.Name == "web01").Protocol);
    }

    [Fact]
    public void EncryptedFile_ContainsNoPlainTextAtAll()
    {
        var file = ConnectionExport.Create(CreateItems(), Utf8(Master), out _);
        var text = Encoding.UTF8.GetString(file);

        // Weder Passwort (auch nicht als Base64) noch Hosts oder Namen stehen lesbar in der Datei
        Assert.DoesNotContain(Secret, text);
        Assert.DoesNotContain(Convert.ToBase64String(Utf8(Secret)), text);
        Assert.DoesNotContain("dc01", text);
        Assert.DoesNotContain("10.1.0.5", text);
    }

    [Fact]
    public void EncryptedFile_UsesPbkdf2With600000IterationsAndRandomSaltAndNonce()
    {
        var first = ConnectionExport.ReadEnvelope(ConnectionExport.Create(CreateItems(), Utf8(Master), out _));
        var second = ConnectionExport.ReadEnvelope(ConnectionExport.Create(CreateItems(), Utf8(Master), out _));

        Assert.Equal("PBKDF2-SHA256", first.Encryption!.Kdf);
        Assert.Equal(600_000, first.Encryption.Iterations);
        Assert.Equal("AES-256-GCM", first.Encryption.Cipher);
        Assert.Equal(16, first.Encryption.Salt.Length);
        Assert.Equal(12, first.Encryption.Nonce.Length);
        Assert.NotEqual(first.Encryption.Salt, second.Encryption!.Salt);
        Assert.NotEqual(first.Encryption.Nonce, second.Encryption.Nonce);
        Assert.True(first.ContainsPasswords);
    }

    [Fact]
    public void WrongMasterPassword_IsDetected()
    {
        var envelope = ConnectionExport.ReadEnvelope(ConnectionExport.Create(CreateItems(), Utf8(Master), out _));

        Assert.Throws<WrongMasterPasswordException>(() => ConnectionExport.Open(envelope, Utf8("falsch-falsch"), out _));
    }

    [Fact]
    public void ChangedContent_IsDetected()
    {
        var envelope = ConnectionExport.ReadEnvelope(ConnectionExport.Create(CreateItems(), Utf8(Master), out _));
        envelope.Data![10] ^= 0xFF;

        Assert.Throws<WrongMasterPasswordException>(() => ConnectionExport.Open(envelope, Utf8(Master), out _));
    }

    [Fact]
    public void ChangedHeader_IsDetected()
    {
        // Die Kopfdaten sind mitgeschützt: Eine andere Anzahl Durchläufe darf nicht unbemerkt bleiben
        var json = JsonNode.Parse(ConnectionExport.Create(CreateItems(), Utf8(Master), out _))!;
        json["encryption"]!["iterations"] = 700_000;
        var envelope = ConnectionExport.ReadEnvelope(Utf8(json.ToJsonString()));

        Assert.Throws<WrongMasterPasswordException>(() => ConnectionExport.Open(envelope, Utf8(Master), out _));
    }

    [Fact]
    public void UnreadablePassword_IsSkippedAndCounted()
    {
        var items = CreateItems();
        TreeNode.AllConnections(items).Single(c => c.Name == "web01").EncryptedPassword = [1, 2, 3, 4];

        ConnectionExport.Create(items, Utf8(Master), out var summary);

        Assert.Equal(1, summary.Passwords);
        Assert.Equal(1, summary.SkippedPasswords);
    }

    [Fact]
    public void Export_DoesNotChangeTheOriginalItems()
    {
        var items = CreateItems();
        var blob = TreeNode.AllConnections(items).Single(c => c.Name == "dc01").EncryptedPassword;

        ConnectionExport.Create(items, null, out _);

        Assert.Same(blob, TreeNode.AllConnections(items).Single(c => c.Name == "dc01").EncryptedPassword);
    }

    // ===== Ohne Passwörter =====

    [Fact]
    public void ExportWithoutPasswords_IsReadableButHasNoPasswords()
    {
        var file = ConnectionExport.Create(CreateItems(), null, out var summary);
        var envelope = ConnectionExport.ReadEnvelope(file);

        Assert.Null(envelope.Encryption);
        Assert.False(envelope.ContainsPasswords);
        Assert.Equal(0, summary.Passwords);
        Assert.DoesNotContain("encryptedPassword", Encoding.UTF8.GetString(file));

        var imported = ConnectionExport.Open(envelope, null, out var importSummary);
        Assert.Equal(3, importSummary.Connections);
        Assert.All(TreeNode.AllConnections(imported), c => Assert.False(c.HasPassword));
    }

    // ===== Ungültige Dateien =====

    [Theory]
    [InlineData("kein JSON")]
    [InlineData("{ \"items\": [] }")]
    [InlineData("{ \"format\": \"riftgate-export\", \"schemaVersion\": 99, \"items\": [] }")]
    [InlineData("{ \"format\": \"riftgate-export\", \"schemaVersion\": 1, \"encryption\": { \"kdf\": \"PBKDF2-SHA256\" } }")]
    public void InvalidFile_IsRejected(string content)
    {
        Assert.Throws<ExportFormatException>(() => ConnectionExport.ReadEnvelope(Utf8(content)));
    }

    [Fact]
    public void TooFewIterations_AreRejected()
    {
        var json = JsonNode.Parse(ConnectionExport.Create(CreateItems(), Utf8(Master), out _))!;
        json["encryption"]!["iterations"] = 1000;
        var envelope = ConnectionExport.ReadEnvelope(Utf8(json.ToJsonString()));

        Assert.Throws<ExportFormatException>(() => ConnectionExport.Open(envelope, Utf8(Master), out _));
    }

    // ===== Abläufe im MainViewModel =====

    private string ExportPath => Path.Combine(_directory.Path, "export.riftgate");

    [Fact]
    public async Task ExportCommand_WritesFileAndReports()
    {
        var vm = new MainViewModel(CreateItems(), _dialogs, _ => { });
        _dialogs.FilePathAnswer = ExportPath;

        await vm.ExportConnectionsCommand.ExecuteAsync(null);

        Assert.True(File.Exists(ExportPath));
        Assert.Equal("Exportieren", Assert.Single(_dialogs.ShownMessages));
        Assert.StartsWith("Exportiert: 3 Verbindungen in 2 Ordnern, davon 1 mit Passwort.", _dialogs.ShownMessageTexts[0]);
    }

    [Fact]
    public async Task ExportCommand_Canceled_WritesNothing()
    {
        var vm = new MainViewModel(CreateItems(), _dialogs, _ => { });
        _dialogs.ExportCanceled = true;
        _dialogs.FilePathAnswer = ExportPath;

        await vm.ExportConnectionsCommand.ExecuteAsync(null);

        Assert.False(File.Exists(ExportPath));
        Assert.Empty(_dialogs.ShownMessages);
    }

    [Fact]
    public async Task Import_IntoEmptyList_TakesEverythingWithoutAsking()
    {
        var items = CreateItems();
        File.WriteAllBytes(ExportPath, ConnectionExport.Create(items, Utf8(Master), out _));
        var saver = new FakeSaver();
        var vm = new MainViewModel([], _dialogs, saver.Save);
        _dialogs.FilePathAnswer = ExportPath;
        _dialogs.ImportMasterPasswords.Enqueue(Master);

        await vm.ImportConnectionsCommand.ExecuteAsync(null);

        Assert.Equal(0, _dialogs.ChoiceCount);
        Assert.Equal(3, vm.AllConnections().Count());
        Assert.Equal(items[0].Id, vm.RootItems[0].Node.Id);
        Assert.Equal(1, saver.SaveCount);
        Assert.Equal(Secret, DecryptPassword(vm.AllConnections().Single(c => c.Name == "dc01").Model));
        Assert.Equal("Importiert: 3 Verbindungen in 2 Ordnern, davon 1 mit Passwort.", Assert.Single(_dialogs.ShownMessageTexts));
    }

    [Fact]
    public async Task Import_WrongPasswordFirst_AsksAgain()
    {
        File.WriteAllBytes(ExportPath, ConnectionExport.Create(CreateItems(), Utf8(Master), out _));
        var vm = new MainViewModel([], _dialogs, _ => { });
        _dialogs.FilePathAnswer = ExportPath;
        _dialogs.ImportMasterPasswords.Enqueue("falsch-falsch");
        _dialogs.ImportMasterPasswords.Enqueue(Master);

        await vm.ImportConnectionsCommand.ExecuteAsync(null);

        Assert.Equal([false, true], _dialogs.MasterPasswordWrongHints);
        Assert.Equal(3, vm.AllConnections().Count());
    }

    [Fact]
    public async Task Import_Replace_ClosesTabsAndReplacesList()
    {
        File.WriteAllBytes(ExportPath, ConnectionExport.Create(CreateItems(), Utf8(Master), out _));
        var vm = new MainViewModel([new ConnectionNode { Name = "alt", Host = "alt" }], _dialogs, _ => { });
        vm.OpenConnectionCommand.Execute(vm.AllConnections().Single());
        _dialogs.FilePathAnswer = ExportPath;
        _dialogs.ImportMasterPasswords.Enqueue(Master);
        _dialogs.ChoiceAnswer = DialogChoice.Primary;

        await vm.ImportConnectionsCommand.ExecuteAsync(null);

        Assert.Equal(1, _dialogs.ChoiceCount);
        Assert.Empty(vm.OpenTabs);
        Assert.Empty(vm.RecentConnections);
        Assert.DoesNotContain(vm.AllConnections(), c => c.Name == "alt");
        Assert.Equal(3, vm.AllConnections().Count());
    }

    [Fact]
    public async Task Import_Add_PutsEntriesIntoNewFolderWithNewIds()
    {
        var items = CreateItems();
        File.WriteAllBytes(ExportPath, ConnectionExport.Create(items, null, out _));

        // Gleiche Datei zweimal hinzufügen: Es darf keine doppelten IDs geben
        var vm = new MainViewModel(CreateItems(), _dialogs, _ => { });
        _dialogs.FilePathAnswer = ExportPath;
        _dialogs.ChoiceAnswer = DialogChoice.Secondary;

        await vm.ImportConnectionsCommand.ExecuteAsync(null);
        await vm.ImportConnectionsCommand.ExecuteAsync(null);

        Assert.Equal(9, vm.AllConnections().Count());
        Assert.Equal(vm.AllItems().Count(), vm.AllItems().Select(i => i.Node.Id).Distinct().Count());
        var imported = vm.RootItems.OfType<FolderItemViewModel>().Last();
        Assert.StartsWith("Importiert ", imported.Name);
        Assert.Equal(3, imported.ConnectionCount);
    }

    [Fact]
    public async Task Import_Canceled_ChangesNothing()
    {
        File.WriteAllBytes(ExportPath, ConnectionExport.Create(CreateItems(), null, out _));
        var saver = new FakeSaver();
        var vm = new MainViewModel([new ConnectionNode { Name = "alt", Host = "alt" }], _dialogs, saver.Save);
        _dialogs.FilePathAnswer = ExportPath;
        _dialogs.ChoiceAnswer = DialogChoice.Cancel;

        await vm.ImportConnectionsCommand.ExecuteAsync(null);

        Assert.Equal("alt", vm.AllConnections().Single().Name);
        Assert.Equal(0, saver.SaveCount);
    }

    [Fact]
    public async Task Import_InvalidFile_ExplainsProblem()
    {
        File.WriteAllText(ExportPath, "irgendwas");
        var vm = new MainViewModel([], _dialogs, _ => { });
        _dialogs.FilePathAnswer = ExportPath;

        await vm.ImportConnectionsCommand.ExecuteAsync(null);

        Assert.StartsWith("Das ist keine gültige Riftgate-Export-Datei", Assert.Single(_dialogs.ShownMessageTexts));
        Assert.Empty(vm.RootItems);
    }
}

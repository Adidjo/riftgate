using System.IO;
using System.Net.Sockets;
using Renci.SshNet.Common;
using Renci.SshNet.Messages.Transport;
using Riftgate.Models;
using Riftgate.Ssh;
using Riftgate.ViewModels;

namespace Riftgate.Tests;

/// <summary>
/// Tests für SSH im Tab: Öffnen, bekannte Server-Schlüssel, Rückfragen und Fehlermeldungen.
/// Die echte Verbindung und die Terminal-Anzeige werden hier nicht aufgebaut (brauchen einen Server).
/// </summary>
public sealed class SshTests : IDisposable
{
    private const string Fingerprint = "ohD8VZEXGWo6Ez8GSEJQ9WpafgLFsOfLOtGGQCQo6Og";
    private const string OtherFingerprint = "Xz1YtQWm3c2Pq7hJkLmN0oPqRsTuVwXyZaBcDeFgHiJ";

    private readonly TempDirectory _directory = new();
    private readonly FakeDialogService _dialogs = new();

    public void Dispose() => _directory.Dispose();

    private KnownHostsStore CreateStore() => new(_directory.Path);

    private static ConnectionNode Ssh(string host = "10.0.0.1") =>
        new() { Name = "ssh-test", Protocol = Protocol.Ssh, Host = host, UserName = "root", Port = 22 };

    // ===== Öffnen =====

    [Fact]
    public void OpenSsh_OpensTabLikeRdp()
    {
        var vm = new MainViewModel([Ssh()], _dialogs, _ => { });
        var connection = vm.AllConnections().Single();

        vm.OpenConnectionCommand.Execute(connection);

        var tab = Assert.Single(vm.OpenTabs);
        Assert.Same(connection, tab.Connection);
        Assert.Same(tab, vm.SelectedTab);
        Assert.True(connection.IsOpen);
        Assert.Same(connection, Assert.Single(vm.RecentConnections));
    }

    [Fact]
    public void OpenSsh_Twice_ReusesTab()
    {
        var vm = new MainViewModel([Ssh()], _dialogs, _ => { });
        var connection = vm.AllConnections().Single();

        vm.OpenConnectionCommand.Execute(connection);
        vm.OpenConnectionCommand.Execute(connection);

        Assert.Single(vm.OpenTabs);
    }

    // ===== Bekannte Server-Schlüssel =====

    [Fact]
    public void KnownHosts_UnknownThenTrusted()
    {
        var store = CreateStore();
        Assert.Equal(HostKeyStatus.Unknown, store.Check("server", 22, "ssh-ed25519", Fingerprint));

        store.Trust("server", 22, "ssh-ed25519", Fingerprint);

        Assert.Equal(HostKeyStatus.Trusted, store.Check("server", 22, "ssh-ed25519", Fingerprint));
    }

    [Fact]
    public void KnownHosts_OtherFingerprint_IsChanged()
    {
        var store = CreateStore();
        store.Trust("server", 22, "ssh-ed25519", Fingerprint);

        Assert.Equal(HostKeyStatus.Changed, store.Check("server", 22, "ssh-ed25519", OtherFingerprint));
    }

    [Fact]
    public void KnownHosts_OtherKeyTypeOrPortOrHost_IsUnknown()
    {
        var store = CreateStore();
        store.Trust("server", 22, "ssh-ed25519", Fingerprint);

        Assert.Equal(HostKeyStatus.Unknown, store.Check("server", 22, "ecdsa-sha2-nistp256", OtherFingerprint));
        Assert.Equal(HostKeyStatus.Unknown, store.Check("server", 2222, "ssh-ed25519", Fingerprint));
        Assert.Equal(HostKeyStatus.Unknown, store.Check("other", 22, "ssh-ed25519", Fingerprint));
    }

    [Fact]
    public void KnownHosts_HostNameIgnoresCaseAndSpaces()
    {
        var store = CreateStore();
        store.Trust(" Server.Firma.Local ", 22, "ssh-ed25519", Fingerprint);

        Assert.Equal(HostKeyStatus.Trusted, store.Check("server.firma.local", 22, "ssh-ed25519", Fingerprint));
    }

    [Fact]
    public void KnownHosts_SurvivesRestartAndReplacesOldKey()
    {
        CreateStore().Trust("server", 22, "ssh-ed25519", Fingerprint);
        CreateStore().Trust("server", 22, "ssh-ed25519", OtherFingerprint);

        // Neue Instanz = wie nach einem Neustart der App
        var store = CreateStore();
        Assert.Equal(HostKeyStatus.Trusted, store.Check("server", 22, "ssh-ed25519", OtherFingerprint));
        Assert.Equal(HostKeyStatus.Changed, store.Check("server", 22, "ssh-ed25519", Fingerprint));
        Assert.Contains("\"schemaVersion\": 1", File.ReadAllText(store.FilePath));
    }

    [Fact]
    public void KnownHosts_BrokenFile_IsMovedAsideAndTreatedAsEmpty()
    {
        var store = CreateStore();
        File.WriteAllText(store.FilePath, "{ kaputt");

        Assert.Equal(HostKeyStatus.Unknown, store.Check("server", 22, "ssh-ed25519", Fingerprint));
        Assert.Single(Directory.GetFiles(_directory.Path, "known_hosts.broken-*.json"));
    }

    // ===== Rückfrage beim Verbinden =====

    [Fact]
    public void Verify_TrustedKey_ConnectsWithoutQuestion()
    {
        var store = CreateStore();
        store.Trust("server", 22, "ssh-ed25519", Fingerprint);

        Assert.True(HostKeyVerifier.Verify(new ServerKey("server", 22, "ssh-ed25519", Fingerprint), store, _dialogs));
        Assert.Empty(_dialogs.AskedConfirmations);
    }

    [Fact]
    public void Verify_UnknownKey_AsksAndRemembers()
    {
        var store = CreateStore();
        var key = new ServerKey("server", 22, "ssh-ed25519", Fingerprint);

        Assert.True(HostKeyVerifier.Verify(key, store, _dialogs));

        var question = Assert.Single(_dialogs.AskedConfirmations);
        Assert.Equal("Unbekannter Server", question.Title);
        Assert.False(question.CancelIsDefault);
        Assert.Equal(HostKeyStatus.Trusted, store.Check("server", 22, "ssh-ed25519", Fingerprint));
    }

    [Fact]
    public void Verify_UnknownKey_Declined_DoesNotConnectOrRemember()
    {
        var store = CreateStore();
        _dialogs.ConfirmAnswer = false;

        Assert.False(HostKeyVerifier.Verify(new ServerKey("server", 22, "ssh-ed25519", Fingerprint), store, _dialogs));
        Assert.Equal(HostKeyStatus.Unknown, store.Check("server", 22, "ssh-ed25519", Fingerprint));
    }

    [Fact]
    public void Verify_ChangedKey_WarnsWithCancelAsDefault()
    {
        var store = CreateStore();
        store.Trust("server", 22, "ssh-ed25519", Fingerprint);
        _dialogs.ConfirmAnswer = false;

        Assert.False(HostKeyVerifier.Verify(new ServerKey("server", 22, "ssh-ed25519", OtherFingerprint), store, _dialogs));

        var question = Assert.Single(_dialogs.AskedConfirmations);
        Assert.Equal("Warnung: Server-Schlüssel hat sich geändert", question.Title);
        Assert.True(question.CancelIsDefault);

        // Der alte Schlüssel bleibt gespeichert
        Assert.Equal(HostKeyStatus.Trusted, store.Check("server", 22, "ssh-ed25519", Fingerprint));
    }

    [Fact]
    public void Verify_ChangedKey_Accepted_ReplacesKey()
    {
        var store = CreateStore();
        store.Trust("server", 22, "ssh-ed25519", Fingerprint);

        Assert.True(HostKeyVerifier.Verify(new ServerKey("server", 22, "ssh-ed25519", OtherFingerprint), store, _dialogs));
        Assert.Equal(HostKeyStatus.Trusted, store.Check("server", 22, "ssh-ed25519", OtherFingerprint));
    }

    // ===== Fehlermeldungen =====

    [Theory]
    [InlineData(SocketError.HostNotFound, "Der Server „srv01“ wurde nicht gefunden. Stimmt der Name?")]
    [InlineData(SocketError.ConnectionRefused, "Der Server „srv01“ lehnt Verbindungen auf Port 2222 ab. Läuft dort ein SSH-Dienst?")]
    [InlineData(SocketError.TimedOut, "Der Server „srv01“ antwortet nicht. Ist er eingeschaltet und im Netzwerk erreichbar?")]
    [InlineData(SocketError.ConnectionReset, "Die Verbindung zum Server wurde unterbrochen.")]
    public void Describe_NetworkErrors(SocketError code, string expected)
    {
        Assert.Equal(expected, SshErrorMessages.Describe(new SocketException((int)code), "srv01", 2222));
    }

    [Fact]
    public void Describe_FindsNetworkErrorInsideSshError()
    {
        var error = new SshConnectionException("Verbindung fehlgeschlagen", new SocketException((int)SocketError.HostNotFound));

        Assert.Contains("wurde nicht gefunden", SshErrorMessages.Describe(error, "srv01", 22));
    }

    [Fact]
    public void Describe_SshErrors()
    {
        Assert.StartsWith("Anmeldung fehlgeschlagen", SshErrorMessages.Describe(new SshAuthenticationException("Permission denied (password)."), "srv01", 22));
        Assert.Contains("antwortet nicht", SshErrorMessages.Describe(new SshOperationTimeoutException(), "srv01", 22));
        Assert.Equal(
            "Die Verbindung zum Server wurde unterbrochen.",
            SshErrorMessages.Describe(new SshConnectionException("weg", DisconnectReason.ConnectionLost), "srv01", 22));
        Assert.StartsWith(
            "Riftgate und der Server konnten sich",
            SshErrorMessages.Describe(new SshConnectionException("kex", DisconnectReason.KeyExchangeFailed), "srv01", 22));
    }

    [Fact]
    public void Describe_UnknownError_ShowsDetails()
    {
        Assert.Equal(
            "Die Verbindung konnte nicht aufgebaut werden. (Details: etwas Seltsames)",
            SshErrorMessages.Describe(new InvalidOperationException("etwas Seltsames"), "srv01", 22));
    }
}

using Riftgate.Models;
using Riftgate.Services;
using Riftgate.ViewModels;

namespace Riftgate.Tests;

/// <summary>
/// Tests für SSH: sichere Argumente und Verhalten beim Öffnen (ohne echtes Terminal).
/// </summary>
public class SshTests
{
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeSshLauncher _launcher = new();

    private MainViewModel CreateViewModel(ConnectionNode connection) => new([connection], _dialogs, _ => { }, _launcher);

    private static ConnectionNode Ssh(string host, string user = "root", int port = 22) =>
        new() { Name = "ssh-test", Protocol = Protocol.Ssh, Host = host, UserName = user, Port = port };

    [Fact]
    public void BuildSshArguments_WithUser()
    {
        Assert.Equal(["-p", "2222", "root@10.0.0.1"], SshLauncher.BuildSshArguments(Ssh("10.0.0.1", port: 2222)));
    }

    [Fact]
    public void BuildSshArguments_WithoutUser()
    {
        Assert.Equal(["-p", "22", "server.local"], SshLauncher.BuildSshArguments(Ssh("server.local", user: "")));
    }

    [Theory]
    [InlineData("10.0.0.1", "root")]
    [InlineData("srv-web01.firma.local", "admin.user")]
    [InlineData("fe80::1%eth0", "")]
    [InlineData("[2001:db8::1]", "DOMAIN\\jörg")]
    public void IsValid_AcceptsNormalValues(string host, string user)
    {
        Assert.True(SshLauncher.IsValid(Ssh(host, user)));
    }

    [Theory]
    [InlineData("-oProxyCommand=calc", "root")]  // würde als ssh-Option gelesen
    [InlineData("host; new-tab cmd", "root")]    // ";" trennt Befehle in Windows Terminal
    [InlineData("host name", "root")]
    [InlineData("10.0.0.1", "-oProxyCommand=calc")]
    [InlineData("10.0.0.1", "root;calc")]
    [InlineData("", "root")]
    public void IsValid_RejectsDangerousValues(string host, string user)
    {
        Assert.False(SshLauncher.IsValid(Ssh(host, user)));
    }

    [Fact]
    public void IsValid_RejectsInvalidPort()
    {
        Assert.False(SshLauncher.IsValid(Ssh("10.0.0.1", port: 0)));
        Assert.False(SshLauncher.IsValid(Ssh("10.0.0.1", port: 70000)));
    }

    [Fact]
    public void OpenSsh_StartsLauncherWithoutTab()
    {
        var vm = CreateViewModel(Ssh("10.0.0.1"));
        var connection = vm.AllConnections().Single();

        vm.OpenConnectionCommand.Execute(connection);

        Assert.Equal("10.0.0.1", Assert.Single(_launcher.Launched).Host);
        Assert.Empty(vm.OpenTabs);
        Assert.Equal("SSH „ssh-test“ in Windows Terminal geöffnet", vm.StatusText);
        Assert.Same(connection, Assert.Single(vm.RecentConnections));
    }

    [Fact]
    public void OpenSsh_NotInstalled_ExplainsWhatToDo()
    {
        var vm = CreateViewModel(Ssh("10.0.0.1"));
        _launcher.Result = SshLaunchResult.NotInstalled;

        vm.OpenConnectionCommand.Execute(vm.AllConnections().Single());

        Assert.Contains("SSH nicht verfügbar", _dialogs.ShownMessages);
    }

    [Fact]
    public void OpenSsh_WithoutHost_DoesNotStartAnything()
    {
        var vm = CreateViewModel(Ssh(""));

        vm.OpenConnectionCommand.Execute(vm.AllConnections().Single());

        Assert.Empty(_launcher.Launched);
        Assert.Contains("SSH", _dialogs.ShownMessages);
    }

    /// <summary>Merkt sich, was geöffnet worden wäre, statt ein Terminal zu starten.</summary>
    private sealed class FakeSshLauncher : ISshLauncher
    {
        public SshLaunchResult Result { get; set; } = SshLaunchResult.WindowsTerminal;

        public List<ConnectionNode> Launched { get; } = [];

        public SshLaunchResult Launch(ConnectionNode connection)
        {
            Launched.Add(connection);
            return Result;
        }
    }
}

using Riftgate.Models;
using Riftgate.Services;
using Riftgate.ViewModels;

namespace Riftgate.Tests;

/// <summary>Tests für die Update-Abläufe im MainViewModel (ohne Internet, mit einem Ersatz für GitHub).</summary>
public sealed class UpdateTests
{
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeUpdateService _updates = new();

    private MainViewModel CreateViewModel(params TreeNode[] items)
    {
        var vm = new MainViewModel(items, _dialogs, _ => { });
        vm.UseUpdateService(_updates);
        return vm;
    }

    [Fact]
    public async Task BackgroundCheck_ShowsHintWithoutAnyWindow()
    {
        var vm = CreateViewModel();
        _updates.Result = UpdateCheckResult.Available;

        await vm.CheckForUpdatesInBackgroundAsync();

        Assert.True(vm.IsUpdateAvailable);
        Assert.Equal("Update 1.2.0 verfügbar", vm.UpdateAvailableText);
        Assert.Empty(_dialogs.ShownMessages);
        Assert.Equal(0, _updates.InstallCount);
    }

    [Theory]
    [InlineData(UpdateCheckResult.UpToDate)]
    [InlineData(UpdateCheckResult.Failed)]
    [InlineData(UpdateCheckResult.NotInstalled)]
    public async Task BackgroundCheck_NothingFound_StaysSilent(UpdateCheckResult result)
    {
        var vm = CreateViewModel();
        _updates.Result = result;

        await vm.CheckForUpdatesInBackgroundAsync();

        Assert.False(vm.IsUpdateAvailable);
        Assert.Empty(_dialogs.ShownMessages);
    }

    [Fact]
    public async Task BackgroundCheck_SwitchedOff_DoesNotAskGitHub()
    {
        var vm = CreateViewModel();
        vm.CheckForUpdatesOnStart = false;

        await vm.CheckForUpdatesInBackgroundAsync();

        Assert.Equal(0, _updates.CheckCount);
    }

    [Fact]
    public async Task Install_OnlyAfterConfirmation()
    {
        var vm = CreateViewModel();
        _updates.Result = UpdateCheckResult.Available;
        await vm.CheckForUpdatesInBackgroundAsync();
        _dialogs.ConfirmAnswer = false;

        await vm.InstallUpdateCommand.ExecuteAsync(null);

        Assert.Equal(0, _updates.InstallCount);
    }

    [Fact]
    public async Task Install_WithOpenTabs_WarnsAndInstalls()
    {
        var connection = new ConnectionNode { Name = "dc01", Host = "dc01" };
        var vm = CreateViewModel(connection);
        vm.OpenConnectionCommand.Execute(vm.AllConnections().Single());
        _updates.Result = UpdateCheckResult.Available;
        await vm.CheckForUpdatesInBackgroundAsync();

        await vm.InstallUpdateCommand.ExecuteAsync(null);

        Assert.Equal(1, _updates.InstallCount);
        Assert.Contains("Offene Verbindungen werden dabei getrennt.", _dialogs.ConfirmMessages.Single());
    }

    [Fact]
    public async Task Install_Failed_ExplainsIt()
    {
        var vm = CreateViewModel();
        _updates.Result = UpdateCheckResult.Available;
        _updates.InstallSucceeds = false;
        await vm.CheckForUpdatesInBackgroundAsync();

        await vm.InstallUpdateCommand.ExecuteAsync(null);

        Assert.StartsWith("Das Update konnte nicht installiert werden.", Assert.Single(_dialogs.ShownMessageTexts));
        Assert.False(vm.IsUpdating);
    }

    [Theory]
    [InlineData(UpdateCheckResult.UpToDate, "ist aktuell.")]
    [InlineData(UpdateCheckResult.Failed, "Besteht eine Internetverbindung?")]
    [InlineData(UpdateCheckResult.NotInstalled, "nicht in einer Entwicklungsversion")]
    public async Task ManualCheck_AlwaysGivesFeedback(UpdateCheckResult result, string expected)
    {
        var vm = CreateViewModel();
        _updates.Result = result;

        await vm.CheckForUpdatesCommand.ExecuteAsync(null);

        Assert.Contains(expected, Assert.Single(_dialogs.ShownMessageTexts));
    }

    [Fact]
    public async Task ManualCheck_Found_OffersInstall()
    {
        var vm = CreateViewModel();
        _updates.Result = UpdateCheckResult.Available;

        await vm.CheckForUpdatesCommand.ExecuteAsync(null);

        Assert.StartsWith("Riftgate 1.2.0 ist verfügbar", _dialogs.ConfirmMessages.Single());
        Assert.Equal(1, _updates.InstallCount);
    }

    [Fact]
    public void Setting_IsSavedAndRestored()
    {
        var vm = CreateViewModel();
        vm.CheckForUpdatesOnStart = false;
        var settings = new AppSettings();

        vm.WriteSettings(settings);
        var other = CreateViewModel();
        other.ApplySettings(settings);

        Assert.False(settings.CheckForUpdates);
        Assert.False(other.CheckForUpdatesOnStart);
        Assert.True(new AppSettings().CheckForUpdates);
    }

    /// <summary>Ersatz für Velopack/GitHub.</summary>
    private sealed class FakeUpdateService : IUpdateService
    {
        public UpdateCheckResult Result { get; set; } = UpdateCheckResult.UpToDate;

        public bool InstallSucceeds { get; set; } = true;

        public int CheckCount { get; private set; }

        public int InstallCount { get; private set; }

        public string? AvailableVersion { get; private set; }

        public Task<UpdateCheckResult> CheckAsync()
        {
            CheckCount++;
            AvailableVersion = Result == UpdateCheckResult.Available ? "1.2.0" : null;
            return Task.FromResult(Result);
        }

        public Task<bool> DownloadAndRestartAsync()
        {
            InstallCount++;
            return Task.FromResult(InstallSucceeds);
        }
    }
}

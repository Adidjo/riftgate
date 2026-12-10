using Riftgate.Services;
using Riftgate.ViewModels;

namespace Riftgate.Tests;

/// <summary>
/// Tests für das Einstellungsfenster (ohne echtes Fenster).
/// </summary>
public class SettingsViewModelTests
{
    private readonly FakeDialogService _dialogs = new();

    private MainViewModel CreateMain() => new([], _dialogs, _ => { });

    [Fact]
    public void OpenSettings_ShowsDialog()
    {
        var main = CreateMain();

        main.OpenSettingsCommand.Execute(null);

        Assert.NotNull(_dialogs.ShownSettings);
        Assert.Equal(main.VersionText, _dialogs.ShownSettings!.VersionText);
    }

    [Fact]
    public void ChoosingTheme_ChangesItImmediately()
    {
        var main = CreateMain();
        var settings = new SettingsViewModel(main);
        Assert.True(settings.IsDark);

        settings.IsLight = true;
        Assert.Equal(AppTheme.Light, main.Theme);
        Assert.False(settings.IsDark);

        settings.IsSystemTheme = true;
        Assert.Equal(AppTheme.System, main.Theme);
    }

    [Fact]
    public void Deselecting_DoesNotChangeTheme()
    {
        var main = CreateMain();
        var settings = new SettingsViewModel(main);

        // Ein RadioButton meldet beim Abwählen "false" – das darf nichts umstellen
        settings.IsDark = false;

        Assert.Equal(AppTheme.Dark, main.Theme);
    }

    [Fact]
    public void ChoosingLanguage_IsSavedAndRequiresRestart()
    {
        var main = CreateMain();
        main.ApplySettings(new AppSettings { Language = null });
        var settings = new SettingsViewModel(main);
        Assert.Null(settings.SelectedLanguage.Code);
        Assert.False(settings.IsRestartRequired);

        settings.SelectedLanguage = settings.Languages.Single(l => l.Code == LanguageService.English);

        Assert.Equal(LanguageService.English, main.Language);
        Assert.True(settings.IsRestartRequired);
        var saved = new AppSettings();
        main.WriteSettings(saved);
        Assert.Equal(LanguageService.English, saved.Language);

        // Zurück zur laufenden Sprache: kein Neustart mehr nötig
        settings.SelectedLanguage = settings.Languages.Single(l => l.Code is null);
        Assert.False(settings.IsRestartRequired);
    }

    [Fact]
    public void Restart_AsksTheApp()
    {
        var main = CreateMain();
        var requested = false;
        main.RestartRequested += (_, _) => requested = true;

        new SettingsViewModel(main).Restart();

        Assert.True(requested);
    }

    [Theory]
    [InlineData("de", "de")]
    [InlineData("en", "en")]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("fr", null)]
    public void Normalize_AcceptsOnlyKnownLanguages(string? stored, string? expected) =>
        Assert.Equal(expected, LanguageService.Normalize(stored));

    [Fact]
    public void ThemeChangedElsewhere_UpdatesSelection()
    {
        var main = CreateMain();
        var settings = new SettingsViewModel(main);
        var changed = new List<string?>();
        settings.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        main.ToggleThemeCommand.Execute(null);

        Assert.True(settings.IsLight);
        Assert.Contains(nameof(SettingsViewModel.IsLight), changed);
    }
}

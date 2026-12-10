using System.Windows;
using System.Windows.Media;
using Riftgate.Services;
using Riftgate.ViewModels;
using Riftgate.Views;
using Wpf.Ui.Appearance;

namespace Riftgate;

/// <summary>
/// Die WPF-Anwendung. Richtet beim Start das Theme ein und öffnet das Hauptfenster.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Akzentfarbe von WPF-UI auf unser Violett-Blau setzen (wirkt z. B. auf "Primary"-Buttons)
        var accent = (Color)FindResource("AccentColor");
        ApplicationAccentColorManager.Apply(accent, ApplicationTheme.Dark);

        // Phase 1: Beispieldaten. Ab Phase 2 lädt der ConnectionStore die gespeicherten Verbindungen.
        var viewModel = new MainViewModel(DummyDataService.CreateSampleTree());

        MainWindow = new MainWindow(viewModel);
        MainWindow.Show();
    }
}

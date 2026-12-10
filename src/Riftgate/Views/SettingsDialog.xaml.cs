using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using Riftgate.Services;
using Riftgate.ViewModels;
using Wpf.Ui.Controls;

namespace Riftgate.Views;

/// <summary>
/// Einstellungsfenster: Design, Sprache, Daten &amp; Umzug (Export, Import, Datenordner) und Info (Version).
/// </summary>
public partial class SettingsDialog : FluentWindow
{
    private readonly SettingsViewModel _viewModel;

    public SettingsDialog(SettingsViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        Loaded += (_, _) => DarkOption.Focus();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        _viewModel.Detach();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Restart_Click(object sender, RoutedEventArgs e)
    {
        // Erst dieses Fenster schliessen, dann neu starten (das Hauptfenster wird dabei geschlossen)
        Close();
        _viewModel.Restart();
    }

    private void OpenDataFolder_Click(object sender, RoutedEventArgs e) => OpenFolder(AppPaths.DataDirectory);

    /// <summary>Öffnet einen Ordner im Explorer (legt ihn an, falls er noch fehlt).</summary>
    private static void OpenFolder(string path)
    {
        try
        {
            Directory.CreateDirectory(path);
            Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { path }, UseShellExecute = false })?.Dispose();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            Log.Warn($"Ordner konnte nicht geöffnet werden: {path}", ex);
        }
    }
}

using System.Windows;
using Riftgate.Resources;
using Riftgate.ViewModels;
using Riftgate.Views;

namespace Riftgate.Services;

/// <summary>
/// Öffnet die echten Dialogfenster der App, jeweils modal über dem aktiven Fenster.
/// </summary>
public sealed class DialogService : IDialogService
{
    public bool EditConnection(ConnectionEditorViewModel editor) =>
        ShowModal(new ConnectionDialog(editor));

    public string? AskForName(string title, string label, string initialValue)
    {
        var dialog = new NameDialog(title, label, initialValue);
        return ShowModal(dialog) ? dialog.EnteredName : null;
    }

    public bool Confirm(string title, string message, string confirmText, bool cancelIsDefault = false) =>
        ShowModal(new MessageDialog(title, message, confirmText, showCancel: true, cancelIsDefault));

    public byte[]? AskForPassword(string title, string label)
    {
        var dialog = new PasswordDialog(title, label);
        return ShowModal(dialog) ? dialog.EnteredPassword : null;
    }

    public DialogChoice Choose(string title, string message, string primaryText, string secondaryText)
    {
        var dialog = new MessageDialog(title, message, primaryText, showCancel: true);
        dialog.ShowSecondaryButton(secondaryText);
        if (!ShowModal(dialog))
        {
            return DialogChoice.Cancel;
        }

        return dialog.ChoseSecondary ? DialogChoice.Secondary : DialogChoice.Primary;
    }

    public ExportOptions? AskExportOptions()
    {
        var dialog = new MasterPasswordDialog(isExport: true);
        if (!ShowModal(dialog))
        {
            return null;
        }

        return new ExportOptions(dialog.IncludePasswords ? dialog.EnteredPassword : null);
    }

    public byte[]? AskMasterPassword(bool wasWrong)
    {
        var dialog = new MasterPasswordDialog(isExport: false, showWrongPassword: wasWrong);
        return ShowModal(dialog) ? dialog.EnteredPassword : null;
    }

    public string? AskExportFilePath(string suggestedFileName)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = Strings.Export_SaveTitle,
            FileName = suggestedFileName,
            DefaultExt = ExportFileExtension,
            Filter = ExportFileFilter,
            AddExtension = true,
            OverwritePrompt = true,
        };
        return ShowFileDialog(dialog) ? dialog.FileName : null;
    }

    public string? AskImportFilePath()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = Strings.Import_OpenTitle,
            DefaultExt = ExportFileExtension,
            Filter = ExportFileFilter,
            CheckFileExists = true,
        };
        return ShowFileDialog(dialog) ? dialog.FileName : null;
    }

    public void ShowMessage(string title, string message) =>
        ShowModal(new MessageDialog(title, message, "OK", showCancel: false));

    public void ShowSettings(SettingsViewModel settings) =>
        ShowModal(new SettingsDialog(settings));

    /// <summary>Dateiendung der Export-Dateien.</summary>
    private const string ExportFileExtension = ".riftgate";

    private static string ExportFileFilter => $"{Strings.Export_FileType} (*.riftgate)|*.riftgate";

    /// <summary>Das gerade aktive Fenster (z. B. die Einstellungen), sonst das Hauptfenster.</summary>
    private static Window? ActiveWindow() =>
        Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) ?? Application.Current.MainWindow;

    /// <summary>Zeigt einen Datei-Dialog von Windows über dem aktiven Fenster.</summary>
    private static bool ShowFileDialog(Microsoft.Win32.CommonDialog dialog) =>
        (ActiveWindow() is { } owner ? dialog.ShowDialog(owner) : dialog.ShowDialog()) == true;

    /// <summary>Zeigt ein Fenster modal. True, wenn es mit OK/Speichern geschlossen wurde.</summary>
    private static bool ShowModal(Window dialog)
    {
        var owner = ActiveWindow();
        if (owner is not null && owner != dialog && owner.IsVisible)
        {
            dialog.Owner = owner;
        }
        else
        {
            dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        return dialog.ShowDialog() == true;
    }
}

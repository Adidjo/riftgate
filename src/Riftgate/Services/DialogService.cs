using System.Windows;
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

    public void ShowMessage(string title, string message) =>
        ShowModal(new MessageDialog(title, message, "OK", showCancel: false));

    public void ShowSettings(SettingsViewModel settings) =>
        ShowModal(new SettingsDialog(settings));

    /// <summary>Zeigt ein Fenster modal. True, wenn es mit OK/Speichern geschlossen wurde.</summary>
    private static bool ShowModal(Window dialog)
    {
        var owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
                    ?? Application.Current.MainWindow;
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

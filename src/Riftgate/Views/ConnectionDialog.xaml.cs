using System.ComponentModel;
using System.Windows;
using Riftgate.ViewModels;
using Wpf.Ui.Controls;

namespace Riftgate.Views;

/// <summary>
/// Dialog "Neue Verbindung" / "Verbindung bearbeiten".
/// </summary>
/// <remarks>
/// Die PasswordBox lässt sich absichtlich nicht per Binding anbinden. Darum wird das Passwort
/// hier beim Speichern einmal ausgelesen, sofort verschlüsselt und das Feld danach geleert.
/// Einschränkung: <see cref="System.Windows.Controls.PasswordBox.Password"/> liefert einen .NET-String,
/// der sich nicht gezielt löschen lässt. Er wird nirgends gespeichert und lebt nur kurz.
/// </remarks>
public partial class ConnectionDialog : FluentWindow
{
    private readonly ConnectionEditorViewModel _editor;

    public ConnectionDialog(ConnectionEditorViewModel editor)
    {
        _editor = editor;
        DataContext = editor;
        InitializeComponent();

        _editor.PropertyChanged += Editor_PropertyChanged;
        Closed += (_, _) =>
        {
            _editor.PropertyChanged -= Editor_PropertyChanged;
            PasswordInput.Clear();
        };
    }

    /// <summary>Nach "Passwort ändern" direkt ins Passwortfeld springen.</summary>
    private void Editor_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ConnectionEditorViewModel.IsChangeRequested) or nameof(ConnectionEditorViewModel.IsRemoveRequested))
        {
            Dispatcher.BeginInvoke(() => PasswordInput.Focus(), System.Windows.Threading.DispatcherPriority.Input);
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!_editor.Validate())
        {
            return;
        }

        // Nur übernehmen, wenn das Eingabefeld überhaupt sichtbar ist
        if (_editor.ShowPasswordInput)
        {
            _editor.SetNewPassword(PasswordInput.Password);
        }

        PasswordInput.Clear();
        DialogResult = true;
    }
}

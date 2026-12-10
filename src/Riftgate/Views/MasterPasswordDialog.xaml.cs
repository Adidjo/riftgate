using System.Text;
using System.Windows;
using Riftgate.Resources;
using Riftgate.Services;
using Wpf.Ui.Controls;

namespace Riftgate.Views;

/// <summary>
/// Fragt nach dem Master-Passwort für Export oder Import.
/// </summary>
/// <remarks>
/// Export: Wahl "mit Passwörtern" (Master-Passwort zweimal eingeben, mindestens
/// <see cref="ConnectionExport.MinMasterPasswordLength"/> Zeichen) oder "ohne Passwörter".
/// Import: Master-Passwort einmal eingeben.
/// Die PasswordBox liefert nur einen String (lässt sich nicht löschen); er wird sofort in UTF-8-Bytes
/// umgewandelt und die Felder werden geleert. Der Aufrufer überschreibt die Bytes nach Gebrauch.
/// </remarks>
public partial class MasterPasswordDialog : FluentWindow
{
    private readonly bool _isExport;

    /// <param name="isExport">True: Export-Modus (mit Wahl und Wiederholung), false: Import.</param>
    /// <param name="showWrongPassword">Nur Import: Hinweis, dass das letzte Passwort falsch war.</param>
    public MasterPasswordDialog(bool isExport, bool showWrongPassword = false)
    {
        InitializeComponent();
        _isExport = isExport;

        var title = isExport ? Strings.MasterPwDlg_ExportTitle : Strings.MasterPwDlg_ImportTitle;
        Title = title;
        DialogTitleBar.Title = title;
        OkButton.Content = isExport ? Strings.MasterPwDlg_Export : Strings.MasterPwDlg_Import;
        IntroText.Text = isExport ? Strings.MasterPwDlg_ExportIntro : Strings.MasterPwDlg_ImportIntro;

        if (!isExport)
        {
            ExportChoicePanel.Visibility = Visibility.Collapsed;
            RepeatPanel.Visibility = Visibility.Collapsed;
        }

        if (showWrongPassword)
        {
            ShowError(Strings.MasterPwDlg_WrongPassword);
        }

        Loaded += (_, _) => PasswordInput.Focus();

        // Auch bei Abbrechen die Felder leeren
        Closed += (_, _) =>
        {
            PasswordInput.Clear();
            RepeatInput.Clear();
        };
    }

    /// <summary>Nur Export: true = mit Passwörtern (verschlüsselt), false = ohne Passwörter.</summary>
    public bool IncludePasswords => !_isExport || WithPasswordsOption.IsChecked == true;

    /// <summary>Das Master-Passwort als UTF-8-Bytes (null beim Export ohne Passwörter).</summary>
    public byte[]? EnteredPassword { get; private set; }

    private void ExportKind_Changed(object sender, RoutedEventArgs e)
    {
        // Wird schon beim Aufbau des Fensters aufgerufen, dann gibt es die Felder evtl. noch nicht
        if (PasswordPanel is null)
        {
            return;
        }

        PasswordPanel.Visibility = IncludePasswords ? Visibility.Visible : Visibility.Collapsed;
        ErrorText.Visibility = Visibility.Collapsed;
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (!IncludePasswords)
        {
            DialogResult = true;
            return;
        }

        if (PasswordInput.Password.Length == 0)
        {
            ShowError(Strings.MasterPwDlg_Empty);
            PasswordInput.Focus();
            return;
        }

        if (_isExport)
        {
            if (PasswordInput.Password.Length < ConnectionExport.MinMasterPasswordLength)
            {
                ShowError(string.Format(System.Globalization.CultureInfo.CurrentCulture, Strings.MasterPwDlg_TooShort, ConnectionExport.MinMasterPasswordLength));
                PasswordInput.Focus();
                return;
            }

            if (PasswordInput.Password != RepeatInput.Password)
            {
                ShowError(Strings.MasterPwDlg_Mismatch);
                RepeatInput.Clear();
                RepeatInput.Focus();
                return;
            }
        }

        EnteredPassword = Encoding.UTF8.GetBytes(PasswordInput.Password);
        PasswordInput.Clear();
        RepeatInput.Clear();
        DialogResult = true;
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }
}

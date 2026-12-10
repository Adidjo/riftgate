using System.Text;
using System.Windows;
using System.Windows.Automation;
using Wpf.Ui.Controls;

namespace Riftgate.Views;

/// <summary>
/// Fragt einmalig nach einem Passwort, z. B. für eine SSH-Verbindung ohne gespeichertes Passwort.
/// </summary>
/// <remarks>
/// Die PasswordBox liefert das Passwort nur als String (lässt sich in .NET nicht löschen). Er wird
/// sofort in UTF-8-Bytes umgewandelt und die PasswordBox geleert; der Aufrufer überschreibt die
/// Bytes nach dem Anmelden mit Nullen. Gespeichert wird hier nichts.
/// </remarks>
public partial class PasswordDialog : FluentWindow
{
    public PasswordDialog(string title, string label)
    {
        InitializeComponent();

        Title = title;
        DialogTitleBar.Title = title;
        PromptLabel.Content = label;
        AutomationProperties.SetName(PasswordInput, label);

        // Auch bei Abbrechen oder Schliessen das Eingabefeld leeren
        Closed += (_, _) => PasswordInput.Clear();
    }

    /// <summary>Das eingegebene Passwort als UTF-8-Bytes (nach "Verbinden"), sonst null.</summary>
    public byte[]? EnteredPassword { get; private set; }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        EnteredPassword = Encoding.UTF8.GetBytes(PasswordInput.Password);
        PasswordInput.Clear();
        DialogResult = true;
    }
}

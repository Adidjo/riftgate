using System.Windows;
using System.Windows.Automation;
using Wpf.Ui.Controls;

namespace Riftgate.Views;

/// <summary>
/// Kleiner Dialog, der nach einem Namen fragt (neuer Ordner, Umbenennen).
/// </summary>
public partial class NameDialog : FluentWindow
{
    public NameDialog(string title, string label, string initialValue)
    {
        InitializeComponent();

        Title = title;
        DialogTitleBar.Title = title;
        PromptLabel.Content = label;
        NameBox.Text = initialValue;
        AutomationProperties.SetName(NameBox, label);

        // Vorhandenen Text markieren, damit man direkt drüberschreiben kann
        Loaded += (_, _) => NameBox.SelectAll();
    }

    /// <summary>Der eingegebene Name (ohne Leerzeichen am Anfang und Ende).</summary>
    public string EnteredName => NameBox.Text.Trim();

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (EnteredName.Length == 0)
        {
            ErrorText.Visibility = Visibility.Visible;
            NameBox.Focus();
            return;
        }

        DialogResult = true;
    }
}

using System.Windows;
using Wpf.Ui.Controls;

namespace Riftgate.Views;

/// <summary>
/// Hinweis- oder Bestätigungsdialog im App-Design (statt der grauen Windows-MessageBox).
/// </summary>
public partial class MessageDialog : FluentWindow
{
    /// <param name="title">Titel des Fensters.</param>
    /// <param name="message">Text des Hinweises.</param>
    /// <param name="confirmText">Beschriftung des Hauptknopfs, z. B. "Löschen" oder "OK".</param>
    /// <param name="showCancel">False für einen reinen Hinweis mit nur einem Knopf.</param>
    public MessageDialog(string title, string message, string confirmText, bool showCancel)
    {
        InitializeComponent();

        Title = title;
        DialogTitleBar.Title = title;
        MessageText.Text = message;
        ConfirmButton.Content = confirmText;

        if (!showCancel)
        {
            CancelButton.Visibility = Visibility.Collapsed;
        }

        // Bei Löschen-Rückfragen bekommt "Abbrechen" den Fokus, damit Enter nicht versehentlich löscht
        Loaded += (_, _) => (showCancel ? CancelButton : ConfirmButton).Focus();
    }

    private void Confirm_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}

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
    /// <param name="cancelIsDefault">True bei riskanten Entscheidungen: "Abbrechen" ist vorausgewählt.</param>
    public MessageDialog(string title, string message, string confirmText, bool showCancel, bool cancelIsDefault = false)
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

        if (showCancel && cancelIsDefault)
        {
            // Riskante Entscheidung: Enter soll abbrechen, bestätigen nur mit bewusstem Klick
            ConfirmButton.IsDefault = false;
            CancelButton.IsDefault = true;
            Loaded += (_, _) => CancelButton.Focus();
            return;
        }

        // Wunsch des Benutzers: Enter bestätigt direkt (z. B. Entf → Enter löscht), Esc bricht ab
        Loaded += (_, _) => ConfirmButton.Focus();
    }

    /// <summary>True, wenn der zweite Knopf (siehe <see cref="ShowSecondaryButton"/>) gewählt wurde.</summary>
    public bool ChoseSecondary { get; private set; }

    /// <summary>Zeigt einen zweiten Knopf neben dem Hauptknopf (für drei Möglichkeiten).</summary>
    public void ShowSecondaryButton(string text)
    {
        SecondaryButton.Content = text;
        SecondaryButton.Visibility = Visibility.Visible;
    }

    private void Confirm_Click(object sender, RoutedEventArgs e) => DialogResult = true;

    private void Secondary_Click(object sender, RoutedEventArgs e)
    {
        ChoseSecondary = true;
        DialogResult = true;
    }
}

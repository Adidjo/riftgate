using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Riftgate.ViewModels;
using Wpf.Ui.Controls;

namespace Riftgate.Views;

/// <summary>
/// Hauptfenster. Die Logik steckt im <see cref="MainViewModel"/>; hier steht nur,
/// was direkt mit WPF-Elementen zu tun hat (Spaltenbreite, Maus-Ereignisse, Fokus).
/// </summary>
public partial class MainWindow : FluentWindow
{
    /// <summary>Breite der eingeklappten Icon-Leiste.</summary>
    private const double CollapsedSidebarWidth = 56;

    private const double MinSidebarWidth = 220;
    private const double MaxSidebarWidth = 520;

    private readonly MainViewModel _viewModel;

    public MainWindow(MainViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        _viewModel.PropertyChanged += ViewModel_PropertyChanged;
        ApplySidebarWidth();
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.IsSidebarExpanded))
        {
            ApplySidebarWidth();
        }
    }

    /// <summary>
    /// Setzt die Breite der Seitenleisten-Spalte. Das geht nicht per Binding, weil der
    /// GridSplitter die Breite direkt verändert und eine Bindung dabei überschreiben würde.
    /// </summary>
    private void ApplySidebarWidth()
    {
        if (_viewModel.IsSidebarExpanded)
        {
            SidebarColumn.MinWidth = MinSidebarWidth;
            SidebarColumn.MaxWidth = MaxSidebarWidth;
            SidebarColumn.Width = new GridLength(_viewModel.SidebarWidth);
        }
        else
        {
            SidebarColumn.MinWidth = 0;
            SidebarColumn.Width = new GridLength(CollapsedSidebarWidth);
        }
    }

    /// <summary>Nach dem Ziehen am Splitter die neue Breite im ViewModel merken.</summary>
    private void SidebarSplitter_DragCompleted(object sender, DragCompletedEventArgs e)
    {
        _viewModel.SidebarWidth = SidebarColumn.ActualWidth;
    }

    /// <summary>Doppelklick auf eine Verbindung im Baum öffnet sie in einem Tab.</summary>
    private void ConnectionTree_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        // Das angeklickte Element liefert über seinen DataContext den Baumeintrag
        if (e.OriginalSource is FrameworkElement { DataContext: ConnectionItemViewModel connection })
        {
            _viewModel.OpenConnectionCommand.Execute(connection);
            e.Handled = true;
        }
    }

    /// <summary>Enter auf einer ausgewählten Verbindung öffnet sie (Bedienung per Tastatur).</summary>
    private void ConnectionTree_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && ConnectionTree.SelectedItem is ConnectionItemViewModel connection)
        {
            _viewModel.OpenConnectionCommand.Execute(connection);
            e.Handled = true;
        }
    }

    /// <summary>
    /// Rechtsklick wählt den angeklickten Eintrag aus, damit das Kontextmenü zum richtigen Eintrag gehört.
    /// Rechtsklick auf eine leere Fläche hebt die Auswahl auf (dann wird auf oberster Ebene angelegt).
    /// </summary>
    private void ConnectionTree_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        var item = FindAncestor<System.Windows.Controls.TreeViewItem>(e.OriginalSource as DependencyObject);
        if (item is not null)
        {
            item.IsSelected = true;
            item.Focus();
        }
        else
        {
            _viewModel.ClearSelection();
        }
    }

    /// <summary>Sucht vom angeklickten Element aus nach oben das nächste Element vom Typ T.</summary>
    private static T? FindAncestor<T>(DependencyObject? element) where T : DependencyObject
    {
        while (element is not null and not T)
        {
            // Text-Elemente (z. B. Run) sind keine Visuals und haben nur einen logischen Eltern-Knoten
            element = element is Visual or System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(element)
                : LogicalTreeHelper.GetParent(element);
        }

        return element as T;
    }

    /// <summary>Mittelklick auf einen Tab schliesst ihn.</summary>
    private void SessionTab_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Middle && sender is ListBoxItem { DataContext: SessionTabViewModel tab })
        {
            _viewModel.CloseTabCommand.Execute(tab);
            e.Handled = true;
        }
    }

    /// <summary>Lupe in der eingeklappten Leiste: Seitenleiste aufklappen und ins Suchfeld springen.</summary>
    private void CollapsedSearch_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.IsSidebarExpanded = true;

        // Fokus erst setzen, wenn das Suchfeld sichtbar und gelayoutet ist
        Dispatcher.BeginInvoke(() => SearchBox.Focus(), System.Windows.Threading.DispatcherPriority.Input);
    }
}

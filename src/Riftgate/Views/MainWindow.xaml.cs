using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Riftgate.Interop;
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

    /// <summary>
    /// Jeder Mausklick auf die WPF-Oberfläche (Seitenleiste, Tabs, Titelleiste ...) holt den
    /// Windows-Tastaturfokus zurück ins Hauptfenster.
    /// </summary>
    /// <remarks>
    /// Hintergrund: Die RDP-Sitzung ist ein eigenes Windows-Fenster im Hauptfenster. Hat sie einmal
    /// den Fokus, behält sie ihn, auch wenn man daneben in WPF klickt – und schickt die Windows-Taste
    /// weiter an den Server. Klicks in die Sitzung selbst landen gar nicht hier (sie gehen direkt an
    /// das RDP-Fenster), darum betrifft das nur Klicks ausserhalb der Sitzung.
    /// </remarks>
    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseDown(e);
        TakeKeyboardFromSession();
    }

    /// <summary>
    /// Klicks auf die Titelleiste sind für Windows "Fensterrahmen" (Non-Client-Bereich) und kommen
    /// nicht als WPF-Mausereignis an. Darum hier direkt die Windows-Nachrichten abfangen.
    /// </summary>
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)?.AddHook(WindowMessageHook);
    }

    private IntPtr WindowMessageHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg is NativeMethods.WM_NCLBUTTONDOWN or NativeMethods.WM_NCRBUTTONDOWN)
        {
            TakeKeyboardFromSession();
        }

        // Nachricht nie als erledigt markieren: Verschieben, Maximieren usw. sollen normal funktionieren
        return IntPtr.Zero;
    }

    /// <summary>
    /// Holt die Tastatur aus einer RDP-Sitzung zurück ins Hauptfenster, damit z. B. die
    /// Windows-Taste wieder auf diesem PC wirkt.
    /// </summary>
    private void TakeKeyboardFromSession()
    {
        // WPF merkt sich die Sitzung (WindowsFormsHost) als zuletzt fokussiertes Element und würde
        // ihr den Fokus sofort zurückgeben. Darum zuerst diese Erinnerung löschen.
        if (Keyboard.FocusedElement is HwndHost)
        {
            Keyboard.ClearFocus();
        }

        var windowHandle = new WindowInteropHelper(this).Handle;
        if (windowHandle != IntPtr.Zero && NativeMethods.GetFocus() != windowHandle)
        {
            NativeMethods.SetFocus(windowHandle);
        }
    }

    /// <summary>
    /// Ctrl+Tab / Ctrl+Shift+Tab aus einem SSH-Terminal: Das Terminal behält sonst alle Tasten,
    /// darum meldet es diese Kürzel selbst. Vor dem Wechsel die Tastatur ins Hauptfenster zurückholen.
    /// </summary>
    internal void SwitchTabFromSession(bool forward)
    {
        TakeKeyboardFromSession();
        if (forward)
        {
            _viewModel.NextTabCommand.Execute(null);
        }
        else
        {
            _viewModel.PreviousTabCommand.Execute(null);
        }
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

    // ===== Drag & Drop im Verbindungsbaum =====
    // Die Regeln (was wohin darf) stehen im MainViewModel (CanMove/Move), hier nur die Maus-Ereignisse.

    /// <summary>Datenformat, unter dem der gezogene Baumeintrag mitgegeben wird.</summary>
    private const string TreeItemDataFormat = "Riftgate.TreeItem";

    /// <summary>So lange über einem zugeklappten Ordner schweben, bis er beim Ziehen aufklappt.</summary>
    private static readonly TimeSpan ExpandOnHoverDelay = TimeSpan.FromMilliseconds(700);

    /// <summary>Wo die linke Maustaste gedrückt wurde und auf welchem Eintrag (null = kein Eintrag).</summary>
    private Point _dragStartPoint;
    private TreeItemViewModel? _dragCandidate;

    /// <summary>Der gerade hervorgehobene Zielordner und seit wann die Maus darüber schwebt.</summary>
    private FolderItemViewModel? _dropHighlight;
    private DateTime _dropHighlightSince;

    /// <summary>Merkt sich Startpunkt und Eintrag, falls daraus ein Ziehen wird.</summary>
    private void ConnectionTree_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragStartPoint = e.GetPosition(ConnectionTree);
        var item = FindAncestor<System.Windows.Controls.TreeViewItem>(e.OriginalSource as DependencyObject);
        _dragCandidate = item?.DataContext as TreeItemViewModel;
    }

    /// <summary>Startet das Ziehen, sobald die Maus mit gedrückter Taste ein Stück bewegt wurde.</summary>
    private void ConnectionTree_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (_dragCandidate is null || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        // Erst ab einer kleinen Mindeststrecke ziehen, damit normale Klicks nicht als Ziehen gelten
        var delta = e.GetPosition(ConnectionTree) - _dragStartPoint;
        if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        var item = _dragCandidate;
        _dragCandidate = null;

        // DoDragDrop kehrt erst zurück, wenn losgelassen oder mit Esc abgebrochen wurde
        DragDrop.DoDragDrop(ConnectionTree, new DataObject(TreeItemDataFormat, item), DragDropEffects.Move);
        SetDropHighlight(null);
    }

    /// <summary>Während des Ziehens: Ziel bestimmen, hervorheben und anzeigen, ob Ablegen erlaubt ist.</summary>
    private void ConnectionTree_DragOver(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (e.Data.GetData(TreeItemDataFormat) is not TreeItemViewModel item)
        {
            e.Effects = DragDropEffects.None;
            return;
        }

        var target = GetDropTarget(e.OriginalSource as DependencyObject);
        var allowed = _viewModel.CanMove(item, target);
        e.Effects = allowed ? DragDropEffects.Move : DragDropEffects.None;
        SetDropHighlight(allowed ? target : null);

        // Zugeklappten Zielordner nach kurzem Schweben aufklappen, damit man auch in Unterordner ziehen kann
        if (target is { IsExpanded: false } && target == _dropHighlight &&
            DateTime.Now - _dropHighlightSince >= ExpandOnHoverDelay)
        {
            target.IsExpanded = true;
        }
    }

    /// <summary>Maus verlässt den Baum: Hervorhebung entfernen.</summary>
    private void ConnectionTree_DragLeave(object sender, DragEventArgs e) => SetDropHighlight(null);

    /// <summary>Loslassen: Eintrag ins Ziel verschieben (das ViewModel prüft die Regeln nochmals).</summary>
    private void ConnectionTree_Drop(object sender, DragEventArgs e)
    {
        e.Handled = true;
        SetDropHighlight(null);
        if (e.Data.GetData(TreeItemDataFormat) is TreeItemViewModel item)
        {
            _viewModel.Move(item, GetDropTarget(e.OriginalSource as DependencyObject));
        }
    }

    /// <summary>
    /// Zielordner unter der Maus: ein Ordner selbst, bei einer Verbindung deren Ordner,
    /// auf einer leeren Fläche null (= oberste Ebene).
    /// </summary>
    private static FolderItemViewModel? GetDropTarget(DependencyObject? element) =>
        FindAncestor<System.Windows.Controls.TreeViewItem>(element)?.DataContext switch
        {
            FolderItemViewModel folder => folder,
            ConnectionItemViewModel connection => connection.Parent,
            _ => null,
        };

    /// <summary>Hebt genau einen Ordner als Ablageziel hervor (oder keinen).</summary>
    private void SetDropHighlight(FolderItemViewModel? folder)
    {
        if (folder == _dropHighlight)
        {
            return;
        }

        _dropHighlight?.IsDropTarget = false;
        _dropHighlight = folder;
        _dropHighlightSince = DateTime.Now;
        folder?.IsDropTarget = true;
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
    private void CollapsedSearch_Click(object sender, RoutedEventArgs e) => FocusSearch();

    /// <summary>Ctrl+F: ins Suchfeld springen.</summary>
    private void Find_Executed(object sender, ExecutedRoutedEventArgs e) => FocusSearch();

    /// <summary>Seitenleiste aufklappen (falls nötig) und den Text im Suchfeld markieren.</summary>
    private void FocusSearch()
    {
        _viewModel.IsSidebarExpanded = true;

        // Fokus erst setzen, wenn das Suchfeld sichtbar und gelayoutet ist
        Dispatcher.BeginInvoke(
            () =>
            {
                TakeKeyboardFromSession();
                SearchBox.Focus();
                SearchBox.SelectAll();
            },
            System.Windows.Threading.DispatcherPriority.Input);
    }

    /// <summary>
    /// Tasten im Suchfeld: Esc leert die Suche, Enter öffnet den ersten Treffer,
    /// Pfeil runter springt in den Baum.
    /// </summary>
    private void SearchBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                _viewModel.SearchText = string.Empty;
                e.Handled = true;
                break;

            case Key.Enter:
                _viewModel.OpenFirstSearchResult();
                e.Handled = true;
                break;

            case Key.Down:
                if (_viewModel.IsSearching)
                {
                    FocusSearchResults();
                }
                else
                {
                    FocusTree();
                }

                e.Handled = true;
                break;
        }
    }

    /// <summary>Setzt den Fokus auf den ersten Treffer der Suche.</summary>
    private void FocusSearchResults()
    {
        if (SearchResultList.Items.Count == 0)
        {
            return;
        }

        SearchResultList.SelectedIndex = 0;
        Dispatcher.BeginInvoke(
            () => (SearchResultList.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem)?.Focus(),
            System.Windows.Threading.DispatcherPriority.Input);
    }

    /// <summary>Doppelklick auf einen Treffer öffnet die Verbindung.</summary>
    private void SearchResultList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is FrameworkElement { DataContext: ConnectionItemViewModel connection })
        {
            _viewModel.OpenConnectionCommand.Execute(connection);
            e.Handled = true;
        }
    }

    /// <summary>Enter auf einem Treffer öffnet ihn, Esc beendet die Suche (Bedienung per Tastatur).</summary>
    private void SearchResultList_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && SearchResultList.SelectedItem is ConnectionItemViewModel connection)
        {
            _viewModel.OpenConnectionCommand.Execute(connection);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            _viewModel.SearchText = string.Empty;
            SearchBox.Focus();
            e.Handled = true;
        }
    }

    /// <summary>Setzt den Fokus in den Baum: auf den ausgewählten oder den ersten Eintrag.</summary>
    private void FocusTree()
    {
        var target = _viewModel.SelectedItem ?? _viewModel.RootItems.FirstOrDefault();
        if (target is null)
        {
            return;
        }

        target.IsSelected = true;
        Dispatcher.BeginInvoke(
            () =>
            {
                // Der Container (TreeViewItem) existiert erst nach dem Layout
                if (FindContainer(ConnectionTree, target) is { } container)
                {
                    container.Focus();
                }
            },
            System.Windows.Threading.DispatcherPriority.Input);
    }

    /// <summary>Sucht das TreeViewItem zu einem Eintrag (rekursiv durch aufgeklappte Ordner).</summary>
    private static System.Windows.Controls.TreeViewItem? FindContainer(ItemsControl parent, object item)
    {
        if (parent.ItemContainerGenerator.ContainerFromItem(item) is System.Windows.Controls.TreeViewItem direct)
        {
            return direct;
        }

        foreach (var child in parent.Items)
        {
            if (parent.ItemContainerGenerator.ContainerFromItem(child) is System.Windows.Controls.TreeViewItem { IsExpanded: true } childContainer &&
                FindContainer(childContainer, item) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}

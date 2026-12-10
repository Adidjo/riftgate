using System.Windows.Input;
using Microsoft.Web.WebView2.Wpf;

namespace Riftgate.Ssh;

/// <summary>
/// WebView2 für das Terminal: Alle Tasten gehen an das Terminal, nicht an die Kürzel von Riftgate.
/// </summary>
/// <remarks>
/// WebView2 meldet Tastenkombinationen mit Ctrl/Alt und Funktionstasten zuerst an WPF. Dort würden
/// die Kürzel des Hauptfensters greifen (Ctrl+W schliesst den Tab, Ctrl+B klappt die Seitenleiste ein …)
/// und die Taste käme nie in der Shell an. In der Shell sind das aber wichtige Tasten (Wort löschen,
/// Cursor bewegen, tmux …). Darum hier die Weitergabe an WPF abschalten – wie bei RDP gehen alle
/// Tasten an den Server, solange das Terminal den Fokus hat. Ctrl+Tab für den Tab-Wechsel meldet die
/// Terminal-Seite selbst (siehe terminal.js).
/// </remarks>
public sealed class TerminalWebView : WebView2
{
    /// <summary>Bewusst leer: kein KeyDown an WPF, die Taste geht unverändert an das Terminal.</summary>
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
    }

    /// <summary>Bewusst leer, siehe <see cref="OnPreviewKeyDown"/>.</summary>
    protected override void OnPreviewKeyUp(KeyEventArgs e)
    {
    }
}

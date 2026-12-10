using System.Runtime.InteropServices;

namespace Riftgate.Interop;

/// <summary>
/// Aufrufe der Windows-API (user32.dll), die WPF nicht direkt anbietet.
/// </summary>
internal static class NativeMethods
{
    /// <summary>Linke Maustaste im Fensterrahmen/Titelleiste gedrückt.</summary>
    internal const int WM_NCLBUTTONDOWN = 0x00A1;

    /// <summary>Rechte Maustaste im Fensterrahmen/Titelleiste gedrückt.</summary>
    internal const int WM_NCRBUTTONDOWN = 0x00A4;

    /// <summary>Fenster, das in diesem Thread gerade die Tastatureingaben bekommt.</summary>
    [DllImport("user32.dll")]
    internal static extern IntPtr GetFocus();

    /// <summary>Gibt einem Fenster dieses Threads die Tastatureingaben.</summary>
    [DllImport("user32.dll")]
    internal static extern IntPtr SetFocus(IntPtr hWnd);
}

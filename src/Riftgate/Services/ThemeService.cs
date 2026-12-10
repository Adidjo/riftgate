using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace Riftgate.Services;

/// <summary>Design der App. Im JSON als Text gespeichert ("Dark", "Light", "System").</summary>
[JsonConverter(typeof(JsonStringEnumConverter<AppTheme>))]
public enum AppTheme
{
    /// <summary>Dunkel (Standard).</summary>
    Dark,

    /// <summary>Hell.</summary>
    Light,

    /// <summary>Wie in Windows eingestellt (Einstellungen → Personalisierung → Farben).</summary>
    System,
}

/// <summary>
/// Schaltet zwischen hellem und dunklem Design um, ohne Neustart.
/// </summary>
/// <remarks>
/// Funktionsweise: In App.xaml steht eine Farbdatei (Themes/Colors.Dark.xaml). Hier wird sie
/// gegen Colors.Light.xaml ausgetauscht (oder umgekehrt). Weil die Oberfläche alle Farben per
/// DynamicResource holt, übernimmt sie die neuen Farben sofort. WPF-UI (Textfelder, Knöpfe,
/// Titelleiste) wird über den ApplicationThemeManager mit umgeschaltet.
/// </remarks>
public static class ThemeService
{
    private const string ColorsPathPart = "Themes/Colors.";

    /// <summary>
    /// Ein Design wurde angewendet. Für Anzeigen, die Farben nicht per DynamicResource beziehen
    /// können (z. B. das SSH-Terminal in WebView2).
    /// </summary>
    public static event EventHandler? Applied;

    /// <summary>
    /// Welches Design tatsächlich gilt: bei <see cref="AppTheme.System"/> das von Windows.
    /// </summary>
    public static AppTheme Resolve(AppTheme theme) =>
        theme != AppTheme.System ? theme : IsWindowsLight() ? AppTheme.Light : AppTheme.Dark;

    /// <summary>Wendet ein Design auf die ganze App an.</summary>
    public static void Apply(AppTheme theme)
    {
        var effective = Resolve(theme);
        var resources = Application.Current.Resources.MergedDictionaries;

        // Farbdatei austauschen (gleiche Position, damit die Stile danach weiter darauf zugreifen)
        var index = -1;
        for (var i = 0; i < resources.Count; i++)
        {
            if (resources[i].Source?.OriginalString.Contains(ColorsPathPart, StringComparison.Ordinal) == true)
            {
                index = i;
                break;
            }
        }

        var colors = new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/Riftgate;component/{ColorsPathPart}{effective}.xaml"),
        };
        if (index >= 0)
        {
            resources[index] = colors;
        }
        else
        {
            resources.Add(colors);
        }

        // WPF-UI-Steuerelemente und Akzentfarbe nachziehen
        var wpfUiTheme = effective == AppTheme.Light ? ApplicationTheme.Light : ApplicationTheme.Dark;
        ApplicationThemeManager.Apply(wpfUiTheme, WindowBackdropType.None, updateAccent: false);
        ApplicationAccentColorManager.Apply((Color)colors["AccentColor"], wpfUiTheme);

        Log.Info($"Design: {theme} (wirksam: {effective})");
        Applied?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>Liest aus der Registry, ob Windows für Apps das helle Design verwendet.</summary>
    private static bool IsWindowsLight()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int value && value == 1;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}

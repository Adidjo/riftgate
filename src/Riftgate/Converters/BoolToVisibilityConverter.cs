using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Riftgate.Converters;

/// <summary>
/// Wandelt true/false in Visible/Collapsed um. Mit <see cref="Invert"/> = true umgekehrt.
/// Beispiel: Startseite sichtbar, solange KEIN Tab offen ist.
/// </summary>
public sealed class BoolToVisibilityConverter : IValueConverter
{
    /// <summary>Kehrt die Logik um (true → Collapsed).</summary>
    public bool Invert { get; set; }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var flag = value is true;
        return flag ^ Invert ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        (value is Visibility.Visible) ^ Invert;
}

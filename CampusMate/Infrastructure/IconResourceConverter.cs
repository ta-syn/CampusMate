using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace CampusMate.Infrastructure;

/// <summary>
/// Resolves an icon resource key (e.g., "IconDashboard") into an Avalonia <see cref="StreamGeometry"/>.
/// </summary>
public sealed class IconResourceConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string key || string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        if (Application.Current is not null &&
            Application.Current.TryGetResource(key, Application.Current.ActualThemeVariant, out var resource) &&
            resource is StreamGeometry geometry)
        {
            return geometry;
        }

        return null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

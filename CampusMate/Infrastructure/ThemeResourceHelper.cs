using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace CampusMate.Infrastructure;

/// <summary>
/// Resolves themed brushes from the active ResourceDictionary and manages clean visual-tree
/// invalidation subscriptions across both Light/Dark polarity switches and 10-palette swaps.
/// </summary>
public static class ThemeResourceHelper
{
    public static IBrush ResolveBrush(Control control, string key, IBrush fallback)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        if (control.TryFindResource(key, control.ActualThemeVariant, out var resource) &&
            resource is IBrush brush)
        {
            return brush;
        }

        if (Application.Current is { } app &&
            app.TryFindResource(key, app.ActualThemeVariant, out var appResource) &&
            appResource is IBrush appBrush)
        {
            return appBrush;
        }

        return fallback;
    }

    public static Color ResolveColor(Control control, string brushKey, Color fallback)
    {
        var brush = ResolveBrush(control, brushKey, new SolidColorBrush(fallback));
        return brush is ISolidColorBrush solid ? solid.Color : fallback;
    }

    public static IDisposable AttachThemeRefresh(Control control, Action onThemeUpdated)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(onThemeUpdated);

        void OnVariantChanged(object? sender, EventArgs e) => onThemeUpdated();
        void OnResourcesChanged(object? sender, ResourcesChangedEventArgs e) => onThemeUpdated();

        control.ActualThemeVariantChanged += OnVariantChanged;
        var app = Application.Current;
        if (app is not null)
        {
            app.ResourcesChanged += OnResourcesChanged;
        }

        return new ThemeRefreshSubscription(control, app, OnVariantChanged, OnResourcesChanged);
    }

    private sealed class ThemeRefreshSubscription(
        Control control,
        Application? app,
        EventHandler onVariantChanged,
        EventHandler<ResourcesChangedEventArgs> onResourcesChanged) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            control.ActualThemeVariantChanged -= onVariantChanged;
            if (app is not null)
            {
                app.ResourcesChanged -= onResourcesChanged;
            }
        }
    }
}

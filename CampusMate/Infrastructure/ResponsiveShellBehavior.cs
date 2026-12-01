using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using CampusMate.ViewModels;

namespace CampusMate.Infrastructure;

/// <summary>
/// Attached behavior connecting the top-level Window resize/keyboard events cleanly to MainViewModel
/// for responsive auto-compact sidebar sizing and Command Palette keyboard navigation (Up/Down/Enter/Esc).
/// </summary>
public static class ResponsiveShellBehavior
{
    public static readonly AttachedProperty<bool> EnableShellIntegrationProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("EnableShellIntegration", typeof(ResponsiveShellBehavior));

    static ResponsiveShellBehavior()
    {
        EnableShellIntegrationProperty.Changed.AddClassHandler<Control>(OnEnableChanged);
    }

    public static bool GetEnableShellIntegration(Control element) =>
        element.GetValue(EnableShellIntegrationProperty);

    public static void SetEnableShellIntegration(Control element, bool value) =>
        element.SetValue(EnableShellIntegrationProperty, value);

    private static void OnEnableChanged(Control control, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.NewValue is not true)
        {
            return;
        }

        control.AttachedToVisualTree += OnAttachedToVisualTree;
        control.DetachedFromVisualTree += OnDetachedFromVisualTree;
    }

    private static void OnAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is not Control control)
        {
            return;
        }

        var window = control.FindAncestorOfType<Window>();
        if (window is null)
        {
            return;
        }

        window.SizeChanged += OnWindowSizeChanged;
        window.AddHandler(InputElement.KeyDownEvent, OnWindowKeyDownTunnel, RoutingStrategies.Tunnel);

        if (window.DataContext is MainViewModel vm)
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                vm.UpdateViewportWidth(window.ClientSize.Width);
                SyncSidebarColumnWidth(window, vm);
            });
            vm.PropertyChanged -= OnViewModelPropertyChanged;
            vm.PropertyChanged += OnViewModelPropertyChanged;

            void OnViewModelPropertyChanged(object? _, PropertyChangedEventArgs propArgs)
            {
                if (propArgs.PropertyName == nameof(MainViewModel.SidebarWidth) ||
                    propArgs.PropertyName == nameof(MainViewModel.EffectiveSidebarCollapsed))
                {
                    Avalonia.Threading.Dispatcher.UIThread.Post(() => SyncSidebarColumnWidth(window, vm));
                }
            }
        }
    }

    private static void OnDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is not Control control)
        {
            return;
        }

        if (e.RootVisual is Window window)
        {
            window.SizeChanged -= OnWindowSizeChanged;
            window.RemoveHandler(InputElement.KeyDownEvent, OnWindowKeyDownTunnel);
        }
    }

    private static void OnWindowSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (sender is Window window && window.DataContext is MainViewModel vm)
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                vm.UpdateViewportWidth(e.NewSize.Width);
                SyncSidebarColumnWidth(window, vm);
            });
        }
    }

    private static void OnWindowKeyDownTunnel(object? sender, KeyEventArgs e)
    {
        if (sender is not Window window || window.DataContext is not MainViewModel vm)
        {
            return;
        }

        if (!vm.ShowGlobalSearchOverlay)
        {
            if (e.Key == Key.Escape && vm.IsNotificationInboxOpen)
            {
                vm.IsNotificationInboxOpen = false;
                e.Handled = true;
            }

            return;
        }

        switch (e.Key)
        {
            case Key.Down:
                vm.MoveGlobalSearchSelection(1);
                e.Handled = true;
                break;
            case Key.Up:
                vm.MoveGlobalSearchSelection(-1);
                e.Handled = true;
                break;
            case Key.Enter:
                if (vm.ExecuteSelectedGlobalSearchResult())
                {
                    e.Handled = true;
                }
                break;
        }
    }

    private static void SyncSidebarColumnWidth(Window window, MainViewModel vm)
    {
        // Locate the root 2-column authenticated shell grid and update its sidebar column width.
        foreach (var grid in window.GetVisualDescendants())
        {
            if (grid is Grid g && g.ColumnDefinitions.Count == 2 && g.Parent is Grid parent && parent.Children.Count >= 2)
            {
                if (g.IsVisible && g.ColumnDefinitions[1].Width.IsStar)
                {
                    g.ColumnDefinitions[0].Width = new GridLength(vm.SidebarWidth);
                    return;
                }
            }
        }
    }
}

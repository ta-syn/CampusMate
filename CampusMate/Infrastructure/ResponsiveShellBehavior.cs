using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using CampusMate.ViewModels;

namespace CampusMate.Infrastructure;

/// <summary>
/// Attached behavior connecting the top-level Window resize, DataContext changes, and keyboard events
/// cleanly to MainViewModel for responsive sidebar sizing and Command Palette navigation.
/// </summary>
public static class ResponsiveShellBehavior
{
    public static readonly AttachedProperty<bool> EnableShellIntegrationProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("EnableShellIntegration", typeof(ResponsiveShellBehavior));

    private static readonly ConditionalWeakTable<Control, ShellSubscription> Subscriptions = new();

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
        control.AttachedToVisualTree -= OnAttachedToVisualTree;
        control.DetachedFromVisualTree -= OnDetachedFromVisualTree;

        if (args.NewValue is true)
        {
            control.AttachedToVisualTree += OnAttachedToVisualTree;
            control.DetachedFromVisualTree += OnDetachedFromVisualTree;
            if (control.IsAttachedToVisualTree())
            {
                AttachControl(control);
            }
        }
        else if (Subscriptions.TryGetValue(control, out var existing))
        {
            existing.Detach();
            Subscriptions.Remove(control);
        }
    }

    private static void OnAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is Control control)
        {
            AttachControl(control);
        }
    }

    private static void AttachControl(Control control)
    {
        var window = control.FindAncestorOfType<Window>();
        if (window is null)
        {
            return;
        }

        if (Subscriptions.TryGetValue(control, out var existing))
        {
            existing.Detach();
            Subscriptions.Remove(control);
        }

        var subscription = new ShellSubscription(window);
        Subscriptions.Add(control, subscription);
        subscription.Attach();
    }

    private static void OnDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is Control control && Subscriptions.TryGetValue(control, out var existing))
        {
            existing.Detach();
            Subscriptions.Remove(control);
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

    private static void SyncSidebarColumnWidth(Window window, MainViewModel? vm)
    {
        if (vm is null)
        {
            return;
        }

        var namedGrid = window.FindControl<Grid>("AuthenticatedShellGrid");
        if (namedGrid is not null && namedGrid.ColumnDefinitions.Count >= 2)
        {
            namedGrid.ColumnDefinitions[0].Width = new GridLength(vm.SidebarWidth);
            return;
        }

        // Fallback if behavior is attached inside a synthetic host window without the named grid.
        foreach (var visual in window.GetVisualDescendants())
        {
            if (visual is Grid g &&
                g.ColumnDefinitions.Count == 2 &&
                g.ColumnDefinitions[1].Width.IsStar &&
                g.Parent is Grid parent &&
                parent.Children.Count >= 2)
            {
                g.ColumnDefinitions[0].Width = new GridLength(vm.SidebarWidth);
                return;
            }
        }
    }

    private sealed class ShellSubscription
    {
        private readonly Window _window;
        private MainViewModel? _viewModel;
        private bool _detached;

        public ShellSubscription(Window window)
        {
            _window = window;
        }

        public void Attach()
        {
            _detached = false;
            _window.SizeChanged += OnWindowSizeChanged;
            _window.DataContextChanged += OnWindowDataContextChanged;
            _window.AddHandler(InputElement.KeyDownEvent, OnWindowKeyDownTunnel, RoutingStrategies.Tunnel);
            BindViewModel(_window.DataContext as MainViewModel);
        }

        public void Detach()
        {
            _detached = true;
            _window.SizeChanged -= OnWindowSizeChanged;
            _window.DataContextChanged -= OnWindowDataContextChanged;
            _window.RemoveHandler(InputElement.KeyDownEvent, OnWindowKeyDownTunnel);
            BindViewModel(null);
        }

        private void OnWindowDataContextChanged(object? sender, EventArgs e) =>
            BindViewModel(_detached ? null : _window.DataContext as MainViewModel);

        private void OnWindowSizeChanged(object? sender, SizeChangedEventArgs e)
        {
            if (_detached || _viewModel is not { } capturedVm)
            {
                return;
            }

            var width = e.NewSize.Width;
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                if (_detached || !ReferenceEquals(_viewModel, capturedVm))
                {
                    return;
                }

                capturedVm.UpdateViewportWidth(width);
                SyncSidebarColumnWidth(_window, capturedVm);
            });
        }

        private void BindViewModel(MainViewModel? nextVm)
        {
            if (ReferenceEquals(_viewModel, nextVm))
            {
                return;
            }

            if (_viewModel is not null)
            {
                _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            }

            _viewModel = nextVm;
            if (_viewModel is { } capturedVm && !_detached)
            {
                capturedVm.PropertyChanged += OnViewModelPropertyChanged;
                var width = _window.ClientSize.Width > 0 ? _window.ClientSize.Width : _window.Width;
                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                {
                    if (_detached || !ReferenceEquals(_viewModel, capturedVm))
                    {
                        return;
                    }

                    capturedVm.UpdateViewportWidth(width);
                    SyncSidebarColumnWidth(_window, capturedVm);
                });
            }
        }

        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs propArgs)
        {
            if (_detached || _viewModel is not { } capturedVm)
            {
                return;
            }

            if (propArgs.PropertyName == nameof(MainViewModel.SidebarWidth) ||
                propArgs.PropertyName == nameof(MainViewModel.EffectiveSidebarCollapsed) ||
                propArgs.PropertyName == nameof(MainViewModel.IsAuthenticated))
            {
                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                {
                    if (_detached || !ReferenceEquals(_viewModel, capturedVm))
                    {
                        return;
                    }

                    SyncSidebarColumnWidth(_window, capturedVm);
                });
            }
        }
    }
}

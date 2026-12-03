using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using CampusMate.ViewModels;

namespace CampusMate.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        TextOptions.SetTextRenderingMode(this, TextRenderingMode.SubpixelAntialias);
        TextOptions.SetBaselinePixelAlignment(this, BaselinePixelAlignment.Aligned);
        KeyDown += OnWindowKeyDown;
    }

    private void OnSearchBackdropPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is MainViewModel vm && vm.ShowGlobalSearchOverlay)
        {
            vm.CloseGlobalSearchCommand.Execute(null);
        }
    }

    private void OnInboxBackdropPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is MainViewModel vm && vm.ShowNotificationInbox)
        {
            vm.CloseNotificationInboxCommand.Execute(null);
        }
    }

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (HandleShortcut(e.Key, e.KeyModifiers))
        {
            e.Handled = true;
        }
    }

    /// <summary>
    /// Handles window-level keyboard shortcuts (Cmd+K / Ctrl+K for Global Search, Esc to dismiss overlay).
    /// </summary>
    public bool HandleShortcut(Key key, KeyModifiers modifiers)
    {
        if (DataContext is not MainViewModel vm)
        {
            return false;
        }

        if (key == Key.Escape && vm.ShowGlobalSearchOverlay)
        {
            vm.CloseGlobalSearchCommand.Execute(null);
            return true;
        }

        if (key == Key.Escape && vm.ShowNotificationInbox)
        {
            vm.CloseNotificationInboxCommand.Execute(null);
            return true;
        }

        var isSearchShortcut = key == Key.K &&
            (modifiers.HasFlag(KeyModifiers.Meta) || modifiers.HasFlag(KeyModifiers.Control));

        if (isSearchShortcut && vm.IsAuthenticated)
        {
            ShellHeader.FocusGlobalSearch();
            if (vm.HasGlobalSearchText && !vm.IsGlobalSearchOpen)
            {
                vm.ReopenGlobalSearchCommand.Execute(null);
            }

            return true;
        }

        return false;
    }
}

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;

namespace CampusMate.Views;

public partial class MainWindow : Window
{
    private enum AppliedWindowSurfaceMode
    {
        Uninitialized,
        Solid,
        StudioGlass,
        OsClear,
        OsAcrylic,
        FullScreenFallback
    }

    private IThemeService? _themeService;
    private AppliedWindowSurfaceMode _appliedSurfaceMode = AppliedWindowSurfaceMode.Uninitialized;
    private (PixelPoint Position, double Width, double Height, WindowState WindowState)? _preFillBounds;
    private bool _updatingFillBounds;

    public bool IsDesktopScreenFilled { get; private set; }

    public event Action<bool>? DesktopScreenFillChanged;

    public MainWindow()
    {
        InitializeComponent();
        TextOptions.SetTextRenderingMode(this, TextRenderingMode.SubpixelAntialias);
        TextOptions.SetBaselinePixelAlignment(this, BaselinePixelAlignment.Aligned);
        KeyDown += OnWindowKeyDown;
        PropertyChanged += OnWindowPropertyChanged;
    }

    /// <summary>
    /// Attaches the runtime <see cref="IThemeService"/> so the Glass backdrop renderer and native OS window
    /// transparency hints synchronize smoothly across Solid, Studio Glass, and OS Desktop Acrylic modes.
    /// </summary>
    public void AttachThemeService(IThemeService themeService)
    {
        ArgumentNullException.ThrowIfNull(themeService);

        if (_themeService is not null)
        {
            _themeService.GlassThemeChanged -= OnGlassThemeChanged;
        }

        _themeService = themeService;
        _themeService.GlassThemeChanged += OnGlassThemeChanged;
        _appliedSurfaceMode = AppliedWindowSurfaceMode.Uninitialized;

        WindowGlassBackdrop.AttachThemeService(themeService);
        ApplyWindowSurfaceMode(themeService.CurrentGlassSettings);
    }

    /// <summary>
    /// Toggles filling the desktop working area cleanly without entering a macOS Fullscreen Space,
    /// restoring exact pre-fill bounds on the second click.
    /// </summary>
    public void ToggleFillDesktopWorkspace()
    {
        if (IsDesktopScreenFilled)
        {
            RestoreDesktopWorkspace();
        }
        else
        {
            FillDesktopWorkspace();
        }
    }

    /// <summary>
    /// Resizes the window cleanly to fill the current display's desktop working area without entering a macOS
    /// Fullscreen Space, preserving live desktop wallpaper visibility behind Glass surfaces.
    /// </summary>
    public void FillDesktopWorkspace()
    {
        if (!IsDesktopScreenFilled)
        {
            _preFillBounds = (Position, Width, Height, WindowState);
        }

        var screen = Screens.ScreenFromVisual(this) ?? Screens.Primary;
        _updatingFillBounds = true;
        try
        {
            if (screen is null)
            {
                WindowState = WindowState.Maximized;
            }
            else
            {
                var scaling = screen.Scaling > 0 ? screen.Scaling : 1.0;
                var area = screen.WorkingArea;
                WindowState = WindowState.Normal;
                Position = area.Position;
                Width = Math.Max(MinWidth, area.Width / scaling);
                Height = Math.Max(MinHeight, area.Height / scaling);
            }

            SetDesktopScreenFilled(true);
            InvalidateVisual();
        }
        finally
        {
            _updatingFillBounds = false;
        }
    }

    /// <summary>
    /// Restores the window size and position captured immediately before <see cref="FillDesktopWorkspace"/>.
    /// </summary>
    public void RestoreDesktopWorkspace()
    {
        _updatingFillBounds = true;
        try
        {
            if (_preFillBounds is { } saved)
            {
                WindowState = saved.WindowState == WindowState.FullScreen ? WindowState.Normal : saved.WindowState;
                Width = Math.Max(MinWidth, saved.Width);
                Height = Math.Max(MinHeight, saved.Height);
                Position = saved.Position;
            }
            else
            {
                WindowState = WindowState.Normal;
                Width = 1200;
                Height = 760;
            }

            _preFillBounds = null;
            SetDesktopScreenFilled(false);
            InvalidateVisual();
        }
        finally
        {
            _updatingFillBounds = false;
        }
    }

    private void SetDesktopScreenFilled(bool filled)
    {
        if (IsDesktopScreenFilled == filled)
        {
            return;
        }

        IsDesktopScreenFilled = filled;
        DesktopScreenFillChanged?.Invoke(filled);
    }

    protected override void OnClosed(EventArgs e)
    {
        PropertyChanged -= OnWindowPropertyChanged;
        if (_themeService is not null)
        {
            _themeService.GlassThemeChanged -= OnGlassThemeChanged;
            _themeService = null;
        }

        WindowGlassBackdrop.DetachThemeService();
        base.OnClosed(e);
    }

    private void OnWindowPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == WindowStateProperty)
        {
            if (WindowState == WindowState.FullScreen && IsDesktopScreenFilled && !_updatingFillBounds)
            {
                _preFillBounds = null;
                SetDesktopScreenFilled(false);
            }

            if (_themeService is not null)
            {
                ApplyWindowSurfaceMode(_themeService.CurrentGlassSettings);
            }
        }
        else if (e.Property == BoundsProperty && IsDesktopScreenFilled && !_updatingFillBounds)
        {
            var screen = Screens.ScreenFromVisual(this) ?? Screens.Primary;
            if (screen is not null)
            {
                var scaling = screen.Scaling > 0 ? screen.Scaling : 1.0;
                var targetW = screen.WorkingArea.Width / scaling;
                var targetH = screen.WorkingArea.Height / scaling;
                if (Bounds.Width < targetW * 0.85 || Bounds.Height < targetH * 0.85)
                {
                    _preFillBounds = null;
                    SetDesktopScreenFilled(false);
                }
            }
        }
    }

    private void OnGlassThemeChanged(GlassThemeSettings settings)
    {
        ApplyWindowSurfaceMode(settings);
    }

    private void ApplyWindowSurfaceMode(GlassThemeSettings settings)
    {
        // In macOS Fullscreen Spaces, WindowServer places an opaque black (#000000) void behind the window
        // instead of the user's desktop wallpaper — fall back to a clean neutral studio glass layer without
        // unexpectedly pulling in any unrelated uploaded custom image.
        var fullScreenOsFallback = OperatingSystem.IsMacOS() &&
            WindowState == WindowState.FullScreen &&
            settings.UsesOsDesktopBackdrop;

        WindowGlassBackdrop.SetFullScreenOsFallback(fullScreenOsFallback);

        var nextMode = fullScreenOsFallback
            ? AppliedWindowSurfaceMode.FullScreenFallback
            : settings.UsesNativeWindowClear
                ? AppliedWindowSurfaceMode.OsClear
                : settings.UsesNativeWindowAcrylic
                    ? AppliedWindowSurfaceMode.OsAcrylic
                    : settings.IsEnabled
                        ? AppliedWindowSurfaceMode.StudioGlass
                        : AppliedWindowSurfaceMode.Solid;

        if (_appliedSurfaceMode == nextMode)
        {
            return;
        }

        _appliedSurfaceMode = nextMode;
        TransparencyBackgroundFallback = Brushes.Transparent;

        switch (nextMode)
        {
            case AppliedWindowSurfaceMode.OsClear:
                TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
                Background = Brushes.Transparent;
                break;
            case AppliedWindowSurfaceMode.OsAcrylic:
                TransparencyLevelHint =
                [
                    WindowTransparencyLevel.AcrylicBlur,
                    WindowTransparencyLevel.Blur,
                    WindowTransparencyLevel.Transparent
                ];
                Background = Brushes.Transparent;
                break;
            case AppliedWindowSurfaceMode.StudioGlass:
            case AppliedWindowSurfaceMode.FullScreenFallback:
                TransparencyLevelHint = [WindowTransparencyLevel.None];
                Background = Brushes.Transparent;
                break;
            default:
                TransparencyLevelHint = [WindowTransparencyLevel.None];
                this[!BackgroundProperty] = new Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("AppBackgroundBrush");
                break;
        }

        // Flush native compositor backing immediately on macOS/Windows so 1st-click surface switches apply instantly.
        InvalidateVisual();
        Avalonia.Threading.Dispatcher.UIThread.Post(InvalidateVisual, Avalonia.Threading.DispatcherPriority.Render);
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

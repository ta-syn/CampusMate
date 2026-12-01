using System;
using System.Diagnostics;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform;
using Avalonia.Threading;
using CampusMate.Models;
using CampusMate.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Infrastructure;

/// <summary>
/// Manages cross-platform system tray / macOS menu bar persistence so Focus Timer sessions
/// and scheduled reminder checks continue running smoothly when CampusMate is hidden to the tray.
/// </summary>
public sealed class DesktopTrayController : IDisposable
{
    private readonly Application _application;
    private readonly IClassicDesktopStyleApplicationLifetime _desktop;
    private readonly Window _mainWindow;
    private readonly IAppPreferencesService _preferencesService;
    private readonly IFocusTimerService _focusTimerService;
    private readonly IReminderSchedulerService? _reminderSchedulerService;

    private TrayIcon? _trayIcon;
    private NativeMenuItem? _focusMenuItem;
    private bool _explicitExitRequested;
    private bool _disposed;

    public DesktopTrayController(
        Application application,
        IClassicDesktopStyleApplicationLifetime desktop,
        Window mainWindow,
        IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(desktop);
        ArgumentNullException.ThrowIfNull(mainWindow);
        ArgumentNullException.ThrowIfNull(serviceProvider);

        _application = application;
        _desktop = desktop;
        _mainWindow = mainWindow;
        _preferencesService = serviceProvider.GetRequiredService<IAppPreferencesService>();
        _focusTimerService = serviceProvider.GetRequiredService<IFocusTimerService>();
        _reminderSchedulerService = serviceProvider.GetService<IReminderSchedulerService>();

        _mainWindow.Closing += OnMainWindowClosing;
        _focusTimerService.StateChanged += OnFocusTimerStateChanged;

        TryInitializeTrayIcon();
    }

    /// <summary>
    /// Evaluates whether a window close request should hide to background tray instead of terminating the app.
    /// </summary>
    public static bool ShouldHideToTrayOnClose(
        bool explicitExitRequested,
        bool minimizeToTrayEnabled,
        WindowCloseReason closeReason) =>
        !explicitExitRequested &&
        minimizeToTrayEnabled &&
        closeReason == WindowCloseReason.WindowClosing;

    public static string FormatTrayTooltip(FocusTimerSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (!snapshot.IsActive)
        {
            return "CampusMate — Offline Academic Workspace";
        }

        var status = snapshot.IsRunning ? "Focus Running" : "Focus Paused";
        return $"CampusMate · {status} ({snapshot.TimeRemainingDisplay})";
    }

    public static string FormatFocusMenuLabel(FocusTimerSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (!snapshot.IsActive)
        {
            return "Start 25m Focus Session";
        }

        return snapshot.IsRunning
            ? $"Pause Focus ({snapshot.TimeRemainingDisplay})"
            : $"Resume Focus ({snapshot.TimeRemainingDisplay})";
    }

    public void RequestExplicitExit()
    {
        _explicitExitRequested = true;
        _desktop.Shutdown();
    }

    public void ShowAndFocusMainWindow()
    {
        if (!_mainWindow.IsVisible)
        {
            _mainWindow.Show();
        }

        if (_mainWindow.WindowState == WindowState.Minimized)
        {
            _mainWindow.WindowState = WindowState.Normal;
        }

        _mainWindow.Activate();
    }

    private void OnMainWindowClosing(object? sender, WindowClosingEventArgs e)
    {
        if (ShouldHideToTrayOnClose(
                _explicitExitRequested,
                _preferencesService.LoadMinimizeToTrayOnClose(),
                e.CloseReason))
        {
            e.Cancel = true;
            _mainWindow.Hide();
        }
    }

    private void TryInitializeTrayIcon()
    {
        try
        {
            // Skip registering native OS tray handles during headless unit testing.
            if (AppDomain.CurrentDomain.GetAssemblies().Any(a =>
                    string.Equals(a.GetName().Name, "xunit.core", StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            WindowIcon? trayWindowIcon = null;
            var uri = new Uri("avares://CampusMate/Assets/brand-mark.png");
            if (AssetLoader.Exists(uri))
            {
                using var stream = AssetLoader.Open(uri);
                trayWindowIcon = new WindowIcon(stream);
            }

            var showItem = new NativeMenuItem("Show CampusMate");
            showItem.Click += (_, _) => ShowAndFocusMainWindow();

            var snapshot = _focusTimerService.CurrentState;
            var focusItem = new NativeMenuItem(FormatFocusMenuLabel(snapshot));
            focusItem.Click += (_, _) => HandleTrayFocusClick();
            _focusMenuItem = focusItem;

            var refreshAlertsItem = new NativeMenuItem("Check Academic Reminders");
            refreshAlertsItem.Click += (_, _) =>
            {
                if (_reminderSchedulerService is not null)
                {
                    _ = _reminderSchedulerService.RefreshAcademicRemindersAsync();
                }
            };

            var quitItem = new NativeMenuItem("Quit CampusMate");
            quitItem.Click += (_, _) => RequestExplicitExit();

            var menu = new NativeMenu();
            menu.Add(showItem);
            menu.Add(new NativeMenuItemSeparator());
            menu.Add(focusItem);
            menu.Add(refreshAlertsItem);
            menu.Add(new NativeMenuItemSeparator());
            menu.Add(quitItem);

            var trayIcon = new TrayIcon
            {
                Icon = trayWindowIcon,
                ToolTipText = FormatTrayTooltip(snapshot),
                Menu = menu,
                IsVisible = true
            };
            trayIcon.Clicked += (_, _) => ShowAndFocusMainWindow();

            _trayIcon = trayIcon;
            TrayIcon.SetIcons(_application, [trayIcon]);
        }
        catch (Exception ex)
        {
            Trace.TraceInformation($"System tray icon initialization skipped: {ex.Message}");
        }
    }

    private void HandleTrayFocusClick()
    {
        var current = _focusTimerService.CurrentState;
        if (!current.IsActive)
        {
            _focusTimerService.Start(FocusSessionMode.Focus, 25);
        }
        else if (current.IsRunning)
        {
            _focusTimerService.Pause();
        }
        else
        {
            _focusTimerService.Resume();
        }
    }

    private void OnFocusTimerStateChanged(FocusTimerSnapshot snapshot)
    {
        if (_disposed || _trayIcon is null)
        {
            return;
        }

        Dispatcher.UIThread.Post(() =>
        {
            if (_disposed || _trayIcon is null)
            {
                return;
            }

            _trayIcon.ToolTipText = FormatTrayTooltip(snapshot);
            if (_focusMenuItem is not null)
            {
                _focusMenuItem.Header = FormatFocusMenuLabel(snapshot);
            }
        });
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _mainWindow.Closing -= OnMainWindowClosing;
        _focusTimerService.StateChanged -= OnFocusTimerStateChanged;

        if (_trayIcon is not null)
        {
            try
            {
                TrayIcon.SetIcons(_application, []);
                _trayIcon.Dispose();
            }
            catch
            {
                // Ignore platform teardown races.
            }

            _trayIcon = null;
        }
    }
}

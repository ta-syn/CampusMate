using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using CampusMate.Data;
using CampusMate.Infrastructure;
using CampusMate.Services;
using CampusMate.ViewModels;
using CampusMate.Views;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate;

/// <summary>
/// Application entry lifecycle and Dependency Injection Composition Root.
/// Loads saved theme preferences before MainWindow creation for zero startup flash
/// and runs SQLite migrations asynchronously off the UI thread.
/// </summary>
public partial class App : Application, IDisposable
{
    public static readonly TimeSpan DefaultMinimumStartupSplashDuration = TimeSpan.FromSeconds(2);

    private ServiceProvider? _serviceProvider;
    private DesktopTrayController? _trayController;
    private CancellationTokenSource? _startupCts;
    private Task? _startupTask;
    private bool _disposed;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        // Apply saved Light/Dark/System + Glass theme synchronously BEFORE any window renders to avoid startup flash.
        var themeService = _serviceProvider.GetRequiredService<IThemeService>();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var startupCts = new CancellationTokenSource();
            _startupCts = startupCts;

            var mainWindow = new MainWindow();
            mainWindow.AttachThemeService(themeService);
            desktop.MainWindow = mainWindow;
            _trayController = new DesktopTrayController(this, desktop, mainWindow, _serviceProvider);
            desktop.Exit += (_, _) => Dispose();

            _startupTask = InitializeDesktopShellAsync(mainWindow, _serviceProvider, cancellationToken: startupCts.Token);
        }

        base.OnFrameworkInitializationCompleted();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _startupCts?.Cancel();
        if (_startupTask is { IsCompleted: false } startupTask)
        {
            try
            {
                startupTask.Wait(TimeSpan.FromMilliseconds(250));
            }
            catch
            {
                // Ignore cancellation or shutdown unwind exceptions cleanly.
            }
        }
        _startupCts?.Dispose();
        _startupCts = null;
        _startupTask = null;
        _trayController?.Dispose();
        _trayController = null;
        _serviceProvider?.Dispose();
        _serviceProvider = null;
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Initializes SQLite storage asynchronously off the UI thread, awaits initial auth state discovery,
    /// holds the startup splash for at least <paramref name="minimumSplashDuration"/> (default 2s),
    /// and binds MainViewModel onto the open MainWindow cleanly without UI freezes.
    /// </summary>
    public static async Task InitializeDesktopShellAsync(
        Window mainWindow,
        IServiceProvider serviceProvider,
        TimeSpan? minimumSplashDuration = null,
        bool checkUpdatesOnLaunch = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mainWindow);
        ArgumentNullException.ThrowIfNull(serviceProvider);

        var targetSplashDuration = minimumSplashDuration ?? DefaultMinimumStartupSplashDuration;
        if (targetSplashDuration < TimeSpan.Zero)
        {
            targetSplashDuration = TimeSpan.Zero;
        }

        // Start minimum display timer alongside DB initialization so total splash equals
        // ~2s (never adding 2s on top of already-slow disk initialization).
        var minimumDisplayTask = targetSplashDuration > TimeSpan.Zero
            ? Task.Delay(targetSplashDuration, cancellationToken)
            : Task.CompletedTask;

        try
        {
            var initializer = serviceProvider.GetRequiredService<IDatabaseInitializer>();
            await Task.Run(() => initializer.InitializeAsync(cancellationToken), cancellationToken)
                .ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (ObjectDisposedException)
        {
            return;
        }
        catch (DatabaseOperationException ex)
        {
            // DatabaseInitializer already recorded LastErrorMessage for Settings visibility;
            // trace technical details cleanly without crashing the shell window.
            Trace.TraceError($"Database startup initialization failed: {ex.TechnicalDetails}");
        }
        catch (Exception ex)
        {
            Trace.TraceError($"Unexpected startup database initialization failure: {ex}");
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        try
        {
            var mainViewModel = serviceProvider.GetRequiredService<MainViewModel>();
            await mainViewModel.AuthInitializationTask.ConfigureAwait(true);
            await minimumDisplayTask.ConfigureAwait(true);

            if (!cancellationToken.IsCancellationRequested)
            {
                if (mainWindow is Views.MainWindow shellWindow)
                {
                    shellWindow.AttachThemeService(serviceProvider.GetRequiredService<IThemeService>());
                }
                mainWindow.DataContext = mainViewModel;

                if (checkUpdatesOnLaunch)
                {
                    _ = mainViewModel.CheckStartupUpdatesIfEnabledAsync(cancellationToken);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected when exiting during initial frame startup.
        }
        catch (ObjectDisposedException)
        {
            // ServiceProvider disposed on exit before startup finished.
        }
    }
}

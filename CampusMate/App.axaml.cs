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
public partial class App : Application
{
    private ServiceProvider? _serviceProvider;
    private CancellationTokenSource? _startupCts;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        // Apply saved Light/Dark/System theme synchronously BEFORE any window renders to avoid startup flash.
        _ = _serviceProvider.GetRequiredService<IThemeService>();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var startupCts = new CancellationTokenSource();
            _startupCts = startupCts;

            var mainWindow = new MainWindow();
            desktop.MainWindow = mainWindow;
            desktop.Exit += (_, _) =>
            {
                _startupCts?.Cancel();
                _startupCts?.Dispose();
                _startupCts = null;
                _serviceProvider.Dispose();
            };

            _ = InitializeDesktopShellAsync(mainWindow, _serviceProvider, startupCts.Token);
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Initializes SQLite storage asynchronously off the UI thread, awaits initial auth state discovery,
    /// and binds MainViewModel onto the open MainWindow cleanly without UI freezes.
    /// </summary>
    public static async Task InitializeDesktopShellAsync(
        Window mainWindow,
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mainWindow);
        ArgumentNullException.ThrowIfNull(serviceProvider);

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

            if (!cancellationToken.IsCancellationRequested)
            {
                mainWindow.DataContext = mainViewModel;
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

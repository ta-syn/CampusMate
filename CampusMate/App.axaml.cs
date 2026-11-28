using System;
using System.Diagnostics;
using Avalonia;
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
/// </summary>
public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            InitializeDatabaseSafely(_serviceProvider);

            var mainViewModel = _serviceProvider.GetRequiredService<MainViewModel>();

            desktop.MainWindow = new MainWindow
            {
                DataContext = mainViewModel,
            };

            desktop.Exit += (_, _) => _serviceProvider.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void InitializeDatabaseSafely(IServiceProvider serviceProvider)
    {
        try
        {
            var initializer = serviceProvider.GetRequiredService<IDatabaseInitializer>();
            initializer.InitializeAsync().GetAwaiter().GetResult();
        }
        catch (DatabaseOperationException ex)
        {
            // DatabaseInitializer already recorded LastErrorMessage for UI visibility;
            // trace technical details without crashing the shell window unexpectedly.
            Trace.TraceError($"Database startup initialization failed: {ex.TechnicalDetails}");
        }
    }
}

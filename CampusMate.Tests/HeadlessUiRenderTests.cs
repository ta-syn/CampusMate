using System;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using CampusMate.Views;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

public class HeadlessUiRenderTests
{
    private static string ScreenshotsDir =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "docs", "screenshots"));

    [AvaloniaFact]
    public void MainWindow_RendersAllRoutes_SwitchesThemesWithoutRestart_AndCapturesScreenshots()
    {
        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services);
        using var provider = services.BuildServiceProvider();

        var mainVm = provider.GetRequiredService<MainViewModel>();
        var themeService = provider.GetRequiredService<IThemeService>();
        themeService.SetTheme(AppThemeMode.Light);

        var window = new MainWindow
        {
            DataContext = mainVm
        };

        window.Show();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();

        Directory.CreateDirectory(ScreenshotsDir);

        // 1. Capture Light Theme Dashboard
        SaveFrame(window, Path.Combine(ScreenshotsDir, "dashboard-light.png"));
        Assert.Equal(ThemeVariant.Light, Application.Current?.ActualThemeVariant);

        // 1b. Capture Light Theme Courses placeholder shell
        mainVm.NavigateCommand.Execute(AppSection.Courses);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        SaveFrame(window, Path.Combine(ScreenshotsDir, "courses-light.png"));

        // Return to Dashboard before switching theme
        mainVm.NavigateCommand.Execute(AppSection.Dashboard);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();

        // 2. Toggle live to Dark Theme without restart & capture Dark Theme Dashboard
        mainVm.ToggleThemeCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Assert.Equal(ThemeVariant.Dark, Application.Current?.ActualThemeVariant);
        SaveFrame(window, Path.Combine(ScreenshotsDir, "dashboard-dark.png"));

        // 3. Navigate across all 10 sections in live UI window and capture Settings UI patterns
        foreach (var section in Enum.GetValues<AppSection>())
        {
            mainVm.NavigateCommand.Execute(section);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            Assert.Equal(section, mainVm.CurrentSection);
            Assert.NotNull(mainVm.CurrentPage);

            if (section == AppSection.Settings)
            {
                SaveFrame(window, Path.Combine(ScreenshotsDir, "settings-patterns-dark.png"));
            }
        }

        // 4. Verify minimum MacBook resize handling
        window.Width = 920;
        window.Height = 600;
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        using var resizedFrame = window.CaptureRenderedFrame();
        Assert.NotNull(resizedFrame);

        window.Close();
    }

    private static void SaveFrame(Window window, string outputPath)
    {
        using var bitmap = window.CaptureRenderedFrame();
        Assert.NotNull(bitmap);
        bitmap.Save(outputPath, PngBitmapEncoderOptions.Default);
        Assert.True(File.Exists(outputPath));
        Assert.True(new FileInfo(outputPath).Length > 10_000);
    }
}

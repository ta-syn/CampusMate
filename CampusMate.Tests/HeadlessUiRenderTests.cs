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
        var tempDbPath = Path.Combine(
            Path.GetTempPath(),
            "CampusMateTests",
            $"headless_ui_{Guid.NewGuid():N}.db");
        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, tempDbPath);
        using var provider = services.BuildServiceProvider();

        try
        {
            provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync().GetAwaiter().GetResult();

            // Seed isolated UI preview records into the temporary test DB only
            var studentService = provider.GetRequiredService<IStudentService>();
            studentService.CreateProfileAsync(new StudentInput(
                "Nishan Rahman",
                "2023-1-60-001",
                "nishan@university.edu",
                "Computer Science & Engineering",
                "CampusMate University",
                "Fall 2026 · 6th Semester")).GetAwaiter().GetResult();

            var courseService = provider.GetRequiredService<ICourseService>();
            courseService.CreateCourseAsync(new CourseInput(
                "CSE 3101",
                "Software Engineering",
                3.0,
                "Dr. Rahman",
                "MVVM architecture, XAML design systems, and SQLite persistence.")).GetAwaiter().GetResult();
            courseService.CreateCourseAsync(new CourseInput(
                "CSE 3205",
                "Database Management Systems",
                3.0,
                "Prof. Karim",
                "Relational modeling, constraints, indexing, and transactions.")).GetAwaiter().GetResult();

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

            // 1b. Navigate to Light Theme Courses with real DB records
            mainVm.NavigateCommand.Execute(AppSection.Courses);
            if (mainVm.CurrentPage is CoursesViewModel coursesLightVm)
            {
                coursesLightVm.InitializationTask.GetAwaiter().GetResult();
            }

            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            SaveFrame(window, Path.Combine(ScreenshotsDir, "courses-light.png"));

            // 1c. Navigate to Light Theme Student Profile with active DB record
            mainVm.NavigateCommand.Execute(AppSection.Profile);
            if (mainVm.CurrentPage is ProfileViewModel profileLightVm)
            {
                profileLightVm.InitializationTask.GetAwaiter().GetResult();
            }

            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            SaveFrame(window, Path.Combine(ScreenshotsDir, "profile-light.png"));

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

            // 3. Navigate across all 10 sections in live UI window and capture Dark Courses & Settings
            foreach (var section in Enum.GetValues<AppSection>())
            {
                mainVm.NavigateCommand.Execute(section);
                if (mainVm.CurrentPage is CoursesViewModel cVm)
                {
                    cVm.InitializationTask.GetAwaiter().GetResult();
                }
                else if (mainVm.CurrentPage is ProfileViewModel pVm)
                {
                    pVm.InitializationTask.GetAwaiter().GetResult();
                }

                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Assert.Equal(section, mainVm.CurrentSection);
                Assert.NotNull(mainVm.CurrentPage);

                if (section == AppSection.Courses)
                {
                    SaveFrame(window, Path.Combine(ScreenshotsDir, "courses-dark.png"));

                    // Also exercise Add Course Form + validation layout rendering cleanly in Dark theme
                    if (mainVm.CurrentPage is CoursesViewModel formTestVm)
                    {
                        formTestVm.BeginAddCourse();
                        formTestVm.CourseCodeInput = "CSE 409";
                        formTestVm.CreditHoursInput = "0";
                        formTestVm.SaveCourseCommand.Execute(null);
                        Dispatcher.UIThread.RunJobs();
                        window.UpdateLayout();
                        SaveFrame(window, Path.Combine(ScreenshotsDir, "course-form-dark.png"));
                        formTestVm.CancelForm();
                        Dispatcher.UIThread.RunJobs();
                    }
                }
                else if (section == AppSection.Settings)
                {
                    SaveFrame(window, Path.Combine(ScreenshotsDir, "settings-patterns-dark.png"));
                }
            }

            // Verify Student Profile Edit Form rendering cleanly in Light theme as well
            themeService.SetTheme(AppThemeMode.Light);
            mainVm.NavigateCommand.Execute(AppSection.Profile);
            if (mainVm.CurrentPage is ProfileViewModel profileFormVm)
            {
                profileFormVm.InitializationTask.GetAwaiter().GetResult();
                profileFormVm.BeginEdit();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                SaveFrame(window, Path.Combine(ScreenshotsDir, "profile-form-light.png"));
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
        finally
        {
            var dir = Path.GetDirectoryName(tempDbPath);
            if (dir is not null && Directory.Exists(dir))
            {
                foreach (var file in Directory.GetFiles(dir, $"{Path.GetFileName(tempDbPath)}*"))
                {
                    try { File.Delete(file); } catch { /* ignore cleanup races */ }
                }
            }
        }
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

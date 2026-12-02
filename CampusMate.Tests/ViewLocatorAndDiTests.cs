using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using CampusMate.Views.Assignments;
using CampusMate.Views.Attendance;
using CampusMate.Views.Auth;
using CampusMate.Views.Courses;
using CampusMate.Views.Dashboard;
using CampusMate.Views.Exams;
using CampusMate.Views.Notes;
using CampusMate.Views.Profile;
using CampusMate.Views.Routine;
using CampusMate.Views.Settings;
using CampusMate.Views.StudyPlanner;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

[Collection("AvaloniaUiState")]
public class ViewLocatorAndDiTests
{
    private sealed class UnmappedTestViewModel : BaseViewModel
    {
    }

    [Theory]
    [InlineData(typeof(AuthViewModel), typeof(AuthView))]
    [InlineData(typeof(DashboardViewModel), typeof(DashboardView))]
    [InlineData(typeof(ProfileViewModel), typeof(ProfileView))]
    [InlineData(typeof(CoursesViewModel), typeof(CoursesView))]
    [InlineData(typeof(RoutineViewModel), typeof(RoutineView))]
    [InlineData(typeof(AttendanceViewModel), typeof(AttendanceView))]
    [InlineData(typeof(AssignmentsViewModel), typeof(AssignmentsView))]
    [InlineData(typeof(ExamsViewModel), typeof(ExamsView))]
    [InlineData(typeof(NotesViewModel), typeof(NotesView))]
    [InlineData(typeof(StudyPlannerViewModel), typeof(StudyPlannerView))]
    [InlineData(typeof(SettingsViewModel), typeof(SettingsView))]
    public void ViewLocator_ResolvesEveryRegisteredViewModelToMatchingView(
        Type viewModelType,
        Type expectedViewType)
    {
        var resolvedViewType = ViewLocator.ResolveViewType(viewModelType);

        Assert.Equal(expectedViewType, resolvedViewType);
    }

    [Fact]
    public void ViewLocator_Match_IdentifiesBaseViewModelSubclassesOnly()
    {
        var locator = new ViewLocator();

        Assert.True(locator.Match(new UnmappedTestViewModel()));
        Assert.False(locator.Match("plain string"));
        Assert.False(locator.Match(null));
    }

    [AvaloniaFact]
    public void ViewLocator_UnmappedViewModel_ReturnsUnderstandableErrorControl()
    {
        var locator = new ViewLocator();
        var unmappedVm = new UnmappedTestViewModel();

        Assert.Null(ViewLocator.ResolveViewType(typeof(UnmappedTestViewModel)));

        var control = locator.Build(unmappedVm);

        var border = Assert.IsType<Border>(control);
        var textBlock = Assert.IsType<TextBlock>(border.Child);
        Assert.Contains("Missing View Mapping", textBlock.Text);
        Assert.Contains(nameof(UnmappedTestViewModel), textBlock.Text);
    }

    [Fact]
    public async System.Threading.Tasks.Task ServiceRegistration_UsesAppropriateSingletonAndTransientLifetimes()
    {
        var tempDbPath = Path.Combine(
            Path.GetTempPath(),
            "CampusMateTests",
            $"di_test_{Guid.NewGuid():N}.db");
        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, tempDbPath);
        await using var provider = services.BuildServiceProvider();
        try
        {
            await provider.GetRequiredService<IDatabaseInitializer>()
                .InitializeAsync(TestContext.Current.CancellationToken);

            var nav1 = provider.GetRequiredService<INavigationService>();
            var nav2 = provider.GetRequiredService<INavigationService>();
            var main1 = provider.GetRequiredService<MainViewModel>();
            var main2 = provider.GetRequiredService<MainViewModel>();
            var info1 = provider.GetRequiredService<IAppInfoService>();
            var info2 = provider.GetRequiredService<IAppInfoService>();

            var courses1 = provider.GetRequiredService<CoursesViewModel>();
            var courses2 = provider.GetRequiredService<CoursesViewModel>();

            Assert.Same(nav1, nav2);
            Assert.Same(main1, main2);
            Assert.Same(info1, info2);
            Assert.NotSame(courses1, courses2);

            var settings = provider.GetRequiredService<SettingsViewModel>();
            Assert.Equal("CampusMate", settings.ApplicationName);
            Assert.Equal(".NET 10 LTS (net10.0)", settings.TargetFramework);

            // Verify transient page ViewModels without IDisposable are NOT retained by root DI container
            var routineWeak = ResolveTransientWeak<RoutineViewModel>(provider);
            var attendanceWeak = ResolveTransientWeak<AttendanceViewModel>(provider);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            Assert.False(routineWeak.TryGetTarget(out _), "RoutineViewModel should be reclaimable after navigation away.");
            Assert.False(attendanceWeak.TryGetTarget(out _), "AttendanceViewModel should be reclaimable after navigation away.");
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

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static WeakReference<T> ResolveTransientWeak<T>(IServiceProvider provider) where T : class =>
        new(provider.GetRequiredService<T>());
}

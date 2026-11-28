using System;
using System.IO;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

[Collection("AvaloniaUiState")]
public sealed class NavigationServiceTests : IDisposable
{
    private readonly System.Collections.Generic.List<string> _tempDbPaths = [];

    private ServiceProvider CreateTestProvider()
    {
        var tempDbPath = Path.Combine(
            Path.GetTempPath(),
            "CampusMateTests",
            $"nav_test_{Guid.NewGuid():N}.db");
        _tempDbPaths.Add(tempDbPath);

        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, tempDbPath);
        var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync().GetAwaiter().GetResult();
        return provider;
    }

    public void Dispose()
    {
        foreach (var path in _tempDbPaths)
        {
            var dir = Path.GetDirectoryName(path);
            if (dir is not null && Directory.Exists(dir))
            {
                foreach (var file in Directory.GetFiles(dir, $"{Path.GetFileName(path)}*"))
                {
                    try { File.Delete(file); } catch { /* ignore cleanup races */ }
                }
            }
        }
    }

    [Theory]
    [InlineData(AppSection.Dashboard, typeof(DashboardViewModel))]
    [InlineData(AppSection.Profile, typeof(ProfileViewModel))]
    [InlineData(AppSection.Courses, typeof(CoursesViewModel))]
    [InlineData(AppSection.Routine, typeof(RoutineViewModel))]
    [InlineData(AppSection.Attendance, typeof(AttendanceViewModel))]
    [InlineData(AppSection.Assignments, typeof(AssignmentsViewModel))]
    [InlineData(AppSection.Exams, typeof(ExamsViewModel))]
    [InlineData(AppSection.Notes, typeof(NotesViewModel))]
    [InlineData(AppSection.StudyPlanner, typeof(StudyPlannerViewModel))]
    [InlineData(AppSection.Settings, typeof(SettingsViewModel))]
    public void NavigateTo_AllSections_ResolvesExpectedViewModelAndRaisesEvent(
        AppSection section,
        Type expectedViewModelType)
    {
        using var provider = CreateTestProvider();
        var navigationService = provider.GetRequiredService<INavigationService>();

        AppSection? notifiedSection = null;
        BaseViewModel? notifiedPage = null;
        navigationService.CurrentPageChanged += (s, page) =>
        {
            notifiedSection = s;
            notifiedPage = page;
        };

        navigationService.NavigateTo(section);

        Assert.Equal(section, navigationService.CurrentSection);
        Assert.NotNull(navigationService.CurrentPage);
        Assert.IsType(expectedViewModelType, navigationService.CurrentPage);
        Assert.Equal(section, notifiedSection);
        Assert.Same(navigationService.CurrentPage, notifiedPage);
    }

    [Fact]
    public void NavigateTo_UnregisteredSection_ThrowsExplicitArgumentOutOfRangeException()
    {
        using var provider = CreateTestProvider();
        var navigationService = provider.GetRequiredService<INavigationService>();

        var invalidSection = (AppSection)999;

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => navigationService.NavigateTo(invalidSection));

        Assert.Contains("999", exception.Message);
    }
}

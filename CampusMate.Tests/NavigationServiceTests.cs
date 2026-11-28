using System;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

public class NavigationServiceTests
{
    private static ServiceProvider CreateTestProvider()
    {
        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services);
        return services.BuildServiceProvider();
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

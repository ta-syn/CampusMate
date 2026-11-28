using System;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Infrastructure;

/// <summary>
/// Centralizes Dependency Injection registrations for services and ViewModels.
/// </summary>
public static class ServiceRegistration
{
    public static IServiceCollection ConfigureServices(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Shared application services (single shared instance per app lifetime)
        services.AddSingleton<IAppInfoService, AppInfoService>();
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<IDashboardPreviewService, DashboardPreviewService>();
        services.AddSingleton<INavigationService, NavigationService>();

        // Root shell ViewModel
        services.AddSingleton<MainViewModel>();

        // Page ViewModels (transient so each navigation creates a clean fresh instance)
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<ProfileViewModel>();
        services.AddTransient<CoursesViewModel>();
        services.AddTransient<RoutineViewModel>();
        services.AddTransient<AttendanceViewModel>();
        services.AddTransient<AssignmentsViewModel>();
        services.AddTransient<ExamsViewModel>();
        services.AddTransient<NotesViewModel>();
        services.AddTransient<StudyPlannerViewModel>();
        services.AddTransient<SettingsViewModel>();

        // Typed page factory so NavigationService never depends directly on IServiceProvider
        services.AddSingleton<Func<AppSection, BaseViewModel>>(provider => section => section switch
        {
            AppSection.Dashboard => provider.GetRequiredService<DashboardViewModel>(),
            AppSection.Profile => provider.GetRequiredService<ProfileViewModel>(),
            AppSection.Courses => provider.GetRequiredService<CoursesViewModel>(),
            AppSection.Routine => provider.GetRequiredService<RoutineViewModel>(),
            AppSection.Attendance => provider.GetRequiredService<AttendanceViewModel>(),
            AppSection.Assignments => provider.GetRequiredService<AssignmentsViewModel>(),
            AppSection.Exams => provider.GetRequiredService<ExamsViewModel>(),
            AppSection.Notes => provider.GetRequiredService<NotesViewModel>(),
            AppSection.StudyPlanner => provider.GetRequiredService<StudyPlannerViewModel>(),
            AppSection.Settings => provider.GetRequiredService<SettingsViewModel>(),
            _ => throw new ArgumentOutOfRangeException(
                nameof(section),
                section,
                $"No ViewModel registration exists for navigation section '{section}'.")
        });

        return services;
    }
}

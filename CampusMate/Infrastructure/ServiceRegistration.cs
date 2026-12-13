using System;
using CampusMate.Data;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Infrastructure;

/// <summary>
/// Centralizes Dependency Injection registrations for services, EF Core SQLite, and ViewModels.
/// </summary>
public static class ServiceRegistration
{
    public static IServiceCollection ConfigureServices(
        IServiceCollection services,
        string? customDatabaseFilePath = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Database path & EF Core SQLite DbContext factory
        services.AddSingleton<IDatabasePathProvider>(_ =>
            string.IsNullOrWhiteSpace(customDatabaseFilePath)
                ? new DatabasePathProvider()
                : new DatabasePathProvider(customDatabaseFilePath));

        services.AddDbContextFactory<CampusMateDbContext>((provider, options) =>
        {
            var pathProvider = provider.GetRequiredService<IDatabasePathProvider>();
            options.UseSqlite(pathProvider.GetConnectionString())
                .AddInterceptors(SqliteHardeningInterceptor.Instance);
        });

        services.AddSingleton<IDatabaseInitializer, DatabaseInitializer>();
        services.AddSingleton<IDatabaseService, DatabaseService>();
        services.AddSingleton<IDatabaseBackupService, DatabaseBackupService>();
        services.AddSingleton<IDatabaseFilePicker, DatabaseFilePickerService>();
        services.AddSingleton<IStudentService, StudentService>();
        services.AddSingleton<ISemesterService, SemesterService>();
        services.AddSingleton<ICourseService, CourseService>();
        services.AddSingleton<IClassRoutineService, ClassRoutineService>();
        services.AddSingleton<IAttendanceService, AttendanceService>();
        services.AddSingleton<IAssignmentService, AssignmentService>();
        services.AddSingleton<IExamService, ExamService>();
        services.AddSingleton<INoteService, NoteService>();
        services.AddSingleton<IStudyPlannerService, StudyPlannerService>();
        services.AddSingleton<IDashboardService, DashboardService>();
        services.AddSingleton<IGlobalSearchService, GlobalSearchService>();

        // Shared application services (single shared instance per app lifetime)
        services.AddSingleton<IAppInfoService, AppInfoService>();
        services.AddSingleton<IAppPreferencesService, AppPreferencesService>();
        services.AddSingleton<IAppUpdateService, AppUpdateService>();
        services.AddSingleton<IExternalLauncherService, ExternalLauncherService>();
        services.AddSingleton<IAuthService, AuthService>();
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IProfileImagePicker, ProfileImagePickerService>();
        services.AddSingleton<IWallpaperImagePicker, WallpaperImagePickerService>();
        services.AddSingleton<IFocusTimerService, FocusTimerService>();
        services.AddSingleton<IReminderSchedulerService, ReminderSchedulerService>();
        services.AddSingleton<IDataExportService, DataExportService>();
        services.AddSingleton<IAcademicAdvisorService, AcademicAdvisorService>();
        services.AddSingleton<ISecureCredentialStore, SecureCredentialStore>();
        services.AddSingleton<IEncryptedVaultService, EncryptedVaultService>();
        services.AddSingleton<IWorkspaceProfileService, WorkspaceProfileService>();
        services.AddSingleton<IAiStudyAssistantService>(provider =>
            new AiStudyAssistantService(
                provider.GetRequiredService<IAppPreferencesService>(),
                provider.GetRequiredService<ISecureCredentialStore>()));

        // Root shell & authentication ViewModels
        services.AddSingleton<MainViewModel>();
        services.AddTransient<AuthViewModel>();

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

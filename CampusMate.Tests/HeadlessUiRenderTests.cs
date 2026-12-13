using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using CampusMate.Views;
using CampusMate.Views.Components;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

[Collection("AvaloniaUiState")]
public class HeadlessUiRenderTests
{
    private static string ScreenshotsDir =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "docs", "screenshots"));

    [AvaloniaFact]
    public async Task MainWindow_RendersAllRoutes_SwitchesThemesWithoutRestart_AndCapturesScreenshots()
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

            // 0. Launch MainWindow unauthenticated first to verify & capture Registration UI
            var themeService = provider.GetRequiredService<IThemeService>();
            themeService.SetTheme(AppThemeMode.Light);

            var mainVm = provider.GetRequiredService<MainViewModel>();
            mainVm.AuthInitializationTask.GetAwaiter().GetResult();
            Assert.False(mainVm.IsAuthenticated);
            Assert.Equal(AuthMode.Register, mainVm.AuthViewModel.Mode);

            var window = new MainWindow
            {
                DataContext = mainVm
            };
            window.AttachThemeService(themeService);

            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Directory.CreateDirectory(ScreenshotsDir);
            SaveFrame(window, Path.Combine(ScreenshotsDir, "auth-register-light.png"));

            // Capture Glassmorphism Auth showcase, then restore Solid Obsidian before continuing baseline checks
            themeService.SetColorTheme(AppColorTheme.RoyalIndigo);
            themeService.SetGlassSettings(new GlassThemeSettings(
                IsEnabled: true,
                BackdropKind: GlassBackdropKind.AuroraPrism,
                BlurRadius: 16.0,
                SurfaceOpacity: 0.38,
                BackdropClarity: 1.05));
            await WaitForGlassBackdropAsync(window);
            SaveFrame(window, Path.Combine(ScreenshotsDir, "glass-auth-light.png"));

            themeService.SetGlassSettings(GlassThemeSettings.Default);
            themeService.SetColorTheme(AppColorTheme.Obsidian);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            // Register cleanly via AuthViewModel to unlock the workspace
            mainVm.AuthViewModel.FullNameInput = "Md. Ta-syn Islam Nishan";
            mainVm.AuthViewModel.StudentIdInput = "23-53919-3";
            mainVm.AuthViewModel.EmailInput = "23-53919-3@student.aiub.edu";
            mainVm.AuthViewModel.DepartmentInput = "Computer Science & Engineering";
            mainVm.AuthViewModel.UniversityInput = "American International University-Bangladesh (AIUB)";
            mainVm.AuthViewModel.SemesterInput = "Fall 2026 · 6th Semester";
            mainVm.AuthViewModel.PasswordInput = "Campus@123";
            mainVm.AuthViewModel.ConfirmPasswordInput = "Campus@123";
            Assert.True(mainVm.AuthViewModel.SubmitRegistrationAsync().GetAwaiter().GetResult());
            Assert.True(mainVm.IsAuthenticated);

            // Seed isolated UI preview records into the temporary test DB only
            var courseService = provider.GetRequiredService<ICourseService>();
            var c1 = courseService.CreateCourseAsync(new CourseInput(
                "CSE 3101",
                "Software Engineering",
                3.0,
                "Dr. Rahman",
                "MVVM architecture, XAML design systems, and SQLite persistence.")).GetAwaiter().GetResult();
            var c2 = courseService.CreateCourseAsync(new CourseInput(
                "CSE 3205",
                "Database Management Systems",
                3.0,
                "Prof. Karim",
                "Relational modeling, constraints, indexing, and transactions.")).GetAwaiter().GetResult();

            var routineService = provider.GetRequiredService<IClassRoutineService>();
            var today = DateTime.Now.DayOfWeek;
            var otherDay = today == DayOfWeek.Monday ? DayOfWeek.Wednesday : DayOfWeek.Monday;
            routineService.CreateScheduleAsync(new ClassScheduleInput(
                c1.Id, today, new TimeOnly(9, 0), new TimeOnly(10, 30), "Room 402 · Bldg A")).GetAwaiter().GetResult();
            routineService.CreateScheduleAsync(new ClassScheduleInput(
                c2.Id, today, new TimeOnly(11, 0), new TimeOnly(12, 30), "Lab 204 · Eng Wing")).GetAwaiter().GetResult();
            routineService.CreateScheduleAsync(new ClassScheduleInput(
                c1.Id, otherDay, new TimeOnly(14, 0), new TimeOnly(15, 30), "Room 310")).GetAwaiter().GetResult();

            var attendanceService = provider.GetRequiredService<IAttendanceService>();
            var baseDate = DateOnly.FromDateTime(DateTime.Today);
            attendanceService.CreateAttendanceAsync(new AttendanceInput(c1.Id, baseDate.AddDays(-3), AttendanceStatus.Present, "Architecture review")).GetAwaiter().GetResult();
            attendanceService.CreateAttendanceAsync(new AttendanceInput(c1.Id, baseDate.AddDays(-2), AttendanceStatus.Present, "Design patterns lab")).GetAwaiter().GetResult();
            attendanceService.CreateAttendanceAsync(new AttendanceInput(c1.Id, baseDate.AddDays(-1), AttendanceStatus.Present, "Schema walkthrough")).GetAwaiter().GetResult();
            attendanceService.CreateAttendanceAsync(new AttendanceInput(c2.Id, baseDate.AddDays(-2), AttendanceStatus.Present, "ER modeling")).GetAwaiter().GetResult();
            attendanceService.CreateAttendanceAsync(new AttendanceInput(c2.Id, baseDate.AddDays(-1), AttendanceStatus.Absent, "Medical leave")).GetAwaiter().GetResult();

            var assignmentService = provider.GetRequiredService<IAssignmentService>();
            assignmentService.CreateAssignmentAsync(new AssignmentInput(
                c1.Id,
                "Domain & MVVM Architecture Proposal",
                "Draw layer flowcharts and document ViewModel state transitions.",
                baseDate.AddDays(-1),
                TaskPriority.High,
                AssignmentStatus.InProgress)).GetAwaiter().GetResult();
            assignmentService.CreateAssignmentAsync(new AssignmentInput(
                c2.Id,
                "Relational Normalization & BCNF Lab",
                "Submit 3NF/BCNF decomposition tables before midnight.",
                baseDate,
                TaskPriority.High,
                AssignmentStatus.Pending)).GetAwaiter().GetResult();
            assignmentService.CreateAssignmentAsync(new AssignmentInput(
                c2.Id,
                "SQL Indexing & Query Plan Report",
                "Benchmark clustered vs composite indexes in SQLite.",
                baseDate.AddDays(4),
                TaskPriority.Medium,
                AssignmentStatus.Pending)).GetAwaiter().GetResult();
            assignmentService.CreateAssignmentAsync(new AssignmentInput(
                c1.Id,
                "UI Wireframes Milestone 1",
                "Submitted initial light/dark layout prototypes.",
                baseDate.AddDays(-3),
                TaskPriority.Low,
                AssignmentStatus.Submitted)).GetAwaiter().GetResult();

            var examService = provider.GetRequiredService<IExamService>();
            examService.CreateExamAsync(new ExamInput(
                c1.Id,
                "Design Patterns & MVVM Quiz 02",
                ExamType.Quiz,
                baseDate.AddDays(1),
                "Room 402 · Bldg A",
                "Covers ObservableObject, RelayCommand, and DI lifetimes.")).GetAwaiter().GetResult();
            examService.CreateExamAsync(new ExamInput(
                c2.Id,
                "Midterm Examination — Normalization & SQL",
                ExamType.Midterm,
                baseDate.AddDays(5),
                "Main Hall B · Seat 14",
                "Chapters 1–5; closed-book written test.")).GetAwaiter().GetResult();
            examService.CreateExamAsync(new ExamInput(
                c1.Id,
                "Software Process Class Test 01",
                ExamType.ClassTest,
                baseDate.AddDays(-4),
                "Room 305",
                "Historical session recorded for reference.")).GetAwaiter().GetResult();

            var noteService = provider.GetRequiredService<INoteService>();
            noteService.CreateNoteAsync(new NoteInput(
                c1.Id,
                "MVVM Data Flow & ViewModel Patterns",
                "# Core Separation\n- Views bind solely to ViewModels via compiled bindings\n- Services use IDbContextFactory for short-lived DbContext scopes\n- Commands notify CanExecute when async saves start/finish",
                IsPinned: true)).GetAwaiter().GetResult();
            noteService.CreateNoteAsync(new NoteInput(
                null,
                "Final Viva Formula & Command Sheet",
                "- Attendance Formula: (Present / Total) * 100\n- Study Completion: (Completed / Total) * 100\n- Zero-denominator returns N/A without division-by-zero",
                IsPinned: true)).GetAwaiter().GetResult();
            noteService.CreateNoteAsync(new NoteInput(
                c2.Id,
                "B-Tree Indexing & Query Optimization",
                "Composite indexes follow leftmost prefix matching.\nAnalyze SQLite EXPLAIN QUERY PLAN before adding redundant indexes.",
                IsPinned: false)).GetAwaiter().GetResult();

            var plannerService = provider.GetRequiredService<IStudyPlannerService>();
            var weekMonday = ProductivityCalculator.GetMondayOfWeek(baseDate);
            plannerService.CreateTaskAsync(new StudyTaskInput(
                "Review MVVM & EF Core Lecture Notes",
                "Walk through ViewModel -> Service -> DbContextFactory pipeline.",
                baseDate,
                TaskPriority.High,
                IsCompleted: false)).GetAwaiter().GetResult();
            plannerService.CreateTaskAsync(new StudyTaskInput(
                "Normalize Schema Exercises (1NF -> BCNF)",
                "Completed 5 practice decompositions before lab.",
                baseDate,
                TaskPriority.Medium,
                IsCompleted: true)).GetAwaiter().GetResult();
            plannerService.CreateTaskAsync(new StudyTaskInput(
                "Solve Past Midterm SQL Indexing Sheet",
                "Due yesterday; prioritize today evening.",
                baseDate.AddDays(-1),
                TaskPriority.High,
                IsCompleted: false)).GetAwaiter().GetResult();
            plannerService.CreateTaskAsync(new StudyTaskInput(
                "Prepare Design Patterns Flashcards",
                "Singleton, Factory, Repository & Observer summaries.",
                weekMonday.AddDays(4),
                TaskPriority.Medium,
                IsCompleted: false)).GetAwaiter().GetResult();
            plannerService.CreateTaskAsync(new StudyTaskInput(
                "Organize Lab Git Repository Tags",
                "Verify clean commit history before viva demonstration.",
                null,
                TaskPriority.Low,
                IsCompleted: true)).GetAwaiter().GetResult();

            if (mainVm.CurrentPage is DashboardViewModel dashInitVm)
            {
                dashInitVm.LoadDashboardAsync().GetAwaiter().GetResult();
            }

            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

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

            // 1c. Navigate to Light Theme Routine & capture both view and ScheduleForm
            mainVm.NavigateCommand.Execute(AppSection.Routine);
            if (mainVm.CurrentPage is RoutineViewModel routineLightVm)
            {
                routineLightVm.InitializationTask.GetAwaiter().GetResult();
            }

            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            SaveFrame(window, Path.Combine(ScreenshotsDir, "routine-light.png"));

            if (mainVm.CurrentPage is RoutineViewModel routineFormVm)
            {
                routineFormVm.BeginAddSchedule();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                SaveFrame(window, Path.Combine(ScreenshotsDir, "routine-form-light.png"));
                routineFormVm.CancelForm();
                Dispatcher.UIThread.RunJobs();
            }

            mainVm.NavigateCommand.Execute(AppSection.Attendance);
            if (mainVm.CurrentPage is AttendanceViewModel attendanceLightVm)
            {
                attendanceLightVm.InitializationTask.GetAwaiter().GetResult();
            }

            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            SaveFrame(window, Path.Combine(ScreenshotsDir, "attendance-light.png"));

            // 1c-2. Navigate to Light Theme Assignments & Exams + capture forms
            mainVm.NavigateCommand.Execute(AppSection.Assignments);
            if (mainVm.CurrentPage is AssignmentsViewModel assignmentsLightVm)
            {
                assignmentsLightVm.InitializationTask.GetAwaiter().GetResult();
            }

            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            SaveFrame(window, Path.Combine(ScreenshotsDir, "assignments-light.png"));

            if (mainVm.CurrentPage is AssignmentsViewModel assignmentFormVm)
            {
                assignmentFormVm.BeginAddAssignment();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                SaveFrame(window, Path.Combine(ScreenshotsDir, "assignment-form-light.png"));
                assignmentFormVm.CancelForm();
                Dispatcher.UIThread.RunJobs();
            }

            mainVm.NavigateCommand.Execute(AppSection.Exams);
            if (mainVm.CurrentPage is ExamsViewModel examsLightVm)
            {
                examsLightVm.InitializationTask.GetAwaiter().GetResult();
            }

            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            SaveFrame(window, Path.Combine(ScreenshotsDir, "exams-light.png"));

            if (mainVm.CurrentPage is ExamsViewModel examFormVm)
            {
                examFormVm.BeginAddExam();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                SaveFrame(window, Path.Combine(ScreenshotsDir, "exam-form-light.png"));
                examFormVm.CancelForm();
                Dispatcher.UIThread.RunJobs();
            }

            // 1c-3. Navigate to Light Theme Notes + NoteEditor + Study Planner + StudyTaskForm
            mainVm.NavigateCommand.Execute(AppSection.Notes);
            if (mainVm.CurrentPage is NotesViewModel notesLightVm)
            {
                notesLightVm.InitializationTask.GetAwaiter().GetResult();
            }

            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            SaveFrame(window, Path.Combine(ScreenshotsDir, "notes-light.png"));

            if (mainVm.CurrentPage is NotesViewModel noteEditorVm)
            {
                noteEditorVm.BeginCreateNote();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                SaveFrame(window, Path.Combine(ScreenshotsDir, "note-editor-light.png"));
                noteEditorVm.RequestCancelEditor();
                Dispatcher.UIThread.RunJobs();
            }

            mainVm.NavigateCommand.Execute(AppSection.StudyPlanner);
            if (mainVm.CurrentPage is StudyPlannerViewModel plannerLightVm)
            {
                plannerLightVm.InitializationTask.GetAwaiter().GetResult();
            }

            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            SaveFrame(window, Path.Combine(ScreenshotsDir, "study-planner-light.png"));

            if (mainVm.CurrentPage is StudyPlannerViewModel plannerFormVm)
            {
                plannerFormVm.BeginAddTask();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                SaveFrame(window, Path.Combine(ScreenshotsDir, "study-task-form-light.png"));
                plannerFormVm.CancelForm();
                Dispatcher.UIThread.RunJobs();
            }

            // 1d. Upload a sample device portrait photo and verify Light Theme Student Profile + Sidebar Avatar
            var studentService = provider.GetRequiredService<IStudentService>();
            var activeStudent = studentService.GetActiveProfileAsync().GetAwaiter().GetResult();
            Assert.NotNull(activeStudent);
            var sampleAvatarPng = CreateSampleAvatarPng();
            studentService.UpdateAvatarAsync(activeStudent.Id, sampleAvatarPng).GetAwaiter().GetResult();

            mainVm.NavigateCommand.Execute(AppSection.Profile);
            if (mainVm.CurrentPage is ProfileViewModel profileLightVm)
            {
                profileLightVm.InitializationTask.GetAwaiter().GetResult();
                Assert.True(profileLightVm.HasAvatar);
                Assert.Equal("Change Photo...", profileLightVm.FormAvatarActionLabel);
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
            await Task.Delay(200);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            Assert.Equal(ThemeVariant.Dark, Application.Current?.ActualThemeVariant);

            // Verify hovering active Dark ThemeSwitcher button keeps dark foreground (#09090B) on bright silver background (never white-on-white!)
            var headerSwitcher = window.GetVisualDescendants().OfType<ThemeSwitcher>().FirstOrDefault();
            Assert.NotNull(headerSwitcher);
            var darkSegBtn = headerSwitcher.FindControl<Button>("DarkButton");
            Assert.NotNull(darkSegBtn);
            Assert.Contains("active", darkSegBtn.Classes);
            ((IPseudoClasses)darkSegBtn.Classes).Add(":pointerover");
            Dispatcher.UIThread.RunJobs();
            var segPresenter = darkSegBtn.GetVisualDescendants().OfType<ContentPresenter>().FirstOrDefault();
            Assert.NotNull(segPresenter);
            var segHoverFg = Assert.IsAssignableFrom<ISolidColorBrush>(segPresenter.Foreground);
            Assert.Equal(Color.Parse("#09090B"), segHoverFg.Color);
            ((IPseudoClasses)darkSegBtn.Classes).Remove(":pointerover");
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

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
                else if (mainVm.CurrentPage is RoutineViewModel rVm)
                {
                    rVm.InitializationTask.GetAwaiter().GetResult();
                }
                else if (mainVm.CurrentPage is AttendanceViewModel aVm)
                {
                    aVm.InitializationTask.GetAwaiter().GetResult();
                }
                else if (mainVm.CurrentPage is AssignmentsViewModel asgnVm)
                {
                    asgnVm.InitializationTask.GetAwaiter().GetResult();
                }
                else if (mainVm.CurrentPage is ExamsViewModel exVm)
                {
                    exVm.InitializationTask.GetAwaiter().GetResult();
                }
                else if (mainVm.CurrentPage is NotesViewModel nVm)
                {
                    nVm.InitializationTask.GetAwaiter().GetResult();
                }
                else if (mainVm.CurrentPage is StudyPlannerViewModel spVm)
                {
                    spVm.InitializationTask.GetAwaiter().GetResult();
                }
                else if (mainVm.CurrentPage is DashboardViewModel dVm)
                {
                    dVm.InitializationTask.GetAwaiter().GetResult();
                }

                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Assert.Equal(section, mainVm.CurrentSection);
                Assert.NotNull(mainVm.CurrentPage);

                if (section == AppSection.Routine)
                {
                    SaveFrame(window, Path.Combine(ScreenshotsDir, "routine-dark.png"));
                }
                else if (section == AppSection.Attendance)
                {
                    SaveFrame(window, Path.Combine(ScreenshotsDir, "attendance-dark.png"));
                }
                else if (section == AppSection.Assignments)
                {
                    SaveFrame(window, Path.Combine(ScreenshotsDir, "assignments-dark.png"));
                }
                else if (section == AppSection.Exams)
                {
                    SaveFrame(window, Path.Combine(ScreenshotsDir, "exams-dark.png"));
                }
                else if (section == AppSection.Notes)
                {
                    SaveFrame(window, Path.Combine(ScreenshotsDir, "notes-dark.png"));
                }
                else if (section == AppSection.StudyPlanner)
                {
                    SaveFrame(window, Path.Combine(ScreenshotsDir, "study-planner-dark.png"));
                }
                else if (section == AppSection.Courses)
                {
                    var addCoursePrimaryBtn = window.GetVisualDescendants()
                        .OfType<Button>()
                        .FirstOrDefault(b => b.IsEffectivelyVisible && b.Classes.Contains("primary-btn"));
                    Assert.NotNull(addCoursePrimaryBtn);
                    ((IPseudoClasses)addCoursePrimaryBtn.Classes).Add(":pointerover");
                    Dispatcher.UIThread.RunJobs();
                    var primaryPresenter = addCoursePrimaryBtn.GetVisualDescendants().OfType<ContentPresenter>().FirstOrDefault();
                    Assert.NotNull(primaryPresenter);
                    var primaryHoverFg = Assert.IsAssignableFrom<ISolidColorBrush>(primaryPresenter.Foreground);
                    Assert.Equal(Color.Parse("#09090B"), primaryHoverFg.Color);
                    ((IPseudoClasses)addCoursePrimaryBtn.Classes).Remove(":pointerover");
                    Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();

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

                    // Showcase ShareBox themes across Settings & Dashboard, then restore Obsidian Dark
                    themeService.SetColorTheme(AppColorTheme.RoyalIndigo);
                    themeService.SetTheme(AppThemeMode.Dark);
                    Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();
                    SaveFrame(window, Path.Combine(ScreenshotsDir, "theme-royal-indigo-settings-dark.png"));

                    themeService.SetColorTheme(AppColorTheme.SunsetGlow);
                    themeService.SetTheme(AppThemeMode.Light);
                    Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();
                    SaveFrame(window, Path.Combine(ScreenshotsDir, "theme-sunset-glow-light.png"));

                    mainVm.NavigateCommand.Execute(AppSection.Dashboard);
                    if (mainVm.CurrentPage is DashboardViewModel themeDashVm)
                    {
                        await themeDashVm.InitializationTask;
                    }

                    themeService.SetColorTheme(AppColorTheme.EmeraldLuxe);
                    themeService.SetTheme(AppThemeMode.Light);
                    Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();
                    SaveFrame(window, Path.Combine(ScreenshotsDir, "theme-emerald-luxe-light.png"));

                    themeService.SetColorTheme(AppColorTheme.MidnightPurple);
                    themeService.SetTheme(AppThemeMode.Dark);
                    Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();
                    SaveFrame(window, Path.Combine(ScreenshotsDir, "theme-midnight-purple-dark.png"));

                    // Showcase Glassmorphism Dashboard (Light & Dark) and Settings Studio with seeded workspace + avatar
                    themeService.SetColorTheme(AppColorTheme.RoyalIndigo);
                    themeService.SetTheme(AppThemeMode.Light);
                    themeService.SetGlassSettings(new GlassThemeSettings(
                        IsEnabled: true,
                        BackdropKind: GlassBackdropKind.AuroraPrism,
                        BlurRadius: 14.0,
                        SurfaceOpacity: 0.32,
                        BackdropClarity: 1.08));
                    await WaitForGlassBackdropAsync(window);
                    SaveFrame(window, Path.Combine(ScreenshotsDir, "glass-dashboard-light.png"));

                    themeService.SetColorTheme(AppColorTheme.ArcticTeal);
                    themeService.SetTheme(AppThemeMode.Dark);
                    themeService.SetGlassSettings(new GlassThemeSettings(
                        IsEnabled: true,
                        BackdropKind: GlassBackdropKind.EmeraldBotanical,
                        BlurRadius: 14.0,
                        SurfaceOpacity: 0.32,
                        BackdropClarity: 1.12));
                    await WaitForGlassBackdropAsync(window);
                    SaveFrame(window, Path.Combine(ScreenshotsDir, "glass-dashboard-dark.png"));

                    mainVm.NavigateCommand.Execute(AppSection.Settings);
                    Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();
                    var glassSettingsScroll = window
                        .GetVisualDescendants()
                        .OfType<PageContainer>()
                        .SelectMany(pc => pc.GetVisualDescendants().OfType<ScrollViewer>())
                        .FirstOrDefault();
                    if (glassSettingsScroll is not null)
                    {
                        glassSettingsScroll.Offset = new Vector(0, 560);
                    }
                    await WaitForGlassBackdropAsync(window);
                    SaveFrame(window, Path.Combine(ScreenshotsDir, "glass-studio-dark.png"));

                    themeService.SetGlassSettings(GlassThemeSettings.Default);
                    themeService.SetColorTheme(AppColorTheme.Obsidian);
                    themeService.SetTheme(AppThemeMode.Dark);
                    Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();
                }
            }

            // Capture focused real-time cross-module Global Search overlay cleanly in Dark theme
            mainVm.NavigateCommand.Execute(AppSection.Dashboard);
            if (mainVm.CurrentPage is DashboardViewModel dashAfterSettingsVm)
            {
                await dashAfterSettingsVm.InitializationTask;
            }
            var headerSearchInput = window
                .GetVisualDescendants()
                .OfType<SearchField>()
                .Select(sf => sf.FindControl<TextBox>("SearchTextBox"))
                .FirstOrDefault(tb => tb is not null);
            headerSearchInput?.Focus();
            mainVm.GlobalSearchText = "CSE";
            await mainVm.PendingGlobalSearchTask;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            Assert.True(mainVm.ShowGlobalSearchOverlay);
            Assert.True(mainVm.HasGlobalSearchResults);
            SaveFrame(window, Path.Combine(ScreenshotsDir, "global-search-dark.png"));
            mainVm.ClearGlobalSearchCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();

            // Verify Student Profile Edit Form rendering cleanly in Light theme as well
            themeService.SetTheme(AppThemeMode.Light);
            await Task.Delay(200);
            mainVm.NavigateCommand.Execute(AppSection.Profile);
            if (mainVm.CurrentPage is ProfileViewModel profileFormVm)
            {
                profileFormVm.InitializationTask.GetAwaiter().GetResult();
                profileFormVm.BeginEdit();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                SaveFrame(window, Path.Combine(ScreenshotsDir, "profile-form-light.png"));
            }

            // 4. Verify minimum MacBook resize handling + OS System sync live switch
            window.Width = 920;
            window.Height = 600;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            using var resizedFrame = window.CaptureRenderedFrame();
            Assert.NotNull(resizedFrame);

            // Verify Logout -> Sign In Dark screen capture cleanly
            themeService.SetTheme(AppThemeMode.Dark);
            mainVm.LogoutCommand.Execute(null);
            mainVm.AuthInitializationTask.GetAwaiter().GetResult();
            await Task.Delay(200);
            Assert.False(mainVm.IsAuthenticated);
            Assert.Equal(AuthMode.Login, mainVm.AuthViewModel.Mode);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            SaveFrame(window, Path.Combine(ScreenshotsDir, "auth-login-dark.png"));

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

    private static byte[] CreateSampleAvatarPng()
    {
        using var rtb = new RenderTargetBitmap(new PixelSize(128, 128), new Vector(96, 96));
        using (var ctx = rtb.CreateDrawingContext())
        {
            ctx.FillRectangle(new SolidColorBrush(Color.Parse("#18181B")), new Rect(0, 0, 128, 128));
            ctx.DrawEllipse(new SolidColorBrush(Color.Parse("#E4E4E7")), null, new Point(64, 48), 22, 22);
            ctx.DrawEllipse(new SolidColorBrush(Color.Parse("#D4D4D8")), null, new Point(64, 114), 40, 32);
        }

        using var ms = new MemoryStream();
        rtb.Save(ms, PngBitmapEncoderOptions.Default);
        return ms.ToArray();
    }

    [AvaloniaFact]
    public async Task FeedbackBanner_AutoDismissesSuccessAfterDelay_AndKeepsErrorVisible()
    {
        string? activeMessage = null;
        var banner = new FeedbackBanner
        {
            AutoDismissDelay = TimeSpan.FromMilliseconds(50),
            DismissCommand = new RelayCommand(() => activeMessage = null)
        };

        var hostWindow = new Window
        {
            Width = 480,
            Height = 160,
            Content = banner
        };

        hostWindow.Show();
        Dispatcher.UIThread.RunJobs();

        // 1. Default auto-dismiss delay starts at 2 seconds cleanly
        Assert.Equal(TimeSpan.FromSeconds(2), new FeedbackBanner().AutoDismissDelay);

        // 2. Success notification triggers DismissCommand automatically after delay
        activeMessage = "Student profile for NISHAN updated.";
        banner.Tone = SemanticTone.Success;
        banner.Message = activeMessage;
        Dispatcher.UIThread.RunJobs();
        Assert.True(banner.FindControl<Border>("BannerRoot")?.IsVisible);

        await Task.Delay(140);
        Dispatcher.UIThread.RunJobs();
        banner.Message = activeMessage;
        Dispatcher.UIThread.RunJobs();

        Assert.Null(activeMessage);
        Assert.False(banner.FindControl<Border>("BannerRoot")?.IsVisible);

        // 3. Error / Danger banners must remain visible until manually fixed or dismissed
        activeMessage = "Invalid email format.";
        banner.Tone = SemanticTone.Danger;
        banner.Message = activeMessage;
        Dispatcher.UIThread.RunJobs();

        await Task.Delay(140);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Invalid email format.", activeMessage);
        Assert.True(banner.FindControl<Border>("BannerRoot")?.IsVisible);

        hostWindow.Close();
    }

    [AvaloniaFact]
    public async Task ObsidianTheme_ChoiceSelectionHoverAndBrandIcon_MaintainHighContrastInBothThemes()
    {
        var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var lightDoc = System.Xml.Linq.XDocument.Load(Path.Combine(repoRoot, "CampusMate", "Styles", "Themes", "ObsidianLight.axaml"));
        var darkDoc = System.Xml.Linq.XDocument.Load(Path.Combine(repoRoot, "CampusMate", "Styles", "Themes", "ObsidianDark.axaml"));
        var keyAttr = System.Xml.Linq.XName.Get("Key", "http://schemas.microsoft.com/winfx/2006/xaml");
        var lightKeys = lightDoc.Descendants().Select(e => e.Attribute(keyAttr)?.Value).Where(v => v is not null).ToHashSet();
        var darkKeys = darkDoc.Descendants().Select(e => e.Attribute(keyAttr)?.Value).Where(v => v is not null).ToHashSet();
        Assert.Equal(lightKeys, darkKeys);

        var tempDbPath = Path.Combine(Path.GetTempPath(), "CampusMateTests", $"theme_hover_{Guid.NewGuid():N}.db");
        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, tempDbPath);
        using var provider = services.BuildServiceProvider();

        try
        {
            await provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();
            var themeService = provider.GetRequiredService<IThemeService>();
            themeService.SetTheme(AppThemeMode.Light);

            var mainVm = provider.GetRequiredService<MainViewModel>();
            await mainVm.AuthInitializationTask;

            var window = new MainWindow { DataContext = mainVm };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            // 1. AuthView brand-mark renders Titanium Obsidian bitmap artwork
            var authBrandImg = window.GetVisualDescendants()
                .OfType<Border>()
                .Where(b => b.Classes.Contains("brand-mark"))
                .SelectMany(b => b.GetVisualDescendants().OfType<Image>())
                .FirstOrDefault();
            Assert.NotNull(authBrandImg);
            var authBitmap = Assert.IsAssignableFrom<Bitmap>(authBrandImg.Source);
            Assert.True(authBitmap.PixelSize.Width >= 128);

            // Register and enter main shell
            mainVm.AuthViewModel.FullNameInput = "Nishan Theme Test";
            mainVm.AuthViewModel.StudentIdInput = "23-53919-9";
            mainVm.AuthViewModel.EmailInput = "23-53919-9@student.aiub.edu";
            mainVm.AuthViewModel.DepartmentInput = "CSE";
            mainVm.AuthViewModel.UniversityInput = "AIUB";
            mainVm.AuthViewModel.SemesterInput = "Fall 2026";
            mainVm.AuthViewModel.PasswordInput = "Campus2026";
            mainVm.AuthViewModel.ConfirmPasswordInput = "Campus2026";
            await ((IAsyncRelayCommand)mainVm.AuthViewModel.SubmitRegistrationCommand).ExecuteAsync(null);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            // 2. MainWindow sidebar brand-mark renders Titanium Obsidian bitmap artwork
            var shellBrandImg = window.GetVisualDescendants()
                .OfType<Border>()
                .Where(b => b.Classes.Contains("brand-mark") && b.IsEffectivelyVisible)
                .SelectMany(b => b.GetVisualDescendants().OfType<Image>())
                .FirstOrDefault();
            Assert.NotNull(shellBrandImg);
            var shellBitmap = Assert.IsAssignableFrom<Bitmap>(shellBrandImg.Source);
            Assert.True(shellBitmap.PixelSize.Width >= 128);

            // 3. Navigate to Notes & verify cm-choice-btn active, semantic, and hover colors in Light + Dark
            mainVm.NavigateCommand.Execute(AppSection.Notes);
            if (mainVm.CurrentPage is NotesViewModel notesVm)
            {
                await notesVm.InitializationTask;
            }
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            async Task AssertNotesAndCardContrastAsync(bool isDark)
            {
                var allNotesBtn = window.GetVisualDescendants().OfType<Button>()
                    .First(b => b.IsEffectivelyVisible && b.Classes.Contains("cm-choice-btn") && Equals(b.Content, "All Notes"));
                var pinnedBtn = window.GetVisualDescendants().OfType<Button>()
                    .First(b => b.IsEffectivelyVisible && b.Classes.Contains("cm-choice-btn") && Equals(b.Content, "Pinned Only"));
                Assert.Contains("active-primary", allNotesBtn.Classes);

                var activePresenter = allNotesBtn.GetVisualDescendants().OfType<ContentPresenter>().First();
                var inactivePresenter = pinnedBtn.GetVisualDescendants().OfType<ContentPresenter>().First();
                var activeBg = Assert.IsAssignableFrom<ISolidColorBrush>(activePresenter.Background).Color;
                var activeFg = Assert.IsAssignableFrom<ISolidColorBrush>(activePresenter.Foreground).Color;
                var inactiveBg = Assert.IsAssignableFrom<ISolidColorBrush>(inactivePresenter.Background).Color;

                Assert.Equal(Color.Parse(isDark ? "#E4E4E7" : "#18181B"), activeBg);
                Assert.Equal(Color.Parse(isDark ? "#09090B" : "#FFFFFF"), activeFg);
                Assert.NotEqual(activeBg, inactiveBg);

                ((IPseudoClasses)pinnedBtn.Classes).Add(":pointerover");
                await Task.Delay(200);
                AvaloniaHeadlessPlatform.ForceRenderTimerTick(15);
                Dispatcher.UIThread.RunJobs();
                var hoverBg = Assert.IsAssignableFrom<ISolidColorBrush>(inactivePresenter.Background).Color;
                var hoverBorder = Assert.IsAssignableFrom<ISolidColorBrush>(inactivePresenter.BorderBrush).Color;
                Assert.Equal(Color.Parse(isDark ? "#26262F" : "#EAEAEF"), hoverBg);
                Assert.Equal(Color.Parse(isDark ? "#A1A1AA" : "#52525B"), hoverBorder);
                ((IPseudoClasses)pinnedBtn.Classes).Remove(":pointerover");
                await Task.Delay(200);
                AvaloniaHeadlessPlatform.ForceRenderTimerTick(15);
                Dispatcher.UIThread.RunJobs();

                pinnedBtn.Command?.Execute(pinnedBtn.CommandParameter);
                Dispatcher.UIThread.RunJobs();
                Assert.Contains("active-warning", pinnedBtn.Classes);
                var pinnedActiveBg = Assert.IsAssignableFrom<ISolidColorBrush>(inactivePresenter.Background).Color;
                var pinnedActiveFg = Assert.IsAssignableFrom<ISolidColorBrush>(inactivePresenter.Foreground).Color;
                Assert.Equal(Color.Parse(isDark ? "#FBBF24" : "#B45309"), pinnedActiveBg);
                Assert.Equal(Color.Parse(isDark ? "#09090B" : "#FFFFFF"), pinnedActiveFg);
                allNotesBtn.Command?.Execute(allNotesBtn.CommandParameter);
                Dispatcher.UIThread.RunJobs();

                var sampleCard = window.GetVisualDescendants().OfType<Border>()
                    .First(b => b.IsEffectivelyVisible && b.Classes.Contains("cm-card"));
                var restCardBg = Assert.IsAssignableFrom<ISolidColorBrush>(sampleCard.Background).Color;
                ((IPseudoClasses)sampleCard.Classes).Add(":pointerover");
                await Task.Delay(200);
                AvaloniaHeadlessPlatform.ForceRenderTimerTick(15);
                Dispatcher.UIThread.RunJobs();
                var hoverCardBg = Assert.IsAssignableFrom<ISolidColorBrush>(sampleCard.Background).Color;
                var hoverCardBorder = Assert.IsAssignableFrom<ISolidColorBrush>(sampleCard.BorderBrush).Color;
                Assert.NotEqual(restCardBg, hoverCardBg);
                Assert.Equal(Color.Parse(isDark ? "#18181D" : "#F9F9FB"), hoverCardBg);
                Assert.Equal(Color.Parse(isDark ? "#90909C" : "#62626D"), hoverCardBorder);
                ((IPseudoClasses)sampleCard.Classes).Remove(":pointerover");
                await Task.Delay(200);
                AvaloniaHeadlessPlatform.ForceRenderTimerTick(15);
                Dispatcher.UIThread.RunJobs();
            }

            await AssertNotesAndCardContrastAsync(isDark: false);
            themeService.SetTheme(AppThemeMode.Dark);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            await AssertNotesAndCardContrastAsync(isDark: true);

            // 4. Verify Study Planner selected TODAY card keeps all child TextBlocks readable in Dark & Light
            mainVm.NavigateCommand.Execute(AppSection.StudyPlanner);
            if (mainVm.CurrentPage is StudyPlannerViewModel plannerVm)
            {
                await plannerVm.InitializationTask;
            }
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            void AssertPlannerDayCardContrast(bool isDark)
            {
                var selectedDayBtn = window.GetVisualDescendants().OfType<Button>()
                    .First(b => b.IsEffectivelyVisible && b.Classes.Contains("cm-choice-btn") && b.Classes.Contains("active-primary"));
                var expectedFg = Color.Parse(isDark ? "#09090B" : "#FFFFFF");
                var dayTexts = selectedDayBtn.GetVisualDescendants().OfType<TextBlock>()
                    .Where(t => t.Classes.Contains("field-label") || t.Classes.Contains("body-text") || t.Classes.Contains("meta-text"))
                    .ToList();
                Assert.NotEmpty(dayTexts);
                Assert.All(dayTexts, tb =>
                    Assert.Equal(expectedFg, Assert.IsAssignableFrom<ISolidColorBrush>(tb.Foreground).Color));
            }

            AssertPlannerDayCardContrast(isDark: true);
            themeService.SetTheme(AppThemeMode.Light);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            AssertPlannerDayCardContrast(isDark: false);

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

    [AvaloniaFact]
    public async Task AppInitializeDesktopShellAsync_And_StudyPlannerKeyboardNavigation_WorkCleanly()
    {
        var ct = TestContext.Current.CancellationToken;
        var tempDbPath = Path.Combine(
            Path.GetTempPath(),
            "CampusMateTests",
            $"shell_async_ui_{Guid.NewGuid():N}.db");
        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, tempDbPath);
        await using var provider = services.BuildServiceProvider();

        try
        {
            var window = new MainWindow();
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            // While DataContext is null, Obsidian startup splash is visible
            var splashPanel = window.FindControl<Control>("StartupLoadingPanel");
            Assert.NotNull(splashPanel);
            Assert.True(splashPanel.IsVisible);

            // Async initialization keeps splash visible for the default 2-second minimum window,
            // then attaches MainViewModel off-thread & hides splash cleanly.
            Assert.Equal(TimeSpan.FromSeconds(2), App.DefaultMinimumStartupSplashDuration);
            var elapsed = System.Diagnostics.Stopwatch.StartNew();
            var initTask = App.InitializeDesktopShellAsync(
                window,
                provider,
                checkUpdatesOnLaunch: false,
                cancellationToken: ct);
            await Task.Delay(300, ct);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            Assert.True(splashPanel.IsVisible);
            Assert.Null(window.DataContext);

            await initTask;
            elapsed.Stop();
            Assert.True(elapsed.Elapsed >= TimeSpan.FromMilliseconds(1850));
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var mainVm = Assert.IsType<MainViewModel>(window.DataContext);
            Assert.False(splashPanel.IsVisible);
            await mainVm.AuthInitializationTask;
            Assert.Equal(AuthMode.Register, mainVm.AuthViewModel.Mode);

            // Register and inspect Study Planner strip keyboard navigation
            mainVm.AuthViewModel.FullNameInput = "Nishan Keyboard Tester";
            mainVm.AuthViewModel.StudentIdInput = "23-53919-9";
            mainVm.AuthViewModel.EmailInput = "23-53919-9@student.aiub.edu";
            mainVm.AuthViewModel.DepartmentInput = "CSE";
            mainVm.AuthViewModel.UniversityInput = "AIUB";
            mainVm.AuthViewModel.SemesterInput = "Fall 2026";
            mainVm.AuthViewModel.PasswordInput = "Campus@123";
            mainVm.AuthViewModel.ConfirmPasswordInput = "Campus@123";
            Assert.True(await mainVm.AuthViewModel.SubmitRegistrationAsync(ct));
            Assert.True(mainVm.IsAuthenticated);

            mainVm.NavigateCommand.Execute(AppSection.StudyPlanner);
            var plannerVm = Assert.IsType<StudyPlannerViewModel>(mainVm.CurrentPage);
            await plannerVm.InitializationTask;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var strip = window.GetVisualDescendants()
                .OfType<Control>()
                .FirstOrDefault(c => c.Name == "WeeklyDaysStrip");
            Assert.NotNull(strip);

            var weekMonday = plannerVm.CurrentWeekStartMonday;
            strip.RaiseEvent(new KeyEventArgs
            {
                RoutedEvent = InputElement.KeyDownEvent,
                Key = Key.End,
                KeyModifiers = KeyModifiers.None,
                Source = strip
            });
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(weekMonday.AddDays(6), plannerVm.SelectedDayDate);

            strip.RaiseEvent(new KeyEventArgs
            {
                RoutedEvent = InputElement.KeyDownEvent,
                Key = Key.Home,
                KeyModifiers = KeyModifiers.None,
                Source = strip
            });
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(weekMonday, plannerVm.SelectedDayDate);

            strip.RaiseEvent(new KeyEventArgs
            {
                RoutedEvent = InputElement.KeyDownEvent,
                Key = Key.Right,
                KeyModifiers = KeyModifiers.None,
                Source = strip
            });
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(weekMonday.AddDays(1), plannerVm.SelectedDayDate);

            strip.RaiseEvent(new KeyEventArgs
            {
                RoutedEvent = InputElement.KeyDownEvent,
                Key = Key.Left,
                KeyModifiers = KeyModifiers.None,
                Source = strip
            });
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(weekMonday, plannerVm.SelectedDayDate);

            window.Close();
        }
        finally
        {
            var dir = Path.GetDirectoryName(tempDbPath);
            if (dir is not null && Directory.Exists(dir))
            {
                foreach (var file in Directory.GetFiles(dir, $"{Path.GetFileName(tempDbPath)}*"))
                {
                    try { File.Delete(file); } catch { /* ignore temp cleanup races */ }
                }
            }
        }
    }

    [AvaloniaFact]
    public async Task AppHeaderAndSettingsView_RenderUpdatePillAndCardCleanly_WithoutNetwork()
    {
        var ct = TestContext.Current.CancellationToken;
        var tempDbPath = Path.Combine(
            Path.GetTempPath(),
            "CampusMateTests",
            $"update_ui_{Guid.NewGuid():N}.db");

        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, tempDbPath);

        const string releaseJson = """
        {
          "tag_name": "v2.0.0",
          "name": "CampusMate v2.0.0",
          "html_url": "https://github.com/ta-syn/CampusMate/releases/tag/v2.0.0",
          "draft": false,
          "body": "- Added release update checker",
          "assets": [
            {
              "name": "CampusMate-2.0.0-osx-arm64.dmg",
              "state": "uploaded",
              "browser_download_url": "https://github.com/ta-syn/CampusMate/releases/download/v2.0.0/CampusMate-2.0.0-osx-arm64.dmg"
            },
            {
              "name": "CampusMate-2.0.0-win-x64-setup.exe",
              "state": "uploaded",
              "browser_download_url": "https://github.com/ta-syn/CampusMate/releases/download/v2.0.0/CampusMate-2.0.0-win-x64-setup.exe"
            }
          ]
        }
        """;

        using var fakeHandler = new InlineHttpMessageHandler(releaseJson);
        services.AddSingleton<IAppUpdateService>(provider =>
            new AppUpdateService(provider.GetRequiredService<IAppInfoService>(), fakeHandler));

        await using var provider = services.BuildServiceProvider();
        try
        {
            await provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync(ct);

            var auth = provider.GetRequiredService<IAuthService>();
            await auth.RegisterAsync(new RegisterStudentInput(
                FullName: "Update UI Student",
                StudentId: "24-20002-1",
                Email: "24-20002-1@student.aiub.edu",
                Department: "CSE",
                University: "AIUB",
                Semester: "Fall 2026",
                Password: "Password@123",
                ConfirmPassword: "Password@123"), ct);

            var mainVm = provider.GetRequiredService<MainViewModel>();
            var window = new MainWindow { DataContext = mainVm };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var headerUpdateBtn = window.GetVisualDescendants().OfType<Button>()
                .FirstOrDefault(b => Avalonia.Automation.AutomationProperties.GetName(b) == "Application Update Available");
            Assert.NotNull(headerUpdateBtn);
            Assert.False(headerUpdateBtn.IsVisible);

            await mainVm.CheckStartupUpdatesIfEnabledAsync(ct);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.True(headerUpdateBtn.IsVisible);

            mainVm.OpenUpdatesSettingsCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var checkBtn = window.GetVisualDescendants().OfType<Button>()
                .FirstOrDefault(b => Avalonia.Automation.AutomationProperties.GetName(b) == "Check for CampusMate Updates");
            var downloadBtn = window.GetVisualDescendants().OfType<Button>()
                .FirstOrDefault(b => Avalonia.Automation.AutomationProperties.GetName(b) == "Download Latest CampusMate Update");
            var autoCheckBox = window.GetVisualDescendants().OfType<CheckBox>()
                .FirstOrDefault(c => Avalonia.Automation.AutomationProperties.GetName(c) == "Automatically check for updates on launch");

            Assert.NotNull(checkBtn);
            Assert.NotNull(downloadBtn);
            Assert.NotNull(autoCheckBox);
            Assert.True(downloadBtn.IsVisible);
            Assert.True(autoCheckBox.IsChecked);
            Assert.True(RefreshSpinBehavior.GetEnableOnClick(checkBtn));

            // Switch to Dashboard and verify Refresh spin trigger + Synced timestamp update
            mainVm.NavigateCommand.Execute(AppSection.Dashboard);
            var dashboardVm = Assert.IsType<DashboardViewModel>(mainVm.CurrentPage);
            await dashboardVm.InitializationTask;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.StartsWith("Synced ·", dashboardVm.LastRefreshedText, StringComparison.Ordinal);

            var dashRefreshBtn = window.GetVisualDescendants().OfType<Button>()
                .FirstOrDefault(b => Avalonia.Automation.AutomationProperties.GetName(b) == "Refresh dashboard");
            Assert.NotNull(dashRefreshBtn);
            Assert.True(RefreshSpinBehavior.GetEnableOnClick(dashRefreshBtn));
            var beforeSpins = RefreshSpinBehavior.GetSpinCount(dashRefreshBtn);

            dashRefreshBtn.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(beforeSpins + 1, RefreshSpinBehavior.GetSpinCount(dashRefreshBtn));
            Assert.Equal(2.0, RefreshSpinBehavior.MinimumClickSpinSeconds);
            Assert.True(RefreshSpinBehavior.HasMinimumClickSpinRemaining(dashRefreshBtn));
            Assert.True(RefreshSpinBehavior.IsSpinningActive(dashRefreshBtn));

            // Fast SQLite refresh flipping KeepSpinning true->false in milliseconds must keep spinning for the 2s visual window
            RefreshSpinBehavior.SetKeepSpinning(dashRefreshBtn, true);
            RefreshSpinBehavior.SetKeepSpinning(dashRefreshBtn, false);
            Dispatcher.UIThread.RunJobs();
            Assert.True(RefreshSpinBehavior.HasMinimumClickSpinRemaining(dashRefreshBtn));
            Assert.True(RefreshSpinBehavior.IsSpinningActive(dashRefreshBtn));

            var dashIcon = dashRefreshBtn.GetVisualDescendants().OfType<PathIcon>().FirstOrDefault();
            Assert.NotNull(dashIcon);
            Assert.IsType<RotateTransform>(dashIcon.RenderTransform);

            // Navigating away detaches the button cleanly and stops the active spin timer
            mainVm.OpenUpdatesSettingsCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            Assert.False(RefreshSpinBehavior.IsSpinningActive(dashRefreshBtn));
            var settingsRefreshBtn = window.GetVisualDescendants().OfType<Button>()
                .FirstOrDefault(b => Avalonia.Automation.AutomationProperties.GetName(b) == "Check for CampusMate Updates");
            Assert.NotNull(settingsRefreshBtn);
            var settingsSpinsBefore = RefreshSpinBehavior.GetSpinCount(settingsRefreshBtn);
            RefreshSpinBehavior.SetKeepSpinning(settingsRefreshBtn, true);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(settingsSpinsBefore + 1, RefreshSpinBehavior.GetSpinCount(settingsRefreshBtn));
            Assert.True(RefreshSpinBehavior.IsSpinningActive(settingsRefreshBtn));
            RefreshSpinBehavior.SetKeepSpinning(settingsRefreshBtn, false);
            Dispatcher.UIThread.RunJobs();
            Assert.False(RefreshSpinBehavior.IsSpinningActive(settingsRefreshBtn));
            var settingsIcon = settingsRefreshBtn.GetVisualDescendants().OfType<PathIcon>().FirstOrDefault();
            Assert.NotNull(settingsIcon);
            Assert.Equal(0d, Assert.IsType<RotateTransform>(settingsIcon.RenderTransform).Angle);

            window.Close();
        }
        finally
        {
            var dir = Path.GetDirectoryName(tempDbPath);
            if (dir is not null && Directory.Exists(dir))
            {
                foreach (var file in Directory.GetFiles(dir, $"{Path.GetFileName(tempDbPath)}*"))
                {
                    try { File.Delete(file); } catch { /* ignore temp cleanup races */ }
                }
            }
        }
    }

    [AvaloniaFact]
    public void ConfirmationDialog_DismissesOnEscapeAndBackdropClick_AndAttendanceProgressAppliesDangerTone()
    {
        var cancelClicks = 0;
        var dialog = new ConfirmationDialog
        {
            IsOpen = true,
            Title = "Delete Record",
            Message = "Proceed?",
            CancelCommand = new CommunityToolkit.Mvvm.Input.RelayCommand(() => cancelClicks++)
        };

        var card = new AttendanceSummaryCard
        {
            CourseCode = "CSE 401",
            CourseName = "Compilers",
            PercentageDisplay = "50%",
            ProgressValue = 50,
            StatusTone = SemanticTone.Danger
        };

        var window = new Window
        {
            Width = 800,
            Height = 600,
            Content = new StackPanel
            {
                Children = { card, dialog }
            }
        };

        window.Show();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();

        // Danger ProgressBar receives distinct tone-danger class (not warning amber)
        var progressBar = card.GetVisualDescendants().OfType<ProgressBar>().Single();
        Assert.Contains("tone-danger", progressBar.Classes);
        Assert.DoesNotContain("tone-warning", progressBar.Classes);

        // Escape dismisses open ConfirmationDialog
        dialog.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = Key.Escape
        });
        Assert.Equal(1, cancelClicks);

        // RefreshSpinBehavior starts spinning upon visual tree attach when KeepSpinning was already true
        var refreshBtn = new Button
        {
            Content = new PathIcon()
        };
        RefreshSpinBehavior.SetKeepSpinning(refreshBtn, true);
        Assert.Equal(0, RefreshSpinBehavior.GetSpinCount(refreshBtn));

        ((StackPanel)window.Content).Children.Add(refreshBtn);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(1, RefreshSpinBehavior.GetSpinCount(refreshBtn));
        Assert.True(RefreshSpinBehavior.IsSpinningActive(refreshBtn));

        RefreshSpinBehavior.SetKeepSpinning(refreshBtn, false);
        Dispatcher.UIThread.RunJobs();
        Assert.False(RefreshSpinBehavior.IsSpinningActive(refreshBtn));
        var detachedIcon = refreshBtn.GetVisualDescendants().OfType<PathIcon>().Single();
        Assert.Equal(0d, Assert.IsType<RotateTransform>(detachedIcon.RenderTransform).Angle);
        window.Close();
    }

    [AvaloniaFact]
    public void SmoothScrollBehavior_InterpolatesCoarseWheelAndStopsOnDetach()
    {
        var scroller = new ScrollViewer
        {
            Width = 320,
            Height = 200,
            Content = new Border
            {
                Width = 300,
                Height = 1400
            }
        };
        SmoothScrollBehavior.SetEnable(scroller, true);

        var window = new Window
        {
            Width = 400,
            Height = 300,
            Content = scroller
        };

        window.Show();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();

        var wheelDown = new PointerWheelEventArgs(
            scroller,
            new Pointer(1, PointerType.Mouse, isPrimary: true),
            window,
            new Point(100, 100),
            timestamp: 1,
            new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other),
            KeyModifiers.None,
            new Vector(0, -1));

        scroller.RaiseEvent(wheelDown);
        Assert.True(wheelDown.Handled);
        Assert.True(SmoothScrollBehavior.IsAnimating(scroller));

        // Detaching from visual tree clears any running scroll timer immediately
        window.Content = null;
        Dispatcher.UIThread.RunJobs();
        Assert.False(SmoothScrollBehavior.IsAnimating(scroller));
        window.Close();
    }

    private static async Task WaitForGlassBackdropAsync(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        await Task.Delay(340);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    private sealed class InlineHttpMessageHandler(string jsonBody) : System.Net.Http.HttpMessageHandler
    {
        protected override Task<System.Net.Http.HttpResponseMessage> SendAsync(
            System.Net.Http.HttpRequestMessage request,
            System.Threading.CancellationToken cancellationToken) =>
            Task.FromResult(new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new System.Net.Http.StringContent(jsonBody, System.Text.Encoding.UTF8, "application/json")
            });
    }
}

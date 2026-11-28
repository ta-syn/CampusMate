using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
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

            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Directory.CreateDirectory(ScreenshotsDir);
            SaveFrame(window, Path.Combine(ScreenshotsDir, "auth-register-light.png"));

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

            // 1d. Navigate to Light Theme Student Profile with active DB record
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

            // Verify Logout -> Sign In Dark screen capture cleanly
            themeService.SetTheme(AppThemeMode.Dark);
            mainVm.LogoutCommand.Execute(null);
            mainVm.AuthInitializationTask.GetAwaiter().GetResult();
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

    private static void SaveFrame(Window window, string outputPath)
    {
        using var bitmap = window.CaptureRenderedFrame();
        Assert.NotNull(bitmap);
        bitmap.Save(outputPath, PngBitmapEncoderOptions.Default);
        Assert.True(File.Exists(outputPath));
        Assert.True(new FileInfo(outputPath).Length > 10_000);
    }
}

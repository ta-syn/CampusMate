using System;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CampusMate.Data;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using CampusMate.Views;
using CampusMate.Views.Components;
using CampusMate.Views.Routine;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

/// <summary>
/// Phase VIII verification suite covering:
/// - Background system tray / menu bar hide-on-close persistence &amp; dynamic Focus Timer labels
/// - SettingsViewModel MinimizeToTrayOnClose preference toggle
/// - Responsive 920px compact header width sizing in MainViewModel
/// - Elevated FormModalOverlay corner close button behavior in headless Avalonia
/// </summary>
[Collection("AvaloniaUiState")]
public sealed class PhaseEightTrayAndUiPolishTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _tempDbPath;
    private readonly ServiceProvider _provider;

    public PhaseEightTrayAndUiPolishTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CampusMateTests", $"phase8_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _tempDbPath = Path.Combine(_tempDir, "campusmate_p8.db");

        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, _tempDbPath);
        _provider = services.BuildServiceProvider();
        _provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync().GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        _provider.Dispose();
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // Ignore temp cleanup locks on CI.
        }
    }

    [Fact]
    public void DesktopTrayController_EvaluatesCloseBehavior_And_FormatsLiveLabelsCleanly()
    {
        Assert.False(DesktopTrayController.ShouldHideToTrayOnClose(
            explicitExitRequested: false,
            minimizeToTrayEnabled: false,
            WindowCloseReason.WindowClosing));

        Assert.True(DesktopTrayController.ShouldHideToTrayOnClose(
            explicitExitRequested: false,
            minimizeToTrayEnabled: true,
            WindowCloseReason.WindowClosing));

        Assert.False(DesktopTrayController.ShouldHideToTrayOnClose(
            explicitExitRequested: true,
            minimizeToTrayEnabled: true,
            WindowCloseReason.WindowClosing));

        Assert.False(DesktopTrayController.ShouldHideToTrayOnClose(
            explicitExitRequested: false,
            minimizeToTrayEnabled: true,
            WindowCloseReason.ApplicationShutdown));

        var idle = new FocusTimerSnapshot(FocusSessionMode.Focus, FocusTimerState.Idle, 1500, 1500, 0.0, null, null, 0, "25:00", "Focus", false, false, false);
        Assert.Equal("Start 25m Focus Session", DesktopTrayController.FormatFocusMenuLabel(idle));
        Assert.Equal("CampusMate — Offline Academic Workspace", DesktopTrayController.FormatTrayTooltip(idle));

        var running = new FocusTimerSnapshot(FocusSessionMode.Focus, FocusTimerState.Running, 1500, 1122, 0.252, null, null, 0, "18:42", "Focus", true, false, true);
        Assert.Equal("Pause Focus (18:42)", DesktopTrayController.FormatFocusMenuLabel(running));
        Assert.Equal("CampusMate · Focus Running (18:42)", DesktopTrayController.FormatTrayTooltip(running));

        var paused = running with { State = FocusTimerState.Paused, IsRunning = false, IsPaused = true };
        Assert.Equal("Resume Focus (18:42)", DesktopTrayController.FormatFocusMenuLabel(paused));
    }

    [Fact]
    public void SettingsAndPreferences_PersistMinimizeToTray_And_MainViewModelAdaptsTo920Px()
    {
        var prefs = _provider.GetRequiredService<IAppPreferencesService>();
        var settingsVm = _provider.GetRequiredService<SettingsViewModel>();

        Assert.False(settingsVm.MinimizeToTrayOnClose);
        settingsVm.MinimizeToTrayOnClose = true;
        Assert.True(prefs.LoadMinimizeToTrayOnClose());

        var mainVm = _provider.GetRequiredService<MainViewModel>();
        mainVm.UpdateViewportWidth(1280);
        Assert.False(mainVm.IsCompactViewport);
        Assert.Equal(138.0, mainVm.HeaderSearchFieldWidth);
        Assert.Equal(122.0, mainVm.HeaderSemesterWidth);

        mainVm.UpdateViewportWidth(920);
        Assert.True(mainVm.IsCompactViewport);
        Assert.True(mainVm.EffectiveSidebarCollapsed);
        Assert.Equal(124.0, mainVm.HeaderSearchFieldWidth);
        Assert.Equal(110.0, mainVm.HeaderSemesterWidth);
    }

    [AvaloniaFact]
    public void FormModalOverlay_RendersElevatedModalChrome_And_CloseButtonInvokesCancel()
    {
        var cancelled = 0;
        var overlay = new FormModalOverlay
        {
            CancelCommand = new RelayCommand(() => cancelled++),
            ModalContent = new TextBlock { Text = "Elevated Modal Form" },
            IsOpen = true,
            IsBusy = false
        };

        var win = new Window { Content = overlay, Width = 920, Height = 700 };
        win.Show();

        var closeBtn = overlay.GetVisualDescendants()
            .OfType<Button>()
            .FirstOrDefault(b => b.Command is not null);
        Assert.NotNull(closeBtn);

        closeBtn.Command!.Execute(closeBtn.CommandParameter);
        Assert.Equal(1, cancelled);
        win.Close();
    }

    [AvaloniaFact]
    public void ResponsiveShellBehavior_BindsDelayedDataContext_AndTracksViewportAndSidebarToggle()
    {
        var mainVm = _provider.GetRequiredService<MainViewModel>();
        var win = new MainWindow { Width = 1440, Height = 900 };
        win.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        // Assign DataContext after initial Show() (simulating splash-screen -> main shell handoff)
        win.DataContext = mainVm;
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        var grid = win.FindControl<Grid>("AuthenticatedShellGrid");
        Assert.NotNull(grid);

        Assert.False(mainVm.IsCompactViewport);
        Assert.Equal(252.0, grid.ColumnDefinitions[0].Width.Value);

        // Toggle sidebar collapsed at 1440px
        mainVm.ToggleSidebarCommand.Execute(null);
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.True(mainVm.EffectiveSidebarCollapsed);
        Assert.Equal(72.0, grid.ColumnDefinitions[0].Width.Value);

        // Restore sidebar and test breakpoints 1280 -> 1120 -> 1024 -> 920
        mainVm.ToggleSidebarCommand.Execute(null);
        win.Width = 1280;
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.False(mainVm.IsCompactViewport);
        Assert.Equal(252.0, grid.ColumnDefinitions[0].Width.Value);

        win.Width = 1024;
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.True(mainVm.IsCompactViewport);
        Assert.True(mainVm.EffectiveSidebarCollapsed);
        Assert.Equal(72.0, grid.ColumnDefinitions[0].Width.Value);

        win.Width = 920;
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.True(mainVm.IsCompactViewport);
        Assert.Equal(72.0, grid.ColumnDefinitions[0].Width.Value);

        win.Close();
    }

    [AvaloniaFact]
    public void MonthlyCalendarGrid_And_RoutineView_UseThemeAwareChoiceAndBadgeClasses()
    {
        var routineVm = _provider.GetRequiredService<RoutineViewModel>();
        var routineView = new RoutineView { DataContext = routineVm };
        var routineWin = new Window { Content = routineView, Width = 1280, Height = 820 };
        routineWin.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        var modeButtons = routineView.GetVisualDescendants()
            .OfType<Button>()
            .Where(b => b.Classes.Contains("cm-choice-btn"))
            .ToList();
        Assert.True(modeButtons.Count >= 3, "RoutineView should expose Grid, List, and Month cm-choice-btn buttons.");
        Assert.Contains(modeButtons, b => b.Classes.Contains("active-primary"));
        routineWin.Close();

        var selectedDay = new MonthlyCalendarDayCell(
            new DateOnly(2026, 12, 2),
            2,
            IsCurrentMonth: true,
            IsToday: true,
            IsSelected: true,
            Events:
            [
                new MonthlyCalendarEventItem(
                    CalendarEventKind.Exam,
                    "CSE310",
                    "Midterm Exam",
                    "10:00 AM",
                    SemanticTone.Danger,
                    "#2563EB")
            ]);

        var calendar = new MonthlyCalendarGrid
        {
            MonthTitle = "December 2026",
            CalendarDays = [selectedDay],
            SelectedDay = selectedDay
        };
        var calWin = new Window { Content = calendar, Width = 960, Height = 700 };
        calWin.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        var selectedDayButtons = calendar.GetVisualDescendants()
            .OfType<Button>()
            .Where(b => b.Classes.Contains("active-primary"))
            .ToList();
        Assert.Single(selectedDayButtons);

        var badgePills = calendar.GetVisualDescendants()
            .OfType<Border>()
            .Where(b => b.Classes.Contains("cm-badge-pill"))
            .ToList();
        Assert.NotEmpty(badgePills);
        calWin.Close();
    }
}

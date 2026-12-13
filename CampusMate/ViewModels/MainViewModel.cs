using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media;
using CampusMate.Models;
using CampusMate.Services;
using CommunityToolkit.Mvvm.Input;

namespace CampusMate.ViewModels;

/// <summary>
/// Root shell ViewModel coordinating offline authentication gating, grouped sidebar navigation,
/// cross-module global search, active page state, theme switching, and sign-out/lock cleanup.
/// </summary>
public sealed class MainViewModel : BaseViewModel, IDisposable
{
    private readonly INavigationService _navigationService;
    private readonly IAppInfoService _appInfoService;
    private readonly IThemeService _themeService;
    private readonly IAuthService _authService;
    private readonly IGlobalSearchService _globalSearchService;
    private readonly IAppUpdateService? _appUpdateService;
    private readonly IAppPreferencesService? _preferencesService;
    private readonly ISemesterService? _semesterService;
    private readonly IFocusTimerService? _focusTimerService;
    private readonly IReminderSchedulerService? _reminderSchedulerService;

    private CancellationTokenSource? _globalSearchCts;
    private bool _suppressSemesterSync;
    private SelectionOption<int>? _selectedWorkspaceSemester;
    private GlobalSearchResultItem? _selectedGlobalSearchResult;
    private BaseViewModel? _currentPage;
    private AppSection _currentSection;
    private string _currentPageTitle = string.Empty;
    private string _currentPageSubtitle = string.Empty;
    private string _statusMessage = string.Empty;
    private string _globalSearchText = string.Empty;
    private string _globalSearchSummary = string.Empty;
    private bool _isGlobalSearchOpen;
    private bool _isGlobalSearchBusy;
    private bool _isSidebarCollapsed;
    private bool _isViewportCompact;
    private bool _isNotificationInboxOpen;
    private FocusTimerSnapshot _focusTimerSnapshot;
    private bool _startupUpdateCheckStarted;
    private bool _disposed;

    public MainViewModel(
        INavigationService navigationService,
        IAppInfoService appInfoService,
        IThemeService themeService,
        IAuthService authService,
        AuthViewModel authViewModel,
        IGlobalSearchService globalSearchService,
        IAppUpdateService? appUpdateService = null,
        IAppPreferencesService? preferencesService = null,
        ISemesterService? semesterService = null,
        IFocusTimerService? focusTimerService = null,
        IReminderSchedulerService? reminderSchedulerService = null)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        ArgumentNullException.ThrowIfNull(appInfoService);
        ArgumentNullException.ThrowIfNull(themeService);
        ArgumentNullException.ThrowIfNull(authService);
        ArgumentNullException.ThrowIfNull(authViewModel);
        ArgumentNullException.ThrowIfNull(globalSearchService);

        _navigationService = navigationService;
        _appInfoService = appInfoService;
        _themeService = themeService;
        _authService = authService;
        _globalSearchService = globalSearchService;
        _appUpdateService = appUpdateService;
        _preferencesService = preferencesService;
        _semesterService = semesterService;
        _focusTimerService = focusTimerService;
        _reminderSchedulerService = reminderSchedulerService;
        AuthViewModel = authViewModel;

        _isSidebarCollapsed = preferencesService?.LoadSidebarCollapsed() ?? false;
        _focusTimerSnapshot = focusTimerService?.CurrentState ?? new FocusTimerSnapshot(
            FocusSessionMode.Focus,
            FocusTimerState.Idle,
            25,
            25 * 60,
            0,
            null,
            null,
            0,
            "25:00",
            "Focus",
            false,
            false,
            false);

        WorkspaceSemesterOptions = [new(0, "All Semesters")];
        _selectedWorkspaceSemester = WorkspaceSemesterOptions[0];

        var mainGroup = new NavigationGroupViewModel("MAIN",
        [
            new(AppSection.Dashboard, "Dashboard", "IconDashboard", "Live academic overview & today's schedule"),
            new(AppSection.Profile, "Student Profile", "IconProfile", "Personal details & academic standing")
        ]);

        var academicsGroup = new NavigationGroupViewModel("ACADEMICS",
        [
            new(AppSection.Courses, "Courses", "IconCourses", "Enrolled subjects & credits"),
            new(AppSection.Routine, "Class Routine", "IconRoutine", "Weekly timetable & rooms"),
            new(AppSection.Attendance, "Attendance", "IconAttendance", "Presence logs & percentages")
        ]);

        var productivityGroup = new NavigationGroupViewModel("PRODUCTIVITY",
        [
            new(AppSection.Assignments, "Assignments", "IconAssignments", "Deadlines, priorities & overdue alerts"),
            new(AppSection.Exams, "Exams", "IconExams", "Exam schedules, types & countdowns"),
            new(AppSection.Notes, "Notes", "IconNotes", "Course notes, pinning & search"),
            new(AppSection.StudyPlanner, "Study Planner", "IconStudyPlanner", "Daily goals, weekly board & progress")
        ]);

        var systemGroup = new NavigationGroupViewModel("SYSTEM",
        [
            new(AppSection.Settings, "Settings", "IconSettings", "Appearance, updates, storage & security")
        ]);

        NavigationGroups = [mainGroup, academicsGroup, productivityGroup, systemGroup];
        NavigationItems = new ObservableCollection<NavigationItemViewModel>(
            NavigationGroups.SelectMany(group => group.Items));

        NavigateCommand = new RelayCommand<AppSection>(Navigate);
        ToggleThemeCommand = new RelayCommand(ToggleTheme);
        SetLightThemeCommand = new RelayCommand(() => _themeService.SetTheme(AppThemeMode.Light));
        SetDarkThemeCommand = new RelayCommand(() => _themeService.SetTheme(AppThemeMode.Dark));
        SetSystemThemeCommand = new RelayCommand(() => _themeService.SetTheme(AppThemeMode.System));
        SelectColorThemeCommand = new RelayCommand<AppColorTheme>(theme => _themeService.SetColorTheme(theme));
        ToggleGlassCommand = new RelayCommand(ToggleGlassTheme);
        OpenProfileCommand = new RelayCommand(() => Navigate(AppSection.Profile));
        OpenUpdatesSettingsCommand = new RelayCommand(() => Navigate(AppSection.Settings));
        LogoutCommand = new RelayCommand(Logout);
        OpenGlobalSearchResultCommand = new RelayCommand<GlobalSearchResultItem>(OpenGlobalSearchResult);
        ClearGlobalSearchCommand = new RelayCommand(ClearGlobalSearch);
        CloseGlobalSearchCommand = new RelayCommand(CloseGlobalSearch);
        ReopenGlobalSearchCommand = new RelayCommand(ReopenGlobalSearch);
        ToggleSidebarCommand = new RelayCommand(ToggleSidebar);
        ToggleFocusTimerPauseCommand = new RelayCommand(ToggleFocusTimerPause);
        ResetFocusTimerCommand = new RelayCommand(() => _focusTimerService?.Reset());
        OpenStudyPlannerFocusCommand = new RelayCommand(() => Navigate(AppSection.StudyPlanner));
        ToggleNotificationInboxCommand = new RelayCommand(ToggleNotificationInbox);
        CloseNotificationInboxCommand = new RelayCommand(() => IsNotificationInboxOpen = false);
        MarkAllNotificationsReadCommand = new RelayCommand(() => _reminderSchedulerService?.MarkAllRead());
        ClearReadNotificationsCommand = new RelayCommand(() => _reminderSchedulerService?.ClearReadAndDismissed());
        RefreshNotificationsCommand = new AsyncRelayCommand(() => RefreshNotificationsAsync());
        OpenNotificationCommand = new RelayCommand<AppNotificationItem>(OpenNotification);
        DismissNotificationCommand = new RelayCommand<AppNotificationItem>(item =>
        {
            if (item is not null) _reminderSchedulerService?.Dismiss(item.Id);
        });
        SnoozeNotificationCommand = new RelayCommand<AppNotificationItem>(item =>
        {
            if (item is not null) _reminderSchedulerService?.Snooze(item.Id, TimeSpan.FromMinutes(15));
        });

        _navigationService.CurrentPageChanged += OnNavigationPageChanged;
        ColorThemeOptions = ThemeOptionViewModel.CreateCatalogOptions(
            _themeService.AvailableColorThemes,
            _themeService.CurrentColorTheme);
        _themeService.ThemeChanged += OnThemeChanged;
        _themeService.GlassThemeChanged += OnGlassThemeChanged;
        _authService.AuthStateChanged += OnAuthStateChanged;
        if (_appUpdateService is not null)
        {
            _appUpdateService.UpdateStateChanged += OnUpdateStateChanged;
        }
        if (_semesterService is not null)
        {
            _semesterService.ActiveSemesterChanged += OnSemesterServiceActiveChanged;
            _semesterService.SemestersChanged += OnSemestersListChanged;
        }
        if (_focusTimerService is not null)
        {
            _focusTimerService.StateChanged += OnFocusTimerStateChanged;
            _focusTimerService.SessionCompleted += OnFocusTimerSessionCompleted;
        }
        if (_reminderSchedulerService is not null)
        {
            _reminderSchedulerService.NotificationsChanged += OnNotificationsChanged;
        }

        if (_authService.IsAuthenticated)
        {
            _ = RefreshWorkspaceSemestersAsync(initializeSelection: true);
            _ = RefreshNotificationsAsync();
            _navigationService.NavigateTo(AppSection.Dashboard);
            AuthInitializationTask = Task.CompletedTask;
        }
        else
        {
            AuthInitializationTask = AuthViewModel.InitializeAsync();
        }
    }

    public AuthViewModel AuthViewModel { get; }
    public Task AuthInitializationTask { get; private set; }
    public Task PendingGlobalSearchTask { get; private set; } = Task.CompletedTask;

    public bool IsAuthenticated => _authService.IsAuthenticated;
    public bool ShowAuthGate => !IsAuthenticated;
    public string SignedInStudentName => _authService.CurrentStudent?.FullName ?? "Student";
    public string SignedInStudentMeta => _authService.CurrentStudent is { } student
        ? $"{student.StudentId} · {student.Department}"
        : "Signed Out";
    public byte[]? SignedInStudentAvatar => _authService.CurrentStudent?.AvatarData;
    public string SignedInStudentInitials => ProfileViewModel.BuildInitials(_authService.CurrentStudent?.FullName);

    public string WindowTitle => _appInfoService.ApplicationName;
    public string AppSubtitle => _appInfoService.Subtitle;
    public string PhaseBadge => _appInfoService.PhaseStatus;
    public string AppVersionLabel => $"v{_appInfoService.Version} · {_appInfoService.TargetFramework}";
    public bool IsUpdateAvailable => _appUpdateService?.CurrentState.IsUpdateAvailable ?? false;
    public string UpdateBadgeText => _appUpdateService?.CurrentState.LatestVersion is { Length: > 0 } latestVersion
        ? $"Update v{latestVersion}"
        : "Update Available";
    public string UpdateBadgeTooltip =>
        _appUpdateService?.CurrentState.StatusMessage ?? "New CampusMate release available on GitHub";
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Bound as instance property in Avalonia XAML DataContext.")]
    public string GlobalSearchPlaceholder =>
        OperatingSystem.IsMacOS() ? "Global search... (⌘K)" : "Global search... (Ctrl+K)";

    public bool IsSidebarCollapsed
    {
        get => _isSidebarCollapsed;
        set
        {
            if (SetProperty(ref _isSidebarCollapsed, value))
            {
                _preferencesService?.SaveSidebarCollapsed(value);
                OnPropertyChanged(nameof(EffectiveSidebarCollapsed));
                OnPropertyChanged(nameof(SidebarWidth));
                OnPropertyChanged(nameof(SidebarExpandedVisible));
                OnPropertyChanged(nameof(SidebarToggleTooltip));
            }
        }
    }

    public bool EffectiveSidebarCollapsed => _isSidebarCollapsed || _isViewportCompact;
    public double SidebarWidth => EffectiveSidebarCollapsed ? 72.0 : 252.0;
    public bool SidebarExpandedVisible => !EffectiveSidebarCollapsed;
    public string SidebarToggleTooltip => _isSidebarCollapsed ? "Expand Sidebar" : "Collapse Sidebar";
    public bool IsCompactViewport => _isViewportCompact;
    public double HeaderSearchFieldWidth => _isViewportCompact ? 124.0 : 138.0;
    public double HeaderSemesterWidth => _isViewportCompact ? 110.0 : 122.0;

    public void UpdateViewportWidth(double windowWidth)
    {
        var nextCompact = windowWidth > 0 && windowWidth < 1120.0;
        if (_isViewportCompact != nextCompact)
        {
            _isViewportCompact = nextCompact;
            OnPropertyChanged(nameof(EffectiveSidebarCollapsed));
            OnPropertyChanged(nameof(SidebarWidth));
            OnPropertyChanged(nameof(SidebarExpandedVisible));
            OnPropertyChanged(nameof(IsCompactViewport));
            OnPropertyChanged(nameof(HeaderSearchFieldWidth));
            OnPropertyChanged(nameof(HeaderSemesterWidth));
        }
    }

    public FocusTimerSnapshot FocusTimer => _focusTimerSnapshot;
    public bool ShowFocusTimerPill => IsAuthenticated && _focusTimerSnapshot.IsActive;
    public string FocusTimerPauseLabel => _focusTimerSnapshot.IsRunning ? "Pause" : "Resume";

    public ObservableCollection<AppNotificationItem> NotificationItems { get; } = [];
    public int UnreadNotificationCount => _reminderSchedulerService?.UnreadCount ?? 0;
    public bool HasUnreadNotifications => UnreadNotificationCount > 0;
    public string NotificationBadgeText => UnreadNotificationCount > 9 ? "9+" : UnreadNotificationCount.ToString();
    public bool HasNoNotifications => NotificationItems.Count == 0;
    public bool IsNotificationInboxOpen
    {
        get => _isNotificationInboxOpen;
        set
        {
            if (SetProperty(ref _isNotificationInboxOpen, value))
            {
                if (value)
                {
                    IsGlobalSearchOpen = false;
                }

                OnPropertyChanged(nameof(ShowNotificationInbox));
            }
        }
    }
    public bool ShowNotificationInbox => IsAuthenticated && IsNotificationInboxOpen;

    public IReadOnlyList<NavigationGroupViewModel> NavigationGroups { get; }
    public ObservableCollection<NavigationItemViewModel> NavigationItems { get; }
    public ObservableCollection<GlobalSearchResultItem> GlobalSearchResults { get; } = [];
    public GlobalSearchResultItem? SelectedGlobalSearchResult
    {
        get => _selectedGlobalSearchResult;
        set => SetProperty(ref _selectedGlobalSearchResult, value);
    }
    public ObservableCollection<SelectionOption<int>> WorkspaceSemesterOptions { get; }

    public SelectionOption<int>? SelectedWorkspaceSemester
    {
        get => _selectedWorkspaceSemester;
        set
        {
            if (value is null || !SetProperty(ref _selectedWorkspaceSemester, value))
            {
                return;
            }

            if (!_suppressSemesterSync && _semesterService is not null)
            {
                var targetId = value.Value > 0 ? value.Value : (int?)null;
                _semesterService.SetWorkspaceSemesterFilter(targetId);
            }
        }
    }

    public bool HasWorkspaceSemesters => WorkspaceSemesterOptions.Count > 1;

    public IRelayCommand<AppSection> NavigateCommand { get; }
    public IRelayCommand ToggleThemeCommand { get; }
    public IRelayCommand SetLightThemeCommand { get; }
    public IRelayCommand SetDarkThemeCommand { get; }
    public IRelayCommand SetSystemThemeCommand { get; }
    public IRelayCommand<AppColorTheme> SelectColorThemeCommand { get; }
    public IRelayCommand ToggleGlassCommand { get; }
    public IRelayCommand OpenProfileCommand { get; }
    public IRelayCommand OpenUpdatesSettingsCommand { get; }
    public IRelayCommand LogoutCommand { get; }
    public IRelayCommand<GlobalSearchResultItem> OpenGlobalSearchResultCommand { get; }
    public IRelayCommand ClearGlobalSearchCommand { get; }
    public IRelayCommand CloseGlobalSearchCommand { get; }
    public IRelayCommand ReopenGlobalSearchCommand { get; }
    public IRelayCommand ToggleSidebarCommand { get; }
    public IRelayCommand ToggleFocusTimerPauseCommand { get; }
    public IRelayCommand ResetFocusTimerCommand { get; }
    public IRelayCommand OpenStudyPlannerFocusCommand { get; }
    public IRelayCommand ToggleNotificationInboxCommand { get; }
    public IRelayCommand CloseNotificationInboxCommand { get; }
    public IRelayCommand MarkAllNotificationsReadCommand { get; }
    public IRelayCommand ClearReadNotificationsCommand { get; }
    public IAsyncRelayCommand RefreshNotificationsCommand { get; }
    public IRelayCommand<AppNotificationItem> OpenNotificationCommand { get; }
    public IRelayCommand<AppNotificationItem> DismissNotificationCommand { get; }
    public IRelayCommand<AppNotificationItem> SnoozeNotificationCommand { get; }

    public string GlobalSearchText
    {
        get => _globalSearchText;
        set
        {
            var normalized = value ?? string.Empty;
            if (!SetProperty(ref _globalSearchText, normalized))
            {
                return;
            }

            OnPropertyChanged(nameof(HasGlobalSearchText));
            PendingGlobalSearchTask = RunGlobalSearchAsync(normalized);
        }
    }

    public bool HasGlobalSearchText => !string.IsNullOrWhiteSpace(_globalSearchText);

    public bool IsGlobalSearchOpen
    {
        get => _isGlobalSearchOpen;
        private set
        {
            if (SetProperty(ref _isGlobalSearchOpen, value))
            {
                OnPropertyChanged(nameof(ShowGlobalSearchOverlay));
            }
        }
    }

    public bool IsGlobalSearchBusy
    {
        get => _isGlobalSearchBusy;
        private set
        {
            if (SetProperty(ref _isGlobalSearchBusy, value))
            {
                OnPropertyChanged(nameof(ShowGlobalSearchLoading));
                OnPropertyChanged(nameof(ShowNoGlobalSearchResults));
            }
        }
    }

    public bool HasGlobalSearchResults => GlobalSearchResults.Count > 0;

    public bool ShowGlobalSearchLoading => IsGlobalSearchBusy && !HasGlobalSearchResults;

    public bool ShowNoGlobalSearchResults =>
        !IsGlobalSearchBusy && HasGlobalSearchText && GlobalSearchResults.Count == 0;

    public bool ShowGlobalSearchOverlay =>
        IsAuthenticated && IsGlobalSearchOpen && HasGlobalSearchText;

    public string GlobalSearchSummary
    {
        get => _globalSearchSummary;
        private set => SetProperty(ref _globalSearchSummary, value);
    }

    public AppThemeMode CurrentThemeMode => _themeService.CurrentTheme;
    public IReadOnlyList<ThemeOptionViewModel> ColorThemeOptions { get; }
    public string ActiveColorThemeName => _themeService.CurrentThemeDefinition.Name;
    public string ActiveColorThemeSeriesCode => _themeService.CurrentThemeDefinition.SeriesCode;
    public IBrush ActivePrimarySwatchBrush =>
        ColorThemeOptions.FirstOrDefault(x => x.Id == _themeService.CurrentColorTheme)?.PrimarySwatchBrush
        ?? Brushes.Black;
    public bool IsGlassEnabled => _themeService.IsGlassEnabled;
    public bool IsDarkTheme => _themeService.IsDarkTheme;
    public string ThemeButtonLabel => _themeService.CurrentTheme switch
    {
        AppThemeMode.System => "System",
        AppThemeMode.Dark => "Light",
        _ => "Dark"
    };
    public string ThemeIconKey => _themeService.CurrentTheme == AppThemeMode.System
        ? "IconSystem"
        : IsDarkTheme ? "IconSun" : "IconMoon";

    public BaseViewModel? CurrentPage
    {
        get => _currentPage;
        private set => SetProperty(ref _currentPage, value);
    }

    public AppSection CurrentSection
    {
        get => _currentSection;
        private set => SetProperty(ref _currentSection, value);
    }

    public string CurrentPageTitle
    {
        get => _currentPageTitle;
        private set => SetProperty(ref _currentPageTitle, value);
    }

    public string CurrentPageSubtitle
    {
        get => _currentPageSubtitle;
        private set => SetProperty(ref _currentPageSubtitle, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    private void Navigate(AppSection section)
    {
        if (!IsAuthenticated || (CurrentSection == section && CurrentPage is not null))
        {
            return;
        }

        if (CurrentPage is not null && !CurrentPage.TryLeavePage(() => _navigationService.NavigateTo(section)))
        {
            return;
        }

        _navigationService.NavigateTo(section);
    }

    private void ToggleTheme() => _themeService.ToggleTheme();

    private void Logout() => _authService.Logout();

    private void OpenGlobalSearchResult(GlobalSearchResultItem? item)
    {
        if (item is null || !IsAuthenticated)
        {
            return;
        }

        IsGlobalSearchOpen = false;
        if (item.IsActionCommand)
        {
            ExecutePaletteAction(item.CommandActionKey!);
            return;
        }

        void PerformDeepLinkNavigation()
        {
            _navigationService.NavigateTo(item.Section, item.RecordId);
            StatusMessage = $"Opened {item.ModuleLabel}: {item.Title}";
        }

        if (CurrentPage is not null && !CurrentPage.TryLeavePage(PerformDeepLinkNavigation))
        {
            return;
        }

        PerformDeepLinkNavigation();
    }

    public void MoveGlobalSearchSelection(int delta)
    {
        if (GlobalSearchResults.Count == 0)
        {
            SelectedGlobalSearchResult = null;
            return;
        }

        var currentIndex = SelectedGlobalSearchResult is null
            ? -1
            : GlobalSearchResults.IndexOf(SelectedGlobalSearchResult);
        var nextIndex = currentIndex < 0
            ? (delta >= 0 ? 0 : GlobalSearchResults.Count - 1)
            : (currentIndex + delta + GlobalSearchResults.Count) % GlobalSearchResults.Count;
        SelectedGlobalSearchResult = GlobalSearchResults[nextIndex];
    }

    public bool ExecuteSelectedGlobalSearchResult()
    {
        if (!ShowGlobalSearchOverlay || GlobalSearchResults.Count == 0)
        {
            return false;
        }

        var target = SelectedGlobalSearchResult ?? GlobalSearchResults[0];
        OpenGlobalSearchResult(target);
        return true;
    }

    private void ClearGlobalSearch()
    {
        GlobalSearchText = string.Empty;
    }

    private void CloseGlobalSearch()
    {
        IsGlobalSearchOpen = false;
    }

    private void ReopenGlobalSearch()
    {
        if (!IsAuthenticated || !HasGlobalSearchText)
        {
            return;
        }

        PendingGlobalSearchTask = RunGlobalSearchAsync(_globalSearchText, immediate: true);
    }

    private void ToggleSidebar() => IsSidebarCollapsed = !IsSidebarCollapsed;

    private void ToggleFocusTimerPause()
    {
        if (_focusTimerService is null)
        {
            return;
        }

        if (_focusTimerService.CurrentState.IsRunning)
        {
            _focusTimerService.Pause();
        }
        else if (_focusTimerService.CurrentState.IsPaused)
        {
            _focusTimerService.Resume();
        }
    }

    private void ToggleNotificationInbox()
    {
        IsNotificationInboxOpen = !IsNotificationInboxOpen;
        if (IsNotificationInboxOpen)
        {
            _ = RefreshNotificationsAsync();
        }
    }

    private void OpenNotification(AppNotificationItem? item)
    {
        if (item is null || !IsAuthenticated)
        {
            return;
        }

        _reminderSchedulerService?.MarkRead(item.Id);
        IsNotificationInboxOpen = false;
        if (item.TargetSection is { } target)
        {
            Navigate(target);
        }
    }

    public async Task RefreshNotificationsAsync(CancellationToken cancellationToken = default)
    {
        if (_reminderSchedulerService is null || _disposed || !IsAuthenticated)
        {
            return;
        }

        try
        {
            await _reminderSchedulerService.RefreshAcademicRemindersAsync(cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Ignore shutdown cancellations cleanly.
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"Notification refresh failed: {ex.Message}");
        }
    }

    private void ExecutePaletteAction(string actionKey)
    {
        if (actionKey.StartsWith("act:palette:", StringComparison.Ordinal))
        {
            var themeKey = actionKey["act:palette:".Length..];
            var parsed = ThemeCatalog.ParseOrDefault(themeKey);
            _themeService.SetColorTheme(parsed);
            StatusMessage = $"Applied {ThemeCatalog.GetDefinition(parsed).Name} theme";
            return;
        }

        switch (actionKey)
        {
            case "act:focus-25":
                if (_focusTimerService is not null)
                {
                    _focusTimerService.Start(FocusSessionMode.Focus, 25);
                    OnFocusTimerStateChanged(_focusTimerService.CurrentState);
                }
                StatusMessage = "Started 25-minute Focus Timer";
                break;
            case "act:focus-break":
                if (_focusTimerService is not null)
                {
                    _focusTimerService.Start(FocusSessionMode.ShortBreak, 5);
                    OnFocusTimerStateChanged(_focusTimerService.CurrentState);
                }
                StatusMessage = "Started 5-minute Short Break";
                break;
            case "act:focus-pause":
                ToggleFocusTimerPause();
                if (_focusTimerService is not null)
                {
                    OnFocusTimerStateChanged(_focusTimerService.CurrentState);
                }
                break;
            case "act:theme-dark":
                _themeService.SetTheme(AppThemeMode.Dark);
                StatusMessage = $"Switched to {_themeService.CurrentThemeDefinition.Name} Dark mode";
                break;
            case "act:theme-light":
                _themeService.SetTheme(AppThemeMode.Light);
                StatusMessage = $"Switched to {_themeService.CurrentThemeDefinition.Name} Light mode";
                break;
            case "act:theme-system":
                _themeService.SetTheme(AppThemeMode.System);
                StatusMessage = $"Synced {_themeService.CurrentThemeDefinition.Name} with OS System mode";
                break;
            case "act:glass-toggle":
                ToggleGlassTheme();
                break;
            case "act:glass-crystal":
                _themeService.ApplyGlassPreset(GlassPresetKind.CrystalClear);
                StatusMessage = "Applied Glassmorphism · Crystal Clear";
                break;
            case "act:glass-frosted":
                _themeService.ApplyGlassPreset(GlassPresetKind.FrostedStudio);
                StatusMessage = "Applied Glassmorphism · Frosted Studio";
                break;
            case "act:glass-smoked":
                _themeService.ApplyGlassPreset(GlassPresetKind.SmokedContrast);
                StatusMessage = "Applied Glassmorphism · Smoked Contrast";
                break;
            case "act:sidebar":
                ToggleSidebar();
                break;
            case "act:refresh-alerts":
                _ = RefreshNotificationsAsync();
                IsNotificationInboxOpen = true;
                break;
            case "act:new-course":
                NavigateThen(AppSection.Courses, page => (page as CoursesViewModel)?.BeginAddCourse());
                break;
            case "act:new-assignment":
                NavigateThen(AppSection.Assignments, page => (page as AssignmentsViewModel)?.BeginAddAssignment());
                break;
            case "act:new-exam":
                NavigateThen(AppSection.Exams, page => (page as ExamsViewModel)?.BeginAddExam());
                break;
            case "act:new-note":
                NavigateThen(AppSection.Notes, page => (page as NotesViewModel)?.BeginCreateNote());
                break;
            case "act:new-task":
                NavigateThen(AppSection.StudyPlanner, page => (page as StudyPlannerViewModel)?.BeginAddTask());
                break;
            case "nav:dashboard": Navigate(AppSection.Dashboard); break;
            case "nav:profile": Navigate(AppSection.Profile); break;
            case "nav:courses": Navigate(AppSection.Courses); break;
            case "nav:routine": Navigate(AppSection.Routine); break;
            case "nav:attendance": Navigate(AppSection.Attendance); break;
            case "nav:assignments": Navigate(AppSection.Assignments); break;
            case "nav:exams": Navigate(AppSection.Exams); break;
            case "nav:notes": Navigate(AppSection.Notes); break;
            case "nav:study": Navigate(AppSection.StudyPlanner); break;
            case "nav:settings": Navigate(AppSection.Settings); break;
        }
    }

    private void NavigateThen(AppSection targetSection, Action<BaseViewModel?> afterAction)
    {
        void Go()
        {
            _navigationService.NavigateTo(targetSection);
            afterAction(CurrentPage);
        }

        if (CurrentPage is not null && !CurrentPage.TryLeavePage(Go))
        {
            return;
        }

        Go();
    }

    private async Task RunGlobalSearchAsync(string query, bool immediate = false)
    {
        Interlocked.Exchange(ref _globalSearchCts, null)?.Cancel();

        var trimmed = query.Trim();
        if (!IsAuthenticated || string.IsNullOrWhiteSpace(trimmed))
        {
            ResetGlobalSearchState(clearQueryText: false);
            return;
        }

        if (trimmed.StartsWith('>'))
        {
            var filter = trimmed.Length > 1 ? trimmed[1..].Trim() : string.Empty;
            var commands = BuildCommandPaletteItems(filter);
            IsGlobalSearchOpen = true;
            IsGlobalSearchBusy = false;
            GlobalSearchResults.Clear();
            foreach (var cmd in commands)
            {
                GlobalSearchResults.Add(cmd);
            }

            SelectedGlobalSearchResult = GlobalSearchResults.FirstOrDefault();
            GlobalSearchSummary = commands.Count == 0
                ? "No matching commands"
                : $"{commands.Count} quick {(commands.Count == 1 ? "command" : "commands")} · Press Enter";
            UpdateGlobalSearchResultProperties();
            return;
        }

        var cts = new CancellationTokenSource();
        _globalSearchCts = cts;
        IsGlobalSearchOpen = true;
        IsGlobalSearchBusy = true;
        GlobalSearchSummary = "Searching across modules...";
        UpdateGlobalSearchResultProperties();

        try
        {
            if (!immediate)
            {
                await Task.Delay(120, cts.Token);
            }

            var matches = await _globalSearchService.SearchAsync(trimmed, 21, cts.Token);
            if (cts.IsCancellationRequested || !IsAuthenticated)
            {
                return;
            }

            GlobalSearchResults.Clear();
            foreach (var match in matches)
            {
                GlobalSearchResults.Add(match);
            }

            SelectedGlobalSearchResult = GlobalSearchResults.FirstOrDefault();

            if (matches.Count == 0)
            {
                GlobalSearchSummary = "No matches found";
            }
            else
            {
                var moduleCount = matches.Select(m => m.Section).Distinct().Count();
                var resultWord = matches.Count == 1 ? "match" : "matches";
                var moduleWord = moduleCount == 1 ? "module" : "modules";
                GlobalSearchSummary = $"{matches.Count} {resultWord} across {moduleCount} {moduleWord}";
            }
        }
        catch (OperationCanceledException)
        {
            // Expected when rapid input supersedes an earlier search request.
        }
        catch (Exception ex)
        {
            if (!cts.IsCancellationRequested)
            {
                GlobalSearchResults.Clear();
                GlobalSearchSummary = "Search unavailable";
                StatusMessage = $"Global search error: {ex.Message}";
            }
        }
        finally
        {
            if (ReferenceEquals(Interlocked.CompareExchange(ref _globalSearchCts, null, cts), cts))
            {
                IsGlobalSearchBusy = false;
                UpdateGlobalSearchResultProperties();
            }
            cts.Dispose();
        }
    }

    private void ResetGlobalSearchState(bool clearQueryText)
    {
        Interlocked.Exchange(ref _globalSearchCts, null)?.Cancel();

        if (clearQueryText && _globalSearchText.Length > 0)
        {
            _globalSearchText = string.Empty;
            OnPropertyChanged(nameof(GlobalSearchText));
        }

        GlobalSearchResults.Clear();
        GlobalSearchSummary = string.Empty;
        IsGlobalSearchBusy = false;
        IsGlobalSearchOpen = false;
        UpdateGlobalSearchResultProperties();
    }

    private void UpdateGlobalSearchResultProperties()
    {
        OnPropertyChanged(nameof(HasGlobalSearchText));
        OnPropertyChanged(nameof(HasGlobalSearchResults));
        OnPropertyChanged(nameof(ShowGlobalSearchLoading));
        OnPropertyChanged(nameof(ShowNoGlobalSearchResults));
        OnPropertyChanged(nameof(ShowGlobalSearchOverlay));
    }

    private void OnAuthStateChanged(Student? student)
    {
        OnPropertyChanged(nameof(IsAuthenticated));
        OnPropertyChanged(nameof(ShowAuthGate));
        OnPropertyChanged(nameof(SignedInStudentName));
        OnPropertyChanged(nameof(SignedInStudentMeta));
        OnPropertyChanged(nameof(SignedInStudentAvatar));
        OnPropertyChanged(nameof(SignedInStudentInitials));

        if (student is not null)
        {
            _ = RefreshNotificationsAsync();
            OnPropertyChanged(nameof(ShowFocusTimerPill));
            OnPropertyChanged(nameof(ShowNotificationInbox));
            if (CurrentPage is null)
            {
                _navigationService.NavigateTo(AppSection.Dashboard);
            }

            _ = RefreshWorkspaceSemestersAsync(initializeSelection: true);
            return;
        }

        IsNotificationInboxOpen = false;
        OnPropertyChanged(nameof(ShowFocusTimerPill));
        OnPropertyChanged(nameof(ShowNotificationInbox));
        ResetGlobalSearchState(clearQueryText: true);
        _navigationService.Reset();
        CurrentPage = null;
        CurrentPageTitle = string.Empty;
        CurrentPageSubtitle = string.Empty;
        StatusMessage = "Locked · Sign in required";

        foreach (var item in NavigationItems)
        {
            item.IsSelected = false;
        }

        AuthInitializationTask = AuthViewModel.InitializeAsync();
    }

    public async Task CheckStartupUpdatesIfEnabledAsync(CancellationToken cancellationToken = default)
    {
        if (_disposed || _appUpdateService is null || _startupUpdateCheckStarted)
        {
            return;
        }

        if (_preferencesService is not null && !_preferencesService.LoadAutoCheckUpdates())
        {
            return;
        }

        _startupUpdateCheckStarted = true;
        try
        {
            await _appUpdateService
                .CheckForUpdatesAsync(isUserInitiated: false, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Expected if the application exits before startup check finishes.
        }
        catch (ObjectDisposedException)
        {
            // Expected if shutdown disposes services mid-check.
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"Background update check failed quietly: {ex.Message}");
        }
    }

    private void ToggleGlassTheme()
    {
        var next = !_themeService.IsGlassEnabled;
        _themeService.SetGlassEnabled(next);
        StatusMessage = next
            ? $"Enabled Glassmorphism ({_themeService.CurrentThemeDefinition.Name})"
            : $"Switched to Solid {_themeService.CurrentThemeDefinition.Name}";
    }

    private void OnThemeChanged(AppThemeMode _)
    {
        ThemeOptionViewModel.SyncSelection(ColorThemeOptions, _themeService.CurrentColorTheme);
        OnPropertyChanged(nameof(CurrentThemeMode));
        OnPropertyChanged(nameof(IsDarkTheme));
        OnPropertyChanged(nameof(IsGlassEnabled));
        OnPropertyChanged(nameof(ThemeButtonLabel));
        OnPropertyChanged(nameof(ThemeIconKey));
        OnPropertyChanged(nameof(ActiveColorThemeName));
        OnPropertyChanged(nameof(ActiveColorThemeSeriesCode));
        OnPropertyChanged(nameof(ActivePrimarySwatchBrush));
    }

    private void OnGlassThemeChanged(GlassThemeSettings _) => OnPropertyChanged(nameof(IsGlassEnabled));

    private void OnUpdateStateChanged(AppUpdateCheckResult result)
    {
        OnPropertyChanged(nameof(IsUpdateAvailable));
        OnPropertyChanged(nameof(UpdateBadgeText));
        OnPropertyChanged(nameof(UpdateBadgeTooltip));
        if (result.IsUpdateAvailable && _reminderSchedulerService is not null)
        {
            _reminderSchedulerService.AddNotification(
                NotificationCategory.AppUpdate,
                $"Update v{result.LatestVersion} Ready",
                result.StatusMessage,
                SemanticTone.Success,
                AppSection.Settings,
                dedupeKey: $"update-{result.LatestVersion}");
        }
    }

    private void OnFocusTimerStateChanged(FocusTimerSnapshot snapshot)
    {
        _focusTimerSnapshot = snapshot;
        OnPropertyChanged(nameof(FocusTimer));
        OnPropertyChanged(nameof(ShowFocusTimerPill));
        OnPropertyChanged(nameof(FocusTimerPauseLabel));
    }

    private void OnFocusTimerSessionCompleted(FocusTimerSnapshot snapshot, int minutesCompleted)
    {
        var isFocus = snapshot.Mode is FocusSessionMode.Focus or FocusSessionMode.Custom;
        var title = isFocus ? $"Focus Session Complete ({minutesCompleted}m)" : "Break Complete";
        var msg = isFocus && snapshot.HasLinkedTask
            ? $"Logged {minutesCompleted}m to \"{snapshot.LinkedTaskTitle}\"."
            : isFocus
                ? "Great deep work! Ready for a short break?"
                : "Break finished — jump back into your next study block.";

        _reminderSchedulerService?.AddNotification(
            NotificationCategory.FocusTimer,
            title,
            msg,
            SemanticTone.Success,
            AppSection.StudyPlanner,
            snapshot.LinkedTaskId,
            sendDesktopAlertIfEnabled: true);
    }

    private void OnNotificationsChanged()
    {
        if (_reminderSchedulerService is null || _disposed)
        {
            return;
        }

        NotificationItems.Clear();
        foreach (var item in _reminderSchedulerService.VisibleNotifications)
        {
            NotificationItems.Add(item);
        }

        OnPropertyChanged(nameof(UnreadNotificationCount));
        OnPropertyChanged(nameof(HasUnreadNotifications));
        OnPropertyChanged(nameof(NotificationBadgeText));
        OnPropertyChanged(nameof(HasNoNotifications));
    }

    private List<GlobalSearchResultItem> BuildCommandPaletteItems(string filter)
    {
        var actions = new List<GlobalSearchResultItem>
        {
            new(0, AppSection.StudyPlanner, "Action", "IconTimer", "Start 25m Focus Session", "Launch Pomodoro deep work timer", "Focus", SemanticTone.Accent, "act:focus-25"),
            new(0, AppSection.StudyPlanner, "Action", "IconTimer", "Start 5m Short Break", "Rest timer between study sprints", "Break", SemanticTone.Success, "act:focus-break"),
            new(0, AppSection.Assignments, "Action", "IconPlus", "New Assignment", "Open assignment creation form", "Create", SemanticTone.Primary, "act:new-assignment"),
            new(0, AppSection.Courses, "Action", "IconPlus", "Add New Course", "Enroll in a course for the active term", "Create", SemanticTone.Primary, "act:new-course"),
            new(0, AppSection.Exams, "Action", "IconPlus", "Schedule Exam", "Add quiz, midterm, final, or practical", "Create", SemanticTone.Primary, "act:new-exam"),
            new(0, AppSection.Notes, "Action", "IconPlus", "Create Study Note", "Write a Markdown note with #tags", "Create", SemanticTone.Primary, "act:new-note"),
            new(0, AppSection.StudyPlanner, "Action", "IconPlus", "New Study Task", "Add goal linked to course or exam", "Create", SemanticTone.Primary, "act:new-task"),
            new(0, AppSection.Settings, "Theme", "IconMoon", "Switch to Dark Appearance Mode", "Apply calibrated dark palette", "Theme", SemanticTone.Neutral, "act:theme-dark"),
            new(0, AppSection.Settings, "Theme", "IconSun", "Switch to Light Appearance Mode", "Apply calibrated daylight palette", "Theme", SemanticTone.Neutral, "act:theme-light"),
            new(0, AppSection.Settings, "Theme", "IconSystem", "Sync Appearance with System", "Follow macOS / OS appearance live", "Theme", SemanticTone.Neutral, "act:theme-system"),
            new(0, AppSection.Settings, "Theme", "IconGlass", _themeService.IsGlassEnabled ? "Disable Glassmorphism Theme (Solid)" : "Enable Glassmorphism Theme (Glass)", "Toggle translucent Glass surfaces & blurred backdrop", "Glass", SemanticTone.Primary, "act:glass-toggle"),
            new(0, AppSection.Settings, "Theme", "IconGlass", "Glass Preset: Crystal Clear", "8px blur · ultra-clear translucent glass", "Glass", SemanticTone.Accent, "act:glass-crystal"),
            new(0, AppSection.Settings, "Theme", "IconGlass", "Glass Preset: Frosted Studio", "18px blur · balanced Apple-style frost", "Glass", SemanticTone.Accent, "act:glass-frosted"),
            new(0, AppSection.Settings, "Theme", "IconGlass", "Glass Preset: Smoked Contrast", "28px blur · deeper contrast glass", "Glass", SemanticTone.Accent, "act:glass-smoked"),
            new(0, AppSection.Dashboard, "Shell", "IconSidebarToggle", "Toggle Compact Sidebar", "Collapse or expand left navigation rail", "View", SemanticTone.Neutral, "act:sidebar"),
            new(0, AppSection.Dashboard, "Alerts", "IconBell", "Refresh Notifications Inbox", "Scan classes, deadlines & attendance alerts", "Alerts", SemanticTone.Warning, "act:refresh-alerts"),
            new(0, AppSection.Settings, "Maintenance", "IconSettings", "Sync Encrypted Vault / Backup", "Open E2EE .cmvault merge & DB maintenance in Settings", "Vault", SemanticTone.Primary, "nav:settings"),
            new(0, AppSection.Dashboard, "Navigate", "IconDashboard", "Go to Dashboard", "Live overview, GPA & analytics charts", "Page", SemanticTone.Accent, "nav:dashboard"),
            new(0, AppSection.Courses, "Navigate", "IconCourses", "Go to Courses", "Courses, credits & gradebook", "Page", SemanticTone.Accent, "nav:courses"),
            new(0, AppSection.Routine, "Navigate", "IconRoutine", "Go to Class Routine", "Weekly timetable & calendar grid", "Page", SemanticTone.Accent, "nav:routine"),
            new(0, AppSection.Attendance, "Navigate", "IconAttendance", "Go to Attendance", "Presence logs, margins & charts", "Page", SemanticTone.Accent, "nav:attendance"),
            new(0, AppSection.Assignments, "Navigate", "IconAssignments", "Go to Assignments", "Coursework deadlines & submissions", "Page", SemanticTone.Accent, "nav:assignments"),
            new(0, AppSection.Exams, "Navigate", "IconExams", "Go to Exams", "Exam timetable & countdowns", "Page", SemanticTone.Accent, "nav:exams"),
            new(0, AppSection.Notes, "Navigate", "IconNotes", "Go to Notes", "Markdown notebook & #tags", "Page", SemanticTone.Accent, "nav:notes"),
            new(0, AppSection.StudyPlanner, "Navigate", "IconStudyPlanner", "Go to Study Planner", "Focus timer, study tasks & board", "Page", SemanticTone.Accent, "nav:study"),
            new(0, AppSection.Settings, "Navigate", "IconSettings", "Go to Settings", "Appearance, exports, backup & verified updates", "Page", SemanticTone.Accent, "nav:settings")
        };

        foreach (var theme in _themeService.AvailableColorThemes)
        {
            actions.Add(new(
                0,
                AppSection.Settings,
                "Theme",
                "IconPalette",
                $"Apply {theme.Name} Theme",
                $"Series {theme.SeriesCode} · {theme.Tagline}",
                theme.IsDefault ? "Default" : "Palette",
                SemanticTone.Primary,
                $"act:palette:{theme.Key}"));
        }

        if (FocusTimer.IsActive)
        {
            actions.Insert(0, new(0, AppSection.StudyPlanner, "Action", "IconTimer",
                FocusTimer.IsRunning ? "Pause Focus Timer" : "Resume Focus Timer",
                $"Active session: {FocusTimer.TimeRemainingDisplay}", "Timer", SemanticTone.Warning, "act:focus-pause"));
        }

        if (string.IsNullOrWhiteSpace(filter))
        {
            return actions.Take(12).ToList();
        }

        return actions
            .Where(a =>
                a.Title.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                a.Subtitle.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                a.ModuleLabel.Contains(filter, StringComparison.OrdinalIgnoreCase))
            .Take(12)
            .ToList();
    }

    private void OnNavigationPageChanged(AppSection section, BaseViewModel page)
    {
        var hadPreviousPage = CurrentPage is not null;
        CurrentSection = section;
        CurrentPage = page;

        var activeItem = NavigationItems.FirstOrDefault(item => item.Section == section);
        CurrentPageTitle = activeItem?.Title ?? section.ToString();
        CurrentPageSubtitle = activeItem?.Subtitle ?? string.Empty;
        StatusMessage = $"Active Section: {CurrentPageTitle}";

        foreach (var item in NavigationItems)
        {
            item.IsSelected = item.Section == section;
        }

        if (hadPreviousPage && IsAuthenticated && _semesterService is not null)
        {
            _ = RefreshWorkspaceSemestersAsync(initializeSelection: false);
        }
    }

    public async Task RefreshWorkspaceSemestersAsync(bool initializeSelection = false, CancellationToken cancellationToken = default)
    {
        if (_semesterService is null || _disposed)
        {
            return;
        }

        try
        {
            if (initializeSelection)
            {
                await _semesterService.InitializeWorkspaceSelectionAsync(cancellationToken);
            }

            var semesters = await _semesterService.GetSemestersAsync(includeArchived: true, cancellationToken);
            _suppressSemesterSync = true;
            try
            {
                WorkspaceSemesterOptions.Clear();
                WorkspaceSemesterOptions.Add(new(0, "All Semesters"));
                foreach (var sem in semesters)
                {
                    var label = sem.IsCurrent
                        ? $"{sem.Name} (Current)"
                        : sem.IsArchived
                            ? $"{sem.Name} (Archived)"
                            : sem.Name;
                    WorkspaceSemesterOptions.Add(new(sem.Id, label));
                }

                var activeId = _semesterService.ActiveWorkspaceSemesterId ?? 0;
                var nextSelected = WorkspaceSemesterOptions.FirstOrDefault(o => o.Value == activeId)
                    ?? WorkspaceSemesterOptions[0];
                // Force PropertyChanged after Clear()+Add() so ComboBox re-binds even when record equality matches.
                _selectedWorkspaceSemester = nextSelected;
                OnPropertyChanged(nameof(SelectedWorkspaceSemester));
                OnPropertyChanged(nameof(HasWorkspaceSemesters));
            }
            finally
            {
                _suppressSemesterSync = false;
            }
        }
        catch (OperationCanceledException)
        {
            // Ignore shutdown cancellations cleanly.
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"MainViewModel.RefreshWorkspaceSemestersAsync failed: {ex.Message}");
        }
    }

    private void OnSemesterServiceActiveChanged(int? semesterId)
    {
        var targetValue = semesterId ?? 0;
        var match = WorkspaceSemesterOptions.FirstOrDefault(o => o.Value == targetValue);
        if (match is not null && SelectedWorkspaceSemester?.Value != match.Value)
        {
            _suppressSemesterSync = true;
            try
            {
                SelectedWorkspaceSemester = match;
            }
            finally
            {
                _suppressSemesterSync = false;
            }
        }
        else if (match is null && _semesterService is not null)
        {
            _ = RefreshWorkspaceSemestersAsync(initializeSelection: false);
        }

        if (CurrentPage is WorkspacePageViewModelBase workspacePage)
        {
            workspacePage.RefreshWorkspaceSection();
        }
    }

    private void OnSemestersListChanged() =>
        _ = RefreshWorkspaceSemestersAsync(initializeSelection: false);

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Interlocked.Exchange(ref _globalSearchCts, null)?.Cancel();

        _navigationService.CurrentPageChanged -= OnNavigationPageChanged;
        _themeService.ThemeChanged -= OnThemeChanged;
        _themeService.GlassThemeChanged -= OnGlassThemeChanged;
        _authService.AuthStateChanged -= OnAuthStateChanged;
        if (_appUpdateService is not null)
        {
            _appUpdateService.UpdateStateChanged -= OnUpdateStateChanged;
        }
        if (_semesterService is not null)
        {
            _semesterService.ActiveSemesterChanged -= OnSemesterServiceActiveChanged;
            _semesterService.SemestersChanged -= OnSemestersListChanged;
        }
        if (_focusTimerService is not null)
        {
            _focusTimerService.StateChanged -= OnFocusTimerStateChanged;
            _focusTimerService.SessionCompleted -= OnFocusTimerSessionCompleted;
        }
        if (_reminderSchedulerService is not null)
        {
            _reminderSchedulerService.NotificationsChanged -= OnNotificationsChanged;
        }

        AuthViewModel.OnNavigatedFrom();
        _navigationService.Reset();
    }
}

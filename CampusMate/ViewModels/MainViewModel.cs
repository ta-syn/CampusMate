using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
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

    private CancellationTokenSource? _globalSearchCts;
    private bool _suppressSemesterSync;
    private SelectionOption<int>? _selectedWorkspaceSemester;
    private BaseViewModel? _currentPage;
    private AppSection _currentSection;
    private string _currentPageTitle = string.Empty;
    private string _currentPageSubtitle = string.Empty;
    private string _statusMessage = string.Empty;
    private string _globalSearchText = string.Empty;
    private string _globalSearchSummary = string.Empty;
    private bool _isGlobalSearchOpen;
    private bool _isGlobalSearchBusy;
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
        ISemesterService? semesterService = null)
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
        AuthViewModel = authViewModel;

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
        OpenProfileCommand = new RelayCommand(() => Navigate(AppSection.Profile));
        OpenUpdatesSettingsCommand = new RelayCommand(() => Navigate(AppSection.Settings));
        LogoutCommand = new RelayCommand(Logout);
        OpenGlobalSearchResultCommand = new RelayCommand<GlobalSearchResultItem>(OpenGlobalSearchResult);
        ClearGlobalSearchCommand = new RelayCommand(ClearGlobalSearch);
        CloseGlobalSearchCommand = new RelayCommand(CloseGlobalSearch);
        ReopenGlobalSearchCommand = new RelayCommand(ReopenGlobalSearch);

        _navigationService.CurrentPageChanged += OnNavigationPageChanged;
        _themeService.ThemeChanged += OnThemeChanged;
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

        if (_authService.IsAuthenticated)
        {
            _ = RefreshWorkspaceSemestersAsync(initializeSelection: true);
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
    public string GlobalSearchPlaceholder =>
        OperatingSystem.IsMacOS() ? "Global search... (⌘K)" : "Global search... (Ctrl+K)";

    public IReadOnlyList<NavigationGroupViewModel> NavigationGroups { get; }
    public ObservableCollection<NavigationItemViewModel> NavigationItems { get; }
    public ObservableCollection<GlobalSearchResultItem> GlobalSearchResults { get; } = [];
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
    public IRelayCommand OpenProfileCommand { get; }
    public IRelayCommand OpenUpdatesSettingsCommand { get; }
    public IRelayCommand LogoutCommand { get; }
    public IRelayCommand<GlobalSearchResultItem> OpenGlobalSearchResultCommand { get; }
    public IRelayCommand ClearGlobalSearchCommand { get; }
    public IRelayCommand CloseGlobalSearchCommand { get; }
    public IRelayCommand ReopenGlobalSearchCommand { get; }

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

    private async Task RunGlobalSearchAsync(string query, bool immediate = false)
    {
        _globalSearchCts?.Cancel();
        _globalSearchCts?.Dispose();
        _globalSearchCts = null;

        var trimmed = query.Trim();
        if (!IsAuthenticated || string.IsNullOrWhiteSpace(trimmed))
        {
            ResetGlobalSearchState(clearQueryText: false);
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
            if (ReferenceEquals(_globalSearchCts, cts))
            {
                IsGlobalSearchBusy = false;
                UpdateGlobalSearchResultProperties();
            }
        }
    }

    private void ResetGlobalSearchState(bool clearQueryText)
    {
        _globalSearchCts?.Cancel();
        _globalSearchCts?.Dispose();
        _globalSearchCts = null;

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
            _ = RefreshWorkspaceSemestersAsync(initializeSelection: true);
            if (CurrentPage is null)
            {
                _navigationService.NavigateTo(AppSection.Dashboard);
            }

            return;
        }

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

    private void OnThemeChanged(AppThemeMode _)
    {
        OnPropertyChanged(nameof(CurrentThemeMode));
        OnPropertyChanged(nameof(IsDarkTheme));
        OnPropertyChanged(nameof(ThemeButtonLabel));
        OnPropertyChanged(nameof(ThemeIconKey));
    }

    private void OnUpdateStateChanged(AppUpdateCheckResult _)
    {
        OnPropertyChanged(nameof(IsUpdateAvailable));
        OnPropertyChanged(nameof(UpdateBadgeText));
        OnPropertyChanged(nameof(UpdateBadgeTooltip));
    }

    private void OnNavigationPageChanged(AppSection section, BaseViewModel page)
    {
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

        if (IsAuthenticated && _semesterService is not null)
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
                SelectedWorkspaceSemester = WorkspaceSemesterOptions.FirstOrDefault(o => o.Value == activeId)
                    ?? WorkspaceSemesterOptions[0];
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
        _globalSearchCts?.Cancel();
        _globalSearchCts?.Dispose();
        _globalSearchCts = null;

        _navigationService.CurrentPageChanged -= OnNavigationPageChanged;
        _themeService.ThemeChanged -= OnThemeChanged;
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

        AuthViewModel.OnNavigatedFrom();
        _navigationService.Reset();
    }
}

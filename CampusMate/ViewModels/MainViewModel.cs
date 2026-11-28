using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CampusMate.Models;
using CampusMate.Services;
using CommunityToolkit.Mvvm.Input;

namespace CampusMate.ViewModels;

/// <summary>
/// Root shell ViewModel coordinating offline authentication gating, grouped sidebar navigation,
/// active page state, theme switching, and sign-out/lock cleanup.
/// </summary>
public sealed class MainViewModel : BaseViewModel
{
    private readonly INavigationService _navigationService;
    private readonly IAppInfoService _appInfoService;
    private readonly IThemeService _themeService;
    private readonly IAuthService _authService;

    private BaseViewModel? _currentPage;
    private AppSection _currentSection;
    private string _currentPageTitle = string.Empty;
    private string _currentPageSubtitle = string.Empty;
    private string _statusMessage = string.Empty;

    public MainViewModel(
        INavigationService navigationService,
        IAppInfoService appInfoService,
        IThemeService themeService,
        IAuthService authService,
        AuthViewModel authViewModel)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        ArgumentNullException.ThrowIfNull(appInfoService);
        ArgumentNullException.ThrowIfNull(themeService);
        ArgumentNullException.ThrowIfNull(authService);
        ArgumentNullException.ThrowIfNull(authViewModel);

        _navigationService = navigationService;
        _appInfoService = appInfoService;
        _themeService = themeService;
        _authService = authService;
        AuthViewModel = authViewModel;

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
            new(AppSection.Settings, "Settings", "IconSettings", "Appearance, environment, storage & security")
        ]);

        NavigationGroups = [mainGroup, academicsGroup, productivityGroup, systemGroup];
        NavigationItems = new ObservableCollection<NavigationItemViewModel>(
            NavigationGroups.SelectMany(group => group.Items));

        NavigateCommand = new RelayCommand<AppSection>(Navigate);
        ToggleThemeCommand = new RelayCommand(ToggleTheme);
        OpenProfileCommand = new RelayCommand(() => Navigate(AppSection.Profile));
        LogoutCommand = new RelayCommand(Logout);

        _navigationService.CurrentPageChanged += OnNavigationPageChanged;
        _themeService.ThemeChanged += OnThemeChanged;
        _authService.AuthStateChanged += OnAuthStateChanged;

        if (_authService.IsAuthenticated)
        {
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

    public bool IsAuthenticated => _authService.IsAuthenticated;
    public bool ShowAuthGate => !IsAuthenticated;
    public string SignedInStudentName => _authService.CurrentStudent?.FullName ?? "Student";
    public string SignedInStudentMeta => _authService.CurrentStudent is { } student
        ? $"{student.StudentId} · {student.Department}"
        : "Signed Out";

    public string WindowTitle => _appInfoService.ApplicationName;
    public string AppSubtitle => _appInfoService.Subtitle;
    public string PhaseBadge => _appInfoService.PhaseStatus;
    public string AppVersionLabel => $"v{_appInfoService.Version} · {_appInfoService.TargetFramework}";

    public IReadOnlyList<NavigationGroupViewModel> NavigationGroups { get; }
    public ObservableCollection<NavigationItemViewModel> NavigationItems { get; }

    public IRelayCommand<AppSection> NavigateCommand { get; }
    public IRelayCommand ToggleThemeCommand { get; }
    public IRelayCommand OpenProfileCommand { get; }
    public IRelayCommand LogoutCommand { get; }

    public bool IsDarkTheme => _themeService.IsDarkTheme;
    public string ThemeButtonLabel => IsDarkTheme ? "Light" : "Dark";
    public string ThemeIconKey => IsDarkTheme ? "IconSun" : "IconMoon";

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
        if (!IsAuthenticated)
        {
            return;
        }

        _navigationService.NavigateTo(section);
    }

    private void ToggleTheme() => _themeService.ToggleTheme();

    private void Logout() => _authService.Logout();

    private void OnAuthStateChanged(Student? student)
    {
        OnPropertyChanged(nameof(IsAuthenticated));
        OnPropertyChanged(nameof(ShowAuthGate));
        OnPropertyChanged(nameof(SignedInStudentName));
        OnPropertyChanged(nameof(SignedInStudentMeta));

        if (student is not null)
        {
            _navigationService.NavigateTo(AppSection.Dashboard);
            return;
        }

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

    private void OnThemeChanged(AppThemeMode _)
    {
        OnPropertyChanged(nameof(IsDarkTheme));
        OnPropertyChanged(nameof(ThemeButtonLabel));
        OnPropertyChanged(nameof(ThemeIconKey));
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
    }
}

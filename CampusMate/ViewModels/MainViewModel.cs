using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CampusMate.Models;
using CampusMate.Services;
using CommunityToolkit.Mvvm.Input;

namespace CampusMate.ViewModels;

/// <summary>
/// Root shell ViewModel coordinating grouped sidebar navigation, active page state,
/// theme switching, and header actions.
/// </summary>
public sealed class MainViewModel : BaseViewModel
{
    private readonly INavigationService _navigationService;
    private readonly IAppInfoService _appInfoService;
    private readonly IThemeService _themeService;

    private BaseViewModel? _currentPage;
    private AppSection _currentSection;
    private string _currentPageTitle = string.Empty;
    private string _currentPageSubtitle = string.Empty;
    private string _statusMessage = string.Empty;

    public MainViewModel(
        INavigationService navigationService,
        IAppInfoService appInfoService,
        IThemeService themeService)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        ArgumentNullException.ThrowIfNull(appInfoService);
        ArgumentNullException.ThrowIfNull(themeService);

        _navigationService = navigationService;
        _appInfoService = appInfoService;
        _themeService = themeService;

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
            new(AppSection.Settings, "Settings", "IconSettings", "Appearance, environment & UI patterns")
        ]);

        NavigationGroups = [mainGroup, academicsGroup, productivityGroup, systemGroup];
        NavigationItems = new ObservableCollection<NavigationItemViewModel>(
            NavigationGroups.SelectMany(group => group.Items));

        NavigateCommand = new RelayCommand<AppSection>(Navigate);
        ToggleThemeCommand = new RelayCommand(ToggleTheme);
        OpenProfileCommand = new RelayCommand(() => Navigate(AppSection.Profile));

        _navigationService.CurrentPageChanged += OnNavigationPageChanged;
        _themeService.ThemeChanged += OnThemeChanged;

        _navigationService.NavigateTo(AppSection.Dashboard);
    }

    public string WindowTitle => _appInfoService.ApplicationName;
    public string AppSubtitle => _appInfoService.Subtitle;
    public string PhaseBadge => _appInfoService.PhaseStatus;
    public string AppVersionLabel => $"v{_appInfoService.Version} · {_appInfoService.TargetFramework}";

    public IReadOnlyList<NavigationGroupViewModel> NavigationGroups { get; }
    public ObservableCollection<NavigationItemViewModel> NavigationItems { get; }

    public IRelayCommand<AppSection> NavigateCommand { get; }
    public IRelayCommand ToggleThemeCommand { get; }
    public IRelayCommand OpenProfileCommand { get; }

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

    private void Navigate(AppSection section) => _navigationService.NavigateTo(section);

    private void ToggleTheme() => _themeService.ToggleTheme();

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

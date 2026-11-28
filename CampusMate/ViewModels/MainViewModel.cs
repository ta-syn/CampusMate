using System;
using System.Collections.ObjectModel;
using System.Linq;
using CampusMate.Models;
using CampusMate.Services;
using CommunityToolkit.Mvvm.Input;

namespace CampusMate.ViewModels;

/// <summary>
/// Root shell ViewModel coordinating sidebar navigation, active page state, and window metadata.
/// </summary>
public sealed class MainViewModel : BaseViewModel
{
    private readonly INavigationService _navigationService;
    private readonly IAppInfoService _appInfoService;

    private BaseViewModel? _currentPage;
    private AppSection _currentSection;
    private string _currentPageTitle = string.Empty;
    private string _currentPageSubtitle = string.Empty;
    private string _statusMessage = string.Empty;

    public MainViewModel(INavigationService navigationService, IAppInfoService appInfoService)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        ArgumentNullException.ThrowIfNull(appInfoService);

        _navigationService = navigationService;
        _appInfoService = appInfoService;

        NavigationItems = new ObservableCollection<NavigationItemViewModel>(
        [
            new(AppSection.Dashboard, "Dashboard", "DB", "Welcome overview & shell summary"),
            new(AppSection.Profile, "Student Profile", "SP", "Personal & academic details"),
            new(AppSection.Courses, "Courses", "CR", "Enrolled subjects & credits"),
            new(AppSection.Routine, "Class Routine", "RT", "Weekly timetable & rooms"),
            new(AppSection.Attendance, "Attendance", "AT", "Presence logs & percentages"),
            new(AppSection.Assignments, "Assignments", "AS", "Deadlines & submission status"),
            new(AppSection.Exams, "Exams", "EX", "Upcoming exams & checklists"),
            new(AppSection.Notes, "Notes", "NT", "Lecture notes & summaries"),
            new(AppSection.StudyPlanner, "Study Planner", "PL", "Daily goals & focus blocks"),
            new(AppSection.Settings, "Settings", "ST", "Preferences & environment info")
        ]);

        NavigateCommand = new RelayCommand<AppSection>(Navigate);

        _navigationService.CurrentPageChanged += OnNavigationPageChanged;
        _navigationService.NavigateTo(AppSection.Dashboard);
    }

    public string WindowTitle => _appInfoService.ApplicationName;
    public string AppSubtitle => _appInfoService.Subtitle;
    public string PhaseBadge => _appInfoService.PhaseStatus;
    public string AppVersionLabel => $"v{_appInfoService.Version} · {_appInfoService.TargetFramework}";

    public ObservableCollection<NavigationItemViewModel> NavigationItems { get; }

    public IRelayCommand<AppSection> NavigateCommand { get; }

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
        _navigationService.NavigateTo(section);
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

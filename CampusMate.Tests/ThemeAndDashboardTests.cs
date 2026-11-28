using System;
using System.Collections.Generic;
using System.Linq;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

public class ThemeAndDashboardTests
{
    private static ServiceProvider CreateTestProvider()
    {
        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void ThemeService_TogglesBetweenLightAndDark_AndNotifiesSubscribers()
    {
        AppThemeMode? appliedTheme = null;
        var themeService = new ThemeService(mode => appliedTheme = mode);

        var notifications = new List<AppThemeMode>();
        themeService.ThemeChanged += mode => notifications.Add(mode);

        Assert.Equal(AppThemeMode.Light, themeService.CurrentTheme);
        Assert.False(themeService.IsDarkTheme);

        themeService.ToggleTheme();
        Assert.Equal(AppThemeMode.Dark, themeService.CurrentTheme);
        Assert.True(themeService.IsDarkTheme);
        Assert.Equal(AppThemeMode.Dark, appliedTheme);

        themeService.ToggleTheme();
        Assert.Equal(AppThemeMode.Light, themeService.CurrentTheme);
        Assert.False(themeService.IsDarkTheme);
        Assert.Equal([AppThemeMode.Dark, AppThemeMode.Light], notifications);
    }

    [Fact]
    public void MainViewModel_HasExpectedSidebarGroups_AndCommandsWork()
    {
        using var provider = CreateTestProvider();
        var mainVm = provider.GetRequiredService<MainViewModel>();

        Assert.Equal(
            ["MAIN", "ACADEMICS", "PRODUCTIVITY", "SYSTEM"],
            mainVm.NavigationGroups.Select(g => g.GroupTitle).ToArray());

        var groupedSections = mainVm.NavigationGroups
            .SelectMany(g => g.Items)
            .Select(i => i.Section)
            .ToList();

        Assert.Equal(Enum.GetValues<AppSection>().Length, groupedSections.Count);
        foreach (var section in Enum.GetValues<AppSection>())
        {
            Assert.Contains(section, groupedSections);
        }

        // Verify Theme Toggle Command & UI properties
        var changed = new HashSet<string?>();
        mainVm.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        Assert.False(mainVm.IsDarkTheme);
        Assert.Equal("Dark", mainVm.ThemeButtonLabel);
        Assert.Equal("IconMoon", mainVm.ThemeIconKey);

        mainVm.ToggleThemeCommand.Execute(null);

        Assert.True(mainVm.IsDarkTheme);
        Assert.Equal("Light", mainVm.ThemeButtonLabel);
        Assert.Equal("IconSun", mainVm.ThemeIconKey);
        Assert.Contains(nameof(MainViewModel.IsDarkTheme), changed);
        Assert.Contains(nameof(MainViewModel.ThemeButtonLabel), changed);

        // Verify Profile Shortcut Command
        mainVm.OpenProfileCommand.Execute(null);
        Assert.Equal(AppSection.Profile, mainVm.CurrentSection);
        Assert.IsType<ProfileViewModel>(mainVm.CurrentPage);
    }

    [Fact]
    public void DashboardAndSettingsViewModels_ExposePreviewAndThemeState()
    {
        using var provider = CreateTestProvider();
        var dashboardVm = provider.GetRequiredService<DashboardViewModel>();
        var settingsVm = provider.GetRequiredService<SettingsViewModel>();

        Assert.Equal("Welcome to CampusMate", dashboardVm.GreetingHeading);
        Assert.Equal("Your Personal University Life Manager", dashboardVm.GreetingSubheading);
        Assert.Equal(4, dashboardVm.SummaryMetrics.Count);
        Assert.NotEmpty(dashboardVm.TodaysSchedule);
        Assert.NotEmpty(dashboardVm.UpcomingTasks);
        Assert.NotEmpty(dashboardVm.AttendanceOverview);
        Assert.NotEmpty(dashboardVm.RecentActivity);

        settingsVm.SetDarkThemeCommand.Execute(null);
        Assert.True(settingsVm.IsDarkTheme);
        Assert.Contains("Dark Theme", settingsVm.ActiveThemeLabel);

        settingsVm.SetLightThemeCommand.Execute(null);
        Assert.True(settingsVm.IsLightTheme);
        Assert.Contains("Light Theme", settingsVm.ActiveThemeLabel);
    }
}

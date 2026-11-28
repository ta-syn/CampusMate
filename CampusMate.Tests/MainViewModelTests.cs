using System;
using System.Collections.Generic;
using System.Linq;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

public class MainViewModelTests
{
    private static ServiceProvider CreateTestProvider()
    {
        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void MainViewModel_InitializesOnDashboard_WithWelcomeGreetingAndAllNavigationItems()
    {
        using var provider = CreateTestProvider();
        var mainVm = provider.GetRequiredService<MainViewModel>();

        Assert.Equal("CampusMate", mainVm.WindowTitle);
        Assert.Equal("Your Personal University Life Manager", mainVm.AppSubtitle);
        Assert.Equal(AppSection.Dashboard, mainVm.CurrentSection);
        Assert.Equal("Dashboard", mainVm.CurrentPageTitle);
        Assert.Equal("Active Section: Dashboard", mainVm.StatusMessage);

        var dashboard = Assert.IsType<DashboardViewModel>(mainVm.CurrentPage);
        Assert.Equal("Welcome to CampusMate", dashboard.Title);
        Assert.Equal("Your Personal University Life Manager", dashboard.Subtitle);

        var allSections = Enum.GetValues<AppSection>();
        Assert.Equal(allSections.Length, mainVm.NavigationItems.Count);
        foreach (var section in allSections)
        {
            Assert.Contains(mainVm.NavigationItems, item => item.Section == section);
        }

        Assert.Single(mainVm.NavigationItems, item => item.IsSelected);
        Assert.True(mainVm.NavigationItems.First(item => item.Section == AppSection.Dashboard).IsSelected);
    }

    [Fact]
    public void NavigateCommand_SwitchesEveryDestination_AndNotifiesUiBoundProperties()
    {
        using var provider = CreateTestProvider();
        var mainVm = provider.GetRequiredService<MainViewModel>();

        var changedProperties = new HashSet<string?>();
        mainVm.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);

        foreach (var section in Enum.GetValues<AppSection>())
        {
            Assert.True(mainVm.NavigateCommand.CanExecute(section));
            mainVm.NavigateCommand.Execute(section);

            Assert.Equal(section, mainVm.CurrentSection);
            Assert.NotNull(mainVm.CurrentPage);

            var selectedItems = mainVm.NavigationItems.Where(i => i.IsSelected).ToList();
            Assert.Single(selectedItems);
            Assert.Equal(section, selectedItems[0].Section);
            Assert.Equal(selectedItems[0].Title, mainVm.CurrentPageTitle);
            Assert.Equal($"Active Section: {selectedItems[0].Title}", mainVm.StatusMessage);
        }

        Assert.Contains(nameof(MainViewModel.CurrentPage), changedProperties);
        Assert.Contains(nameof(MainViewModel.CurrentPageTitle), changedProperties);
        Assert.Contains(nameof(MainViewModel.CurrentPageSubtitle), changedProperties);
        Assert.Contains(nameof(MainViewModel.StatusMessage), changedProperties);
    }
}

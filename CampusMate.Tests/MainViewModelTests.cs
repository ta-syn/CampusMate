using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

[Collection("AvaloniaUiState")]
public sealed class MainViewModelTests : IDisposable
{
    private readonly List<string> _tempDbPaths = [];

    private ServiceProvider CreateTestProvider()
    {
        var tempDbPath = Path.Combine(
            Path.GetTempPath(),
            "CampusMateTests",
            $"mainvm_test_{Guid.NewGuid():N}.db");
        _tempDbPaths.Add(tempDbPath);

        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, tempDbPath);
        var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync().GetAwaiter().GetResult();
        return provider;
    }

    public void Dispose()
    {
        foreach (var path in _tempDbPaths)
        {
            var dir = Path.GetDirectoryName(path);
            if (dir is not null && Directory.Exists(dir))
            {
                foreach (var file in Directory.GetFiles(dir, $"{Path.GetFileName(path)}*"))
                {
                    try { File.Delete(file); } catch { /* ignore cleanup races */ }
                }
            }
        }
    }

    [Fact]
    public async Task MainViewModel_StartsAtRegistrationGate_UnlocksDashboardAfterAuth_AndRelocksOnLogout()
    {
        var ct = TestContext.Current.CancellationToken;
        using var provider = CreateTestProvider();
        var mainVm = provider.GetRequiredService<MainViewModel>();
        await mainVm.AuthInitializationTask;

        Assert.Equal("CampusMate", mainVm.WindowTitle);
        Assert.Equal("Your Personal University Life Manager", mainVm.AppSubtitle);
        Assert.Contains("v1.2.0", mainVm.AppVersionLabel);
        Assert.Equal("Release v1.2.0 · Ready", mainVm.PhaseBadge);

        // Fresh empty database requires registration first and blocks workspace routes until signed in
        Assert.False(mainVm.IsAuthenticated);
        Assert.True(mainVm.ShowAuthGate);
        Assert.Equal(AuthMode.Register, mainVm.AuthViewModel.Mode);
        Assert.Null(mainVm.CurrentPage);

        mainVm.NavigateCommand.Execute(AppSection.Courses);
        Assert.Null(mainVm.CurrentPage);

        // Register offline account cleanly
        mainVm.AuthViewModel.FullNameInput = "Nishan Rahman";
        mainVm.AuthViewModel.StudentIdInput = "2023-1-60-001";
        mainVm.AuthViewModel.EmailInput = "nishan@university.edu";
        mainVm.AuthViewModel.DepartmentInput = "CSE";
        mainVm.AuthViewModel.UniversityInput = "CampusMate University";
        mainVm.AuthViewModel.SemesterInput = "Fall 2026";
        mainVm.AuthViewModel.PasswordInput = "Campus@123";
        mainVm.AuthViewModel.ConfirmPasswordInput = "Campus@123";

        Assert.True(await mainVm.AuthViewModel.SubmitRegistrationAsync(ct));

        Assert.True(mainVm.IsAuthenticated);
        Assert.False(mainVm.ShowAuthGate);
        Assert.Equal("Nishan Rahman", mainVm.SignedInStudentName);
        Assert.Equal("2023-1-60-001 · CSE", mainVm.SignedInStudentMeta);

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

        // Logout returns safely to Login mode and clears workspace state
        mainVm.LogoutCommand.Execute(null);
        await mainVm.AuthInitializationTask;

        Assert.False(mainVm.IsAuthenticated);
        Assert.True(mainVm.ShowAuthGate);
        Assert.Null(mainVm.CurrentPage);
        Assert.Equal(AuthMode.Login, mainVm.AuthViewModel.Mode);
        Assert.DoesNotContain(mainVm.NavigationItems, item => item.IsSelected);
    }

    [Fact]
    public async Task NavigateCommand_SwitchesEveryDestination_AndNotifiesUiBoundProperties()
    {
        var ct = TestContext.Current.CancellationToken;
        using var provider = CreateTestProvider();
        var authSvc = provider.GetRequiredService<IAuthService>();
        await authSvc.RegisterAsync(new RegisterStudentInput(
            "Nishan Rahman",
            "2023-1-60-001",
            "nishan@university.edu",
            "CSE",
            "CampusMate Uni",
            "Fall 2026",
            "Secret123",
            "Secret123"), ct);

        var mainVm = provider.GetRequiredService<MainViewModel>();
        await mainVm.AuthInitializationTask;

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

        // Re-selecting the already active section is a no-op and does not reset/remount CurrentPage
        var activePageBefore = mainVm.CurrentPage;
        mainVm.NavigateCommand.Execute(AppSection.Settings);
        Assert.Same(activePageBefore, mainVm.CurrentPage);

        // Dispose unsubscribes AuthViewModel from ThemeService cleanly
        var authChangedNotifications = 0;
        mainVm.AuthViewModel.PropertyChanged += (_, _) => authChangedNotifications++;
        mainVm.Dispose();
        provider.GetRequiredService<IThemeService>().ToggleTheme();
        Assert.Equal(0, authChangedNotifications);
    }
}

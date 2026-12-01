using System;
using System.Diagnostics;
using System.Threading.Tasks;
using CampusMate.Models;
using CampusMate.ViewModels;

namespace CampusMate.Services;

/// <summary>
/// Default navigation service that resolves page ViewModels via an injected factory
/// and notifies subscribers whenever the active section changes.
/// </summary>
public sealed class NavigationService : INavigationService
{
    private readonly Func<AppSection, BaseViewModel> _viewModelFactory;

    public NavigationService(Func<AppSection, BaseViewModel> viewModelFactory)
    {
        ArgumentNullException.ThrowIfNull(viewModelFactory);
        _viewModelFactory = viewModelFactory;
    }

    public BaseViewModel? CurrentPage { get; private set; }

    public AppSection CurrentSection { get; private set; }

    public Task PendingNavigationTask { get; private set; } = Task.CompletedTask;

    public event Action<AppSection, BaseViewModel>? CurrentPageChanged;

    public void NavigateTo(AppSection section, object? parameter = null)
    {
        var previousPage = CurrentPage;
        var nextPage = _viewModelFactory(section)
            ?? throw new InvalidOperationException(
                $"ViewModel factory returned null for section '{section}'.");

        CurrentSection = section;
        CurrentPage = nextPage;
        CurrentPageChanged?.Invoke(section, nextPage);

        if (!ReferenceEquals(previousPage, nextPage))
        {
            previousPage?.OnNavigatedFrom();
        }

        PendingNavigationTask = InvokeNavigatedToSafeAsync(nextPage, parameter);
    }

    public void Reset()
    {
        var previousPage = CurrentPage;
        CurrentPage = null;
        previousPage?.OnNavigatedFrom();
    }

    private static async Task InvokeNavigatedToSafeAsync(BaseViewModel page, object? parameter)
    {
        try
        {
            await page.OnNavigatedToAsync(parameter);
        }
        catch (OperationCanceledException)
        {
            // Ignore cancellation when switching pages mid-navigation.
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"NavigationService.OnNavigatedToAsync failed: {ex.Message}");
        }
    }
}

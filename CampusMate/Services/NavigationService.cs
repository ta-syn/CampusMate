using System;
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

    public event Action<AppSection, BaseViewModel>? CurrentPageChanged;

    public void NavigateTo(AppSection section)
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
    }

    public void Reset()
    {
        var previousPage = CurrentPage;
        CurrentPage = null;
        previousPage?.OnNavigatedFrom();
    }
}

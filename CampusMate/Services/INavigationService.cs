using System;
using System.Threading.Tasks;
using CampusMate.Models;
using CampusMate.ViewModels;

namespace CampusMate.Services;

/// <summary>
/// Coordinates page switching between registered CampusMate sections.
/// </summary>
public interface INavigationService
{
    BaseViewModel? CurrentPage { get; }

    AppSection CurrentSection { get; }

    Task PendingNavigationTask { get; }

    event Action<AppSection, BaseViewModel>? CurrentPageChanged;

    void NavigateTo(AppSection section, object? parameter = null);

    void Reset();
}

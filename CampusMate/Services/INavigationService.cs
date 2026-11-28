using System;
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

    event Action<AppSection, BaseViewModel>? CurrentPageChanged;

    void NavigateTo(AppSection section);

    void Reset();
}

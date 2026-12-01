using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;
using CampusMate.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CampusMate.ViewModels;

/// <summary>
/// Interactive view model item representing one of the 10 ShareBox color themes
/// with visual preview swatches and active selection state.
/// </summary>
public sealed class ThemeOptionViewModel : ObservableObject
{
    private bool _isSelected;

    public ThemeOptionViewModel(ThemeDefinition definition, bool isSelected)
    {
        Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        _isSelected = isSelected;

        PrimarySwatchBrush = new SolidColorBrush(Color.Parse(definition.PreviewSwatches.Primary));
        SecondarySwatchBrush = new SolidColorBrush(Color.Parse(definition.PreviewSwatches.Secondary));
        AccentSwatchBrush = new SolidColorBrush(Color.Parse(definition.PreviewSwatches.Accent));
        LightSurfaceSwatchBrush = new SolidColorBrush(Color.Parse(definition.PreviewSwatches.LightSurface));
        DarkSurfaceSwatchBrush = new SolidColorBrush(Color.Parse(definition.PreviewSwatches.DarkSurface));
    }

    public ThemeDefinition Definition { get; }

    public AppColorTheme Id => Definition.Id;
    public string Key => Definition.Key;
    public string SeriesCode => Definition.SeriesCode;
    public string Name => Definition.Name;
    public string Tagline => Definition.Tagline;
    public string Description => Definition.Description;
    public bool IsDefault => Definition.IsDefault;
    public string DisplayTitle => Definition.IsDefault ? $"{Definition.Name} (Default)" : Definition.Name;

    public IBrush PrimarySwatchBrush { get; }
    public IBrush SecondarySwatchBrush { get; }
    public IBrush AccentSwatchBrush { get; }
    public IBrush LightSurfaceSwatchBrush { get; }
    public IBrush DarkSurfaceSwatchBrush { get; }

    public bool IsSelected
    {
        get => _isSelected;
        private set => SetProperty(ref _isSelected, value);
    }

    public void UpdateSelected(AppColorTheme activeColorTheme) => IsSelected = Id == activeColorTheme;

    public static IReadOnlyList<ThemeOptionViewModel> CreateCatalogOptions(
        IEnumerable<ThemeDefinition> definitions,
        AppColorTheme activeColorTheme) =>
        definitions
            .Select(def => new ThemeOptionViewModel(def, def.Id == activeColorTheme))
            .ToList();

    public static void SyncSelection(
        IEnumerable<ThemeOptionViewModel> options,
        AppColorTheme activeColorTheme)
    {
        foreach (var option in options)
        {
            option.UpdateSelected(activeColorTheme);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;
using CampusMate.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CampusMate.ViewModels;

/// <summary>
/// Observable option item representing a one-click Glass preset inside Settings -> Appearance &amp; Theme.
/// </summary>
public sealed class GlassPresetOptionViewModel : ObservableObject
{
    private bool _isSelected;

    public GlassPresetOptionViewModel(GlassPresetDefinition definition, bool isSelected)
    {
        Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        _isSelected = isSelected;
    }

    public GlassPresetDefinition Definition { get; }
    public GlassPresetKind Kind => Definition.Kind;
    public string Name => Definition.Name;
    public string Summary => Definition.Summary;

    public bool IsSelected
    {
        get => _isSelected;
        private set => SetProperty(ref _isSelected, value);
    }

    public static IReadOnlyList<GlassPresetOptionViewModel> CreateAll(GlassPresetKind active) =>
        GlassPresetDefinition.All
            .Select(def => new GlassPresetOptionViewModel(def, def.Kind == active))
            .ToList();

    public static void SyncSelection(IEnumerable<GlassPresetOptionViewModel> options, GlassPresetKind active)
    {
        foreach (var option in options)
        {
            option.IsSelected = option.Kind == active;
        }
    }
}

/// <summary>
/// Observable option item representing a selectable Glass backdrop source (studio gradients, custom photo, or OS Desktop Acrylic).
/// </summary>
public sealed class GlassBackdropOptionViewModel : ObservableObject
{
    private bool _isSelected;
    private IBrush _previewBrush;

    public GlassBackdropOptionViewModel(GlassBackdropDefinition definition, bool isDark, bool isSelected)
    {
        Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        _isSelected = isSelected;
        _previewBrush = definition.BuildPreviewBrush(isDark);
    }

    public GlassBackdropDefinition Definition { get; }
    public GlassBackdropKind Kind => Definition.Kind;
    public string Name => Definition.Name;
    public string Subtitle => Definition.Subtitle;
    public bool IsCustomImage => Kind == GlassBackdropKind.CustomImage;
    public bool IsOsDesktop => Kind == GlassBackdropKind.OsDesktopAcrylic;

    public bool IsSelected
    {
        get => _isSelected;
        private set => SetProperty(ref _isSelected, value);
    }

    public IBrush PreviewBrush
    {
        get => _previewBrush;
        private set => SetProperty(ref _previewBrush, value);
    }

    public static IReadOnlyList<GlassBackdropOptionViewModel> CreateAll(GlassBackdropKind active, bool isDark) =>
        GlassBackdropDefinition.All
            .Select(def => new GlassBackdropOptionViewModel(def, isDark, def.Kind == active))
            .ToList();

    public static void SyncAll(
        IEnumerable<GlassBackdropOptionViewModel> options,
        GlassBackdropKind active,
        bool isDark)
    {
        foreach (var option in options)
        {
            option.IsSelected = option.Kind == active;
            option.PreviewBrush = option.Definition.BuildPreviewBrush(isDark);
        }
    }
}

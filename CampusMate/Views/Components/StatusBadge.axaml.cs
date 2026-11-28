using Avalonia;
using Avalonia.Controls;
using CampusMate.Models;

namespace CampusMate.Views.Components;

/// <summary>
/// Theme-reactive semantic status pill pairing a shape dot indicator with clear text.
/// </summary>
public partial class StatusBadge : UserControl
{
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<StatusBadge, string?>(nameof(Text));

    public static readonly StyledProperty<SemanticTone> ToneProperty =
        AvaloniaProperty.Register<StatusBadge, SemanticTone>(nameof(Tone), SemanticTone.Neutral);

    public static readonly StyledProperty<bool> ShowDotProperty =
        AvaloniaProperty.Register<StatusBadge, bool>(nameof(ShowDot), true);

    public StatusBadge()
    {
        InitializeComponent();
        ApplyToneClass(Tone);
    }

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public SemanticTone Tone
    {
        get => GetValue(ToneProperty);
        set => SetValue(ToneProperty, value);
    }

    public bool ShowDot
    {
        get => GetValue(ShowDotProperty);
        set => SetValue(ShowDotProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ToneProperty)
        {
            ApplyToneClass(change.GetNewValue<SemanticTone>());
        }
    }

    private void ApplyToneClass(SemanticTone tone)
    {
        BadgeBorder.Classes.Set("tone-neutral", tone == SemanticTone.Neutral);
        BadgeBorder.Classes.Set("tone-primary", tone == SemanticTone.Primary);
        BadgeBorder.Classes.Set("tone-accent", tone == SemanticTone.Accent);
        BadgeBorder.Classes.Set("tone-success", tone == SemanticTone.Success);
        BadgeBorder.Classes.Set("tone-warning", tone == SemanticTone.Warning);
        BadgeBorder.Classes.Set("tone-danger", tone == SemanticTone.Danger);
    }
}

using Avalonia;
using Avalonia.Controls;
using CampusMate.Models;

namespace CampusMate.Views.Components;

/// <summary>
/// Reusable metric KPI card used on the Dashboard and future module summaries.
/// </summary>
public partial class SummaryCard : UserControl
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<SummaryCard, string?>(nameof(Title));

    public static readonly StyledProperty<string?> ValueProperty =
        AvaloniaProperty.Register<SummaryCard, string?>(nameof(Value));

    public static readonly StyledProperty<string?> CaptionProperty =
        AvaloniaProperty.Register<SummaryCard, string?>(nameof(Caption));

    public static readonly StyledProperty<string?> IconKeyProperty =
        AvaloniaProperty.Register<SummaryCard, string?>(nameof(IconKey));

    public static readonly StyledProperty<SemanticTone> ToneProperty =
        AvaloniaProperty.Register<SummaryCard, SemanticTone>(nameof(Tone), SemanticTone.Primary);

    public SummaryCard()
    {
        InitializeComponent();
        ApplyToneClass(Tone);
    }

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public string? Caption
    {
        get => GetValue(CaptionProperty);
        set => SetValue(CaptionProperty, value);
    }

    public string? IconKey
    {
        get => GetValue(IconKeyProperty);
        set => SetValue(IconKeyProperty, value);
    }

    public SemanticTone Tone
    {
        get => GetValue(ToneProperty);
        set => SetValue(ToneProperty, value);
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
        IconContainer.Classes.Set("tone-primary", tone == SemanticTone.Primary || tone == SemanticTone.Neutral);
        IconContainer.Classes.Set("tone-accent", tone == SemanticTone.Accent);
        IconContainer.Classes.Set("tone-success", tone == SemanticTone.Success);
        IconContainer.Classes.Set("tone-warning", tone == SemanticTone.Warning);
        IconContainer.Classes.Set("tone-danger", tone == SemanticTone.Danger);
    }
}

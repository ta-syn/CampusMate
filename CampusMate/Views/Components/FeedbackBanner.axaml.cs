using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using CampusMate.Models;

namespace CampusMate.Views.Components;

/// <summary>
/// Reusable status feedback banner displaying success, warning, or error notifications
/// across CRUD pages while adapting to Light and Dark themes.
/// </summary>
public partial class FeedbackBanner : UserControl
{
    public static readonly StyledProperty<string?> MessageProperty =
        AvaloniaProperty.Register<FeedbackBanner, string?>(nameof(Message));

    public static readonly StyledProperty<SemanticTone> ToneProperty =
        AvaloniaProperty.Register<FeedbackBanner, SemanticTone>(nameof(Tone), SemanticTone.Success);

    public static readonly StyledProperty<ICommand?> DismissCommandProperty =
        AvaloniaProperty.Register<FeedbackBanner, ICommand?>(nameof(DismissCommand));

    public FeedbackBanner()
    {
        InitializeComponent();
        UpdateVisualState();
    }

    public string? Message
    {
        get => GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public SemanticTone Tone
    {
        get => GetValue(ToneProperty);
        set => SetValue(ToneProperty, value);
    }

    public ICommand? DismissCommand
    {
        get => GetValue(DismissCommandProperty);
        set => SetValue(DismissCommandProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == MessageProperty || change.Property == ToneProperty)
        {
            UpdateVisualState();
        }
    }

    private void UpdateVisualState()
    {
        BannerRoot.IsVisible = !string.IsNullOrWhiteSpace(Message);

        var isDanger = Tone == SemanticTone.Danger;
        var isWarning = Tone == SemanticTone.Warning;
        var isSuccess = !isDanger && !isWarning;

        BannerRoot.Classes.Set("cm-banner-success", isSuccess);
        BannerRoot.Classes.Set("cm-banner-error", isDanger);
        BannerRoot.Classes.Set("cm-banner-warning", isWarning);

        var brushKey = isDanger ? "DangerBrush" : isWarning ? "WarningBrush" : "SuccessBrush";
        var iconKey = isDanger ? "IconAlertCircle" : isWarning ? "IconWarning" : "IconCheckCircle";

        if (Application.Current is not null)
        {
            if (Application.Current.TryGetResource(brushKey, Application.Current.ActualThemeVariant, out var brushObj) &&
                brushObj is IBrush brush)
            {
                ToneIcon.Foreground = brush;
            }

            if (Application.Current.TryGetResource(iconKey, Application.Current.ActualThemeVariant, out var iconObj) &&
                iconObj is StreamGeometry geometry)
            {
                ToneIcon.Data = geometry;
            }
        }
    }
}
using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using CampusMate.Models;

namespace CampusMate.Views.Components;

/// <summary>
/// Reusable status feedback banner displaying success, warning, or error notifications
/// across CRUD pages while adapting to Light and Dark themes and auto-dismissing success banners cleanly.
/// </summary>
public partial class FeedbackBanner : UserControl
{
    public static readonly StyledProperty<string?> MessageProperty =
        AvaloniaProperty.Register<FeedbackBanner, string?>(nameof(Message));

    public static readonly StyledProperty<SemanticTone> ToneProperty =
        AvaloniaProperty.Register<FeedbackBanner, SemanticTone>(nameof(Tone), SemanticTone.Success);

    public static readonly StyledProperty<ICommand?> DismissCommandProperty =
        AvaloniaProperty.Register<FeedbackBanner, ICommand?>(nameof(DismissCommand));

    public static readonly StyledProperty<bool> AutoDismissSuccessProperty =
        AvaloniaProperty.Register<FeedbackBanner, bool>(nameof(AutoDismissSuccess), true);

    public static readonly StyledProperty<TimeSpan> AutoDismissDelayProperty =
        AvaloniaProperty.Register<FeedbackBanner, TimeSpan>(nameof(AutoDismissDelay), TimeSpan.FromSeconds(2));

    private DispatcherTimer? _autoDismissTimer;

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

    public bool AutoDismissSuccess
    {
        get => GetValue(AutoDismissSuccessProperty);
        set => SetValue(AutoDismissSuccessProperty, value);
    }

    public TimeSpan AutoDismissDelay
    {
        get => GetValue(AutoDismissDelayProperty);
        set => SetValue(AutoDismissDelayProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == MessageProperty ||
            change.Property == ToneProperty ||
            change.Property == AutoDismissSuccessProperty ||
            change.Property == AutoDismissDelayProperty)
        {
            UpdateVisualState();
        }
    }

    private IDisposable? _themeSubscription;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _themeSubscription?.Dispose();
        _themeSubscription = CampusMate.Infrastructure.ThemeResourceHelper.AttachThemeRefresh(this, ApplyThemeToneIcon);
        ApplyThemeToneIcon();
        ScheduleAutoDismissIfNeeded();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _themeSubscription?.Dispose();
        _themeSubscription = null;
        StopAutoDismissTimer();
    }

    private void UpdateVisualState()
    {
        StopAutoDismissTimer();

        BannerRoot.IsVisible = !string.IsNullOrWhiteSpace(Message);

        var isDanger = Tone == SemanticTone.Danger;
        var isWarning = Tone == SemanticTone.Warning;

        BannerRoot.Classes.Set("cm-banner-success", !isDanger && !isWarning);
        BannerRoot.Classes.Set("cm-banner-error", isDanger);
        BannerRoot.Classes.Set("cm-banner-warning", isWarning);

        ApplyThemeToneIcon();

        ScheduleAutoDismissIfNeeded();
    }

    private void ApplyThemeToneIcon()
    {
        var isDanger = Tone == SemanticTone.Danger;
        var isWarning = Tone == SemanticTone.Warning;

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

    private void ScheduleAutoDismissIfNeeded()
    {
        if (string.IsNullOrWhiteSpace(Message) ||
            Tone == SemanticTone.Danger ||
            Tone == SemanticTone.Warning ||
            !AutoDismissSuccess ||
            AutoDismissDelay <= TimeSpan.Zero ||
            _autoDismissTimer is not null)
        {
            return;
        }

        var timer = new DispatcherTimer
        {
            Interval = AutoDismissDelay
        };
        timer.Tick += OnAutoDismissTick;
        _autoDismissTimer = timer;
        timer.Start();
    }

    private void StopAutoDismissTimer()
    {
        if (_autoDismissTimer is null)
        {
            return;
        }

        _autoDismissTimer.Stop();
        _autoDismissTimer.Tick -= OnAutoDismissTick;
        _autoDismissTimer = null;
    }

    private void OnAutoDismissTick(object? sender, EventArgs e)
    {
        StopAutoDismissTimer();
        if (DismissCommand?.CanExecute(null) == true)
        {
            DismissCommand.Execute(null);
        }
        else
        {
            BannerRoot.IsVisible = false;
        }
    }
}

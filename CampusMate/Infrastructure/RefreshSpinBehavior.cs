using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace CampusMate.Infrastructure;

/// <summary>
/// Attached Avalonia behavior providing deterministic 60fps circular spin feedback on refresh button icons
/// upon click and/or while an async operation flag (<see cref="KeepSpinningProperty"/>) stays active.
/// Uses an explicit frame timer that re-checks <see cref="KeepSpinningProperty"/> every frame so it
/// can never spin indefinitely once loading finishes, and cleans up on visual tree detach.
/// </summary>
public static class RefreshSpinBehavior
{
    public static readonly AttachedProperty<bool> EnableOnClickProperty =
        AvaloniaProperty.RegisterAttached<Button, bool>(
            "EnableOnClick",
            typeof(RefreshSpinBehavior));

    public static readonly AttachedProperty<bool> KeepSpinningProperty =
        AvaloniaProperty.RegisterAttached<Button, bool>(
            "KeepSpinning",
            typeof(RefreshSpinBehavior));

    private static readonly ConditionalWeakTable<Button, SpinState> States = new();

    public const double MinimumClickSpinSeconds = 2.0;
    private const double DegreesPerSecond = 360.0;

    static RefreshSpinBehavior()
    {
        EnableOnClickProperty.Changed.AddClassHandler<Button>(OnEnableOnClickChanged);
        KeepSpinningProperty.Changed.AddClassHandler<Button>(OnKeepSpinningChanged);
    }

    public static bool GetEnableOnClick(Button button) => button.GetValue(EnableOnClickProperty);

    public static void SetEnableOnClick(Button button, bool value) => button.SetValue(EnableOnClickProperty, value);

    public static bool GetKeepSpinning(Button button) => button.GetValue(KeepSpinningProperty);

    public static void SetKeepSpinning(Button button, bool value) => button.SetValue(KeepSpinningProperty, value);

    /// <summary>
    /// Diagnostic counter exposed cleanly for headless UI verification tests.
    /// </summary>
    public static int GetSpinCount(Button button) =>
        States.TryGetValue(button, out var state) ? state.SpinCount : 0;

    /// <summary>
    /// Reports whether the deterministic frame timer is currently active for <paramref name="button"/>.
    /// </summary>
    public static bool IsSpinningActive(Button button) =>
        States.TryGetValue(button, out var state) && state.Timer is not null;

    /// <summary>
    /// Reports whether a click-triggered minimum feedback spin window is still active for <paramref name="button"/>.
    /// </summary>
    public static bool HasMinimumClickSpinRemaining(Button button) =>
        States.TryGetValue(button, out var state) && IsWithinMinimumClickSpin(state);

    private static void OnEnableOnClickChanged(Button button, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.GetNewValue<bool>())
        {
            AttachLifecycle(button);
        }
        else
        {
            DetachLifecycle(button);
        }
    }

    private static void OnKeepSpinningChanged(Button button, AvaloniaPropertyChangedEventArgs args)
    {
        AttachLifecycle(button);
        var state = GetOrCreateState(button);

        if (args.GetNewValue<bool>())
        {
            StartContinuousSpin(button, state);
        }
        else if (!IsWithinMinimumClickSpin(state))
        {
            StopSpin(state, FindRefreshIcon(button));
        }
    }

    private static SpinState GetOrCreateState(Button button) =>
        States.GetOrCreateValue(button);

    private static void AttachLifecycle(Button button)
    {
        var state = GetOrCreateState(button);
        if (state.HandlersAttached)
        {
            return;
        }

        state.HandlersAttached = true;
        button.AddHandler(Button.ClickEvent, OnButtonClicked, RoutingStrategies.Bubble);
        button.AttachedToVisualTree += OnButtonAttachedToVisualTree;
        button.Loaded += OnButtonLoaded;
        button.DetachedFromVisualTree += OnButtonDetachedFromVisualTree;
    }

    private static void DetachLifecycle(Button button)
    {
        if (!States.TryGetValue(button, out var state) || !state.HandlersAttached)
        {
            return;
        }

        state.HandlersAttached = false;
        button.RemoveHandler(Button.ClickEvent, OnButtonClicked);
        button.AttachedToVisualTree -= OnButtonAttachedToVisualTree;
        button.Loaded -= OnButtonLoaded;
        button.DetachedFromVisualTree -= OnButtonDetachedFromVisualTree;
        StopSpin(state, FindRefreshIcon(button));
    }

    private static void OnButtonAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is Button button)
        {
            TryStartKeepSpinningIfNeeded(button);
        }
    }

    private static void OnButtonLoaded(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button)
        {
            TryStartKeepSpinningIfNeeded(button);
        }
    }

    private static void TryStartKeepSpinningIfNeeded(Button button)
    {
        if (!GetKeepSpinning(button))
        {
            return;
        }

        var state = GetOrCreateState(button);
        if (state.Timer is null)
        {
            StartContinuousSpin(button, state);
        }
    }

    private static void OnButtonDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is Button button && States.TryGetValue(button, out var state))
        {
            StopSpin(state, FindRefreshIcon(button));
        }
    }

    private static void OnButtonClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button button || !GetEnableOnClick(button))
        {
            return;
        }

        var icon = FindRefreshIcon(button);
        if (icon is null)
        {
            return;
        }

        var state = GetOrCreateState(button);
        state.SpinCount++;
        state.MinimumSpinUntilTimestamp = Stopwatch.GetTimestamp() + (long)(MinimumClickSpinSeconds * Stopwatch.Frequency);
        EnsureTimerRunning(button, icon, state);
    }

    private static void StartContinuousSpin(Button button, SpinState state)
    {
        var icon = FindRefreshIcon(button);
        if (icon is null)
        {
            return;
        }

        state.SpinCount++;
        EnsureTimerRunning(button, icon, state);
    }

    private static void EnsureTimerRunning(Button button, PathIcon icon, SpinState state)
    {
        EnsureCenterRotateTransform(icon);
        state.LastTimestamp = Stopwatch.GetTimestamp();

        if (state.Timer is not null)
        {
            return;
        }

        var timer = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, (_, _) =>
        {
            if (TopLevel.GetTopLevel(button) is null)
            {
                StopSpin(state, FindRefreshIcon(button));
                return;
            }

            var currentIcon = FindRefreshIcon(button);
            if (currentIcon is null)
            {
                StopSpin(state, null);
                return;
            }

            var activeRotate = EnsureCenterRotateTransform(currentIcon);
            var now = Stopwatch.GetTimestamp();
            var dt = Math.Clamp(Stopwatch.GetElapsedTime(state.LastTimestamp, now).TotalSeconds, 0.0, 0.05);
            state.LastTimestamp = now;

            if (GetKeepSpinning(button) || now < state.MinimumSpinUntilTimestamp)
            {
                state.CurrentAngle = (state.CurrentAngle + (DegreesPerSecond * dt)) % 360.0;
                activeRotate.Angle = state.CurrentAngle;
                return;
            }

            StopSpin(state, currentIcon);
        });

        state.Timer = timer;
        timer.Start();
    }

    private static bool IsWithinMinimumClickSpin(SpinState state) =>
        state.MinimumSpinUntilTimestamp > 0 && Stopwatch.GetTimestamp() < state.MinimumSpinUntilTimestamp;

    private static void StopSpin(SpinState state, PathIcon? icon)
    {
        state.MinimumSpinUntilTimestamp = 0;
        state.CurrentAngle = 0d;

        if (state.Timer is { } timer)
        {
            state.Timer = null;
            timer.Stop();
        }

        if (icon is not null)
        {
            ResetAngle(icon);
        }
    }

    private static PathIcon? FindRefreshIcon(Button button) =>
        button.GetVisualDescendants().OfType<PathIcon>().FirstOrDefault();

    private static RotateTransform EnsureCenterRotateTransform(PathIcon icon)
    {
        icon.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
        if (icon.RenderTransform is RotateTransform existing)
        {
            return existing;
        }

        var created = new RotateTransform(0);
        icon.RenderTransform = created;
        return created;
    }

    private static void ResetAngle(PathIcon icon)
    {
        if (icon.RenderTransform is RotateTransform rotate)
        {
            rotate.Angle = 0d;
        }
    }

    private sealed class SpinState
    {
        public bool HandlersAttached;
        public long MinimumSpinUntilTimestamp;
        public double CurrentAngle;
        public long LastTimestamp;
        public int SpinCount;
        public DispatcherTimer? Timer;
    }
}

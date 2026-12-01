using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;

namespace CampusMate.Infrastructure;

/// <summary>
/// Attached Avalonia behavior that provides smooth circular spin feedback on refresh button icons
/// upon click and/or while an async operation flag (<see cref="KeepSpinningProperty"/>) stays active.
/// Cleans up animations and handlers on visual tree detach to avoid View retention leaks.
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

    private static readonly TimeSpan ClickSpinDuration = TimeSpan.FromMilliseconds(550);
    private static readonly TimeSpan LoopRotationDuration = TimeSpan.FromMilliseconds(720);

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
        else if (!state.IsClickPulseActive)
        {
            CancelCurrentSpin(state, FindRefreshIcon(button));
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
        CancelCurrentSpin(state, FindRefreshIcon(button));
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
        if (!state.IsClickPulseActive && state.SpinCts is null)
        {
            StartContinuousSpin(button, state);
        }
    }

    private static void OnButtonDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is Button button && States.TryGetValue(button, out var state))
        {
            CancelCurrentSpin(state, FindRefreshIcon(button));
        }
    }

    private static void OnButtonClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button button || !GetEnableOnClick(button))
        {
            return;
        }

        var state = GetOrCreateState(button);
        if (GetKeepSpinning(button))
        {
            StartContinuousSpin(button, state);
            return;
        }

        StartSingleSpin(button, state);
    }

    private static void StartSingleSpin(Button button, SpinState state)
    {
        var icon = FindRefreshIcon(button);
        if (icon is null)
        {
            return;
        }

        state.SpinCount++;
        CancelCurrentSpin(state, icon);
        var cts = new CancellationTokenSource();
        state.SpinCts = cts;
        state.IsClickPulseActive = true;

        _ = RunSingleSpinAsync(button, icon, state, cts);
    }

    private static void StartContinuousSpin(Button button, SpinState state)
    {
        var icon = FindRefreshIcon(button);
        if (icon is null)
        {
            return;
        }

        state.SpinCount++;
        CancelCurrentSpin(state, icon);
        var cts = new CancellationTokenSource();
        state.SpinCts = cts;
        state.IsClickPulseActive = false;

        _ = RunContinuousSpinAsync(icon, state, cts);
    }

    private static async Task RunSingleSpinAsync(
        Button button,
        PathIcon icon,
        SpinState state,
        CancellationTokenSource cts)
    {
        try
        {
            EnsureCenterRotateTransform(icon);

            var spin = new Animation
            {
                Duration = ClickSpinDuration,
                IterationCount = new IterationCount(1),
                Easing = new CubicEaseOut(),
                FillMode = FillMode.None,
                Children =
                {
                    new KeyFrame
                    {
                        Cue = new Cue(0.0),
                        Setters = { new Setter(RotateTransform.AngleProperty, 0d) }
                    },
                    new KeyFrame
                    {
                        Cue = new Cue(1.0),
                        Setters = { new Setter(RotateTransform.AngleProperty, 360d) }
                    }
                }
            };

            await spin.RunAsync(icon, cts.Token);
        }
        catch (OperationCanceledException)
        {
            // Expected when re-clicked rapidly or detached from visual tree.
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"RefreshSpinBehavior single spin stopped: {ex.Message}");
        }
        finally
        {
            if (ReferenceEquals(state.SpinCts, cts))
            {
                state.IsClickPulseActive = false;
                state.SpinCts = null;
                ResetAngle(icon);

                if (GetKeepSpinning(button) && TopLevel.GetTopLevel(button) is not null)
                {
                    StartContinuousSpin(button, state);
                }
            }

            cts.Dispose();
        }
    }

    private static async Task RunContinuousSpinAsync(
        PathIcon icon,
        SpinState state,
        CancellationTokenSource cts)
    {
        try
        {
            EnsureCenterRotateTransform(icon);

            var loop = new Animation
            {
                Duration = LoopRotationDuration,
                IterationCount = IterationCount.Infinite,
                Easing = new LinearEasing(),
                FillMode = FillMode.None,
                Children =
                {
                    new KeyFrame
                    {
                        Cue = new Cue(0.0),
                        Setters = { new Setter(RotateTransform.AngleProperty, 0d) }
                    },
                    new KeyFrame
                    {
                        Cue = new Cue(1.0),
                        Setters = { new Setter(RotateTransform.AngleProperty, 360d) }
                    }
                }
            };

            await loop.RunAsync(icon, cts.Token);
        }
        catch (OperationCanceledException)
        {
            // Expected when async check finishes or visual detaches.
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"RefreshSpinBehavior continuous spin stopped: {ex.Message}");
        }
        finally
        {
            if (ReferenceEquals(state.SpinCts, cts))
            {
                state.SpinCts = null;
                ResetAngle(icon);
            }

            cts.Dispose();
        }
    }

    private static void CancelCurrentSpin(SpinState state, PathIcon? icon)
    {
        state.IsClickPulseActive = false;
        var existing = state.SpinCts;
        state.SpinCts = null;
        if (existing is not null)
        {
            try
            {
                existing.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // Ignore race with completion disposal.
            }
        }

        if (icon is not null)
        {
            ResetAngle(icon);
        }
    }

    private static PathIcon? FindRefreshIcon(Button button) =>
        button.GetVisualDescendants().OfType<PathIcon>().FirstOrDefault();

    private static void EnsureCenterRotateTransform(PathIcon icon)
    {
        icon.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
        if (icon.RenderTransform is not RotateTransform)
        {
            icon.RenderTransform = new RotateTransform(0);
        }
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
        public bool IsClickPulseActive;
        public int SpinCount;
        public CancellationTokenSource? SpinCts;
    }
}

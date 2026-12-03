using System;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace CampusMate.Infrastructure;

/// <summary>
/// Attached Avalonia behavior providing smooth 60fps interpolated mouse-wheel scrolling
/// while preserving native high-frequency trackpad precision and ScrollViewer boundary handoff.
/// </summary>
public static class SmoothScrollBehavior
{
    public static readonly AttachedProperty<bool> EnableProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, bool>("Enable", typeof(SmoothScrollBehavior));

    private static readonly ConditionalWeakTable<ScrollViewer, SmoothState> States = new();

    static SmoothScrollBehavior()
    {
        EnableProperty.Changed.AddClassHandler<ScrollViewer>(OnEnableChanged);
    }

    public static bool GetEnable(ScrollViewer scrollViewer) => scrollViewer.GetValue(EnableProperty);

    public static void SetEnable(ScrollViewer scrollViewer, bool value) => scrollViewer.SetValue(EnableProperty, value);

    /// <summary>
    /// Reports whether smooth scroll interpolation is currently ticking for <paramref name="scrollViewer"/>.
    /// </summary>
    public static bool IsAnimating(ScrollViewer scrollViewer) =>
        States.TryGetValue(scrollViewer, out var state) && state.Timer is not null;

    private static void OnEnableChanged(ScrollViewer scrollViewer, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.GetNewValue<bool>())
        {
            var state = States.GetOrCreateValue(scrollViewer);
            if (!state.Attached)
            {
                state.Attached = true;
                scrollViewer.AddHandler(InputElement.PointerWheelChangedEvent, OnPointerWheelChanged, RoutingStrategies.Tunnel);
                scrollViewer.DetachedFromVisualTree += OnDetachedFromVisualTree;
            }
        }
        else if (States.TryGetValue(scrollViewer, out var existing) && existing.Attached)
        {
            existing.Attached = false;
            scrollViewer.RemoveHandler(InputElement.PointerWheelChangedEvent, OnPointerWheelChanged);
            scrollViewer.DetachedFromVisualTree -= OnDetachedFromVisualTree;
            StopTimer(existing);
        }
    }

    private static void OnDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is ScrollViewer scrollViewer && States.TryGetValue(scrollViewer, out var state))
        {
            StopTimer(state);
        }
    }

    private static void OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (sender is not ScrollViewer scrollViewer || !GetEnable(scrollViewer))
        {
            return;
        }

        // Preserve precision touchpad/inertial deltas natively without extra lag.
        var isCoarseWheelY = IsCoarseWheelDelta(e.Delta.Y);
        var isCoarseWheelX = IsCoarseWheelDelta(e.Delta.X);
        if (!isCoarseWheelY && !isCoarseWheelX)
        {
            return;
        }

        if (ShouldYieldToInnerScrollable(e.Source as Visual, scrollViewer, e.Delta, isCoarseWheelX, isCoarseWheelY))
        {
            return;
        }

        var maxY = Math.Max(0.0, scrollViewer.Extent.Height - scrollViewer.Viewport.Height);
        var maxX = Math.Max(0.0, scrollViewer.Extent.Width - scrollViewer.Viewport.Width);

        var state = States.GetOrCreateValue(scrollViewer);
        SyncTargetIfExternalJump(scrollViewer, state);

        var handled = false;
        if (isCoarseWheelY && maxY > 0.5)
        {
            var stepY = -e.Delta.Y * 72.0;
            var candidateY = Math.Clamp(state.TargetOffset.Y + stepY, 0.0, maxY);
            if (Math.Abs(candidateY - scrollViewer.Offset.Y) > 0.25 || Math.Abs(state.TargetOffset.Y - scrollViewer.Offset.Y) > 0.25)
            {
                state.TargetOffset = state.TargetOffset.WithY(candidateY);
                handled = true;
            }
        }

        if (isCoarseWheelX && maxX > 0.5)
        {
            var stepX = -e.Delta.X * 72.0;
            var candidateX = Math.Clamp(state.TargetOffset.X + stepX, 0.0, maxX);
            if (Math.Abs(candidateX - scrollViewer.Offset.X) > 0.25 || Math.Abs(state.TargetOffset.X - scrollViewer.Offset.X) > 0.25)
            {
                state.TargetOffset = state.TargetOffset.WithX(candidateX);
                handled = true;
            }
        }

        if (!handled)
        {
            return;
        }

        e.Handled = true;
        StartTimerIfNeeded(scrollViewer, state);
    }

    private static bool IsCoarseWheelDelta(double delta) =>
        Math.Abs(delta) >= 0.9 && Math.Abs(delta - Math.Round(delta)) < 0.08;

    private static bool ShouldYieldToInnerScrollable(
        Visual? source,
        ScrollViewer outer,
        Vector delta,
        bool checkX,
        bool checkY)
    {
        for (var current = source; current is not null && !ReferenceEquals(current, outer); current = current.GetVisualParent())
        {
            if (current is not ScrollViewer inner)
            {
                continue;
            }

            if (checkY && CanScrollInDirection(inner.Offset.Y, inner.Extent.Height - inner.Viewport.Height, -delta.Y))
            {
                return true;
            }

            if (checkX && CanScrollInDirection(inner.Offset.X, inner.Extent.Width - inner.Viewport.Width, -delta.X))
            {
                return true;
            }
        }

        return false;
    }

    private static bool CanScrollInDirection(double offset, double maxOffset, double step)
    {
        if (maxOffset <= 0.5 || Math.Abs(step) < 0.01)
        {
            return false;
        }

        return step > 0
            ? offset < maxOffset - 0.5
            : offset > 0.5;
    }

    private static void SyncTargetIfExternalJump(ScrollViewer scrollViewer, SmoothState state)
    {
        if (state.Timer is null ||
            Math.Abs(scrollViewer.Offset.Y - state.LastWrittenOffset.Y) > 2.0 ||
            Math.Abs(scrollViewer.Offset.X - state.LastWrittenOffset.X) > 2.0)
        {
            state.TargetOffset = scrollViewer.Offset;
            state.LastWrittenOffset = scrollViewer.Offset;
        }
    }

    private static void StartTimerIfNeeded(ScrollViewer scrollViewer, SmoothState state)
    {
        if (state.Timer is not null)
        {
            return;
        }

        var timer = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, (_, _) =>
        {
            if (TopLevel.GetTopLevel(scrollViewer) is null)
            {
                StopTimer(state);
                return;
            }

            var current = scrollViewer.Offset;
            if (Math.Abs(current.Y - state.LastWrittenOffset.Y) > 2.0 ||
                Math.Abs(current.X - state.LastWrittenOffset.X) > 2.0)
            {
                // User grabbed scrollbar thumb or keyboard jumped; yield immediately.
                StopTimer(state);
                return;
            }

            var maxY = Math.Max(0.0, scrollViewer.Extent.Height - scrollViewer.Viewport.Height);
            var maxX = Math.Max(0.0, scrollViewer.Extent.Width - scrollViewer.Viewport.Width);
            var clampedTarget = new Vector(
                Math.Clamp(state.TargetOffset.X, 0.0, maxX),
                Math.Clamp(state.TargetOffset.Y, 0.0, maxY));
            state.TargetOffset = clampedTarget;

            var dx = clampedTarget.X - current.X;
            var dy = clampedTarget.Y - current.Y;

            if (Math.Abs(dx) < 0.4 && Math.Abs(dy) < 0.4)
            {
                state.LastWrittenOffset = clampedTarget;
                scrollViewer.Offset = clampedTarget;
                StopTimer(state);
                return;
            }

            var next = new Vector(
                current.X + (dx * 0.28),
                current.Y + (dy * 0.28));
            state.LastWrittenOffset = next;
            scrollViewer.Offset = next;
        });

        state.Timer = timer;
        timer.Start();
    }

    private static void StopTimer(SmoothState state)
    {
        if (state.Timer is { } timer)
        {
            state.Timer = null;
            timer.Stop();
        }
    }

    private sealed class SmoothState
    {
        public bool Attached;
        public Vector TargetOffset;
        public Vector LastWrittenOffset;
        public DispatcherTimer? Timer;
    }
}

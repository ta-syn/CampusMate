using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using CampusMate.Infrastructure;
using CampusMate.Models;

namespace CampusMate.Views.Components.Charts;

/// <summary>
/// Stacked 14-day upcoming workload column chart combining Assignments, Exams, and Study Tasks.
/// </summary>
public sealed class WorkloadTimelineChart : Control
{
    public static readonly StyledProperty<IReadOnlyList<WorkloadDayPoint>?> PointsProperty =
        AvaloniaProperty.Register<WorkloadTimelineChart, IReadOnlyList<WorkloadDayPoint>?>(nameof(Points));

    private INotifyCollectionChanged? _subscribedCollection;
    private IDisposable? _themeSubscription;

    static WorkloadTimelineChart()
    {
        AffectsRender<WorkloadTimelineChart>(PointsProperty);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _themeSubscription?.Dispose();
        _themeSubscription = ThemeResourceHelper.AttachThemeRefresh(this, InvalidateVisual);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _themeSubscription?.Dispose();
        _themeSubscription = null;
    }

    public IReadOnlyList<WorkloadDayPoint>? Points
    {
        get => GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != PointsProperty)
        {
            return;
        }

        if (_subscribedCollection is not null)
        {
            _subscribedCollection.CollectionChanged -= OnCollectionChanged;
            _subscribedCollection = null;
        }

        if (change.NewValue is INotifyCollectionChanged observable)
        {
            _subscribedCollection = observable;
            observable.CollectionChanged += OnCollectionChanged;
        }

        InvalidateVisual();
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => InvalidateVisual();

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? 460 : Math.Max(260, availableSize.Width);
        return new Size(width, 168);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var bounds = Bounds;
        var points = Points;
        if (bounds.Width <= 40 || bounds.Height <= 40 || points is null || points.Count == 0)
        {
            return;
        }

        var textBrush = ResolveBrush("MutedTextBrush", Brushes.Gray);
        var borderBrush = ResolveBrush("BorderSubtleBrush", Brushes.DimGray);
        var typeface = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Medium);

        var assignBrush = ResolveBrush("Chart3Brush", ResolveBrush("InfoBrush", Brushes.DodgerBlue));
        var examBrush = ResolveBrush("DangerBrush", Brushes.Crimson);
        var taskBrush = ResolveBrush("Chart4Brush", ResolveBrush("SuccessBrush", Brushes.MediumSeaGreen));

        const double leftPad = 24;
        const double rightPad = 8;
        const double topPad = 20;
        const double bottomPad = 26;

        var plotW = Math.Max(40, bounds.Width - leftPad - rightPad);
        var plotH = Math.Max(40, bounds.Height - topPad - bottomPad);
        var maxStack = Math.Max(3, points.Max(p => p.TotalItems));

        var basePen = new Pen(borderBrush, 1);
        context.DrawLine(basePen, new Point(leftPad, topPad + plotH), new Point(leftPad + plotW, topPad + plotH));
        context.DrawLine(new Pen(borderBrush, 0.8), new Point(leftPad, topPad), new Point(leftPad + plotW, topPad));

        var maxText = new FormattedText(maxStack.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 9.5, textBrush);
        context.DrawText(maxText, new Point(4, topPad - maxText.Height / 2));

        var slotW = plotW / points.Count;
        var barW = Math.Clamp(slotW * 0.52, 8, 22);

        for (var i = 0; i < points.Count; i++)
        {
            var pt = points[i];
            var cx = leftPad + (i + 0.5) * slotW;
            var x = cx - barW / 2;
            var currentTop = topPad + plotH;

            void DrawSegment(int count, IBrush brush)
            {
                if (count <= 0) return;
                var h = Math.Max(4, plotH * ((double)count / maxStack));
                currentTop -= h;
                context.DrawRectangle(brush, null, new Rect(x, currentTop, barW, h - 1), 3, 3);
            }

            DrawSegment(pt.StudyTaskCount, taskBrush);
            DrawSegment(pt.AssignmentCount, assignBrush);
            DrawSegment(pt.ExamCount, examBrush);

            if (pt.IsToday || i % 3 == 0 || i == points.Count - 1)
            {
                var labelText = pt.IsToday ? "Today" : pt.Date.ToString("d", CultureInfo.InvariantCulture);
                var lbl = new FormattedText(labelText, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 9.5, pt.IsToday ? assignBrush : textBrush);
                context.DrawText(lbl, new Point(cx - lbl.Width / 2, topPad + plotH + 6));
            }
        }

        // Top legend
        double legX = leftPad;
        void DrawLegend(string name, IBrush b)
        {
            context.DrawRectangle(b, null, new Rect(legX, 4, 8, 8), 2, 2);
            var ft = new FormattedText(name, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 10, textBrush);
            context.DrawText(ft, new Point(legX + 12, 2));
            legX += 12 + ft.Width + 14;
        }

        DrawLegend("Assignments", assignBrush);
        DrawLegend("Exams", examBrush);
        DrawLegend("Study Tasks", taskBrush);
    }

    private IBrush ResolveBrush(string key, IBrush fallback) =>
        ThemeResourceHelper.ResolveBrush(this, key, fallback);
}

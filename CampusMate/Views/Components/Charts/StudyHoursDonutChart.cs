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
/// Pure Avalonia DrawingContext donut chart breaking down focus/study minutes across enrolled courses.
/// </summary>
public sealed class StudyHoursDonutChart : Control
{
    public static readonly StyledProperty<IReadOnlyList<CourseStudySharePoint>?> ItemsProperty =
        AvaloniaProperty.Register<StudyHoursDonutChart, IReadOnlyList<CourseStudySharePoint>?>(nameof(Items));

    private INotifyCollectionChanged? _subscribedCollection;
    private IDisposable? _themeSubscription;

    static StudyHoursDonutChart()
    {
        AffectsRender<StudyHoursDonutChart>(ItemsProperty);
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

    public IReadOnlyList<CourseStudySharePoint>? Items
    {
        get => GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != ItemsProperty)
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
        var width = double.IsInfinity(availableSize.Width) ? 320 : Math.Max(220, availableSize.Width);
        return new Size(width, 134);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var bounds = Bounds;
        if (bounds.Width <= 60 || bounds.Height <= 40)
        {
            return;
        }

        var items = Items?.Take(6).ToList() ?? [];
        var textBrush = ResolveBrush("PrimaryTextBrush", Brushes.White);
        var mutedBrush = ResolveBrush("MutedTextBrush", Brushes.Gray);
        var ringTrackBrush = ResolveBrush("MutedBrush", new SolidColorBrush(Color.FromArgb(40, 148, 163, 184)));
        var typeface = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.SemiBold);
        var subTypeface = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Medium);

        var ringDiameter = bounds.Width < 280
            ? Math.Clamp(bounds.Height - 24, 56, 86)
            : Math.Clamp(bounds.Height - 18, 68, 110);
        var ringRadius = ringDiameter / 2.0;
        const double strokeWidth = 14.0;
        var center = new Point(14 + ringRadius, bounds.Height / 2.0);

        // Background track ring
        context.DrawEllipse(null, new Pen(ringTrackBrush, strokeWidth), center, ringRadius - strokeWidth / 2.0, ringRadius - strokeWidth / 2.0);

        if (items.Count == 0)
        {
            var zeroText = new FormattedText("0m", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 14, textBrush);
            context.DrawText(zeroText, new Point(center.X - zeroText.Width / 2, center.Y - zeroText.Height / 2));

            var emptyHint = new FormattedText(
                "Complete study blocks or focus sprints\nto visualize course hours.",
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                subTypeface,
                11,
                mutedBrush);
            context.DrawText(emptyHint, new Point(center.X + ringRadius + 18, Math.Max(12, center.Y - emptyHint.Height / 2)));
            return;
        }

        var drawRadius = ringRadius - (strokeWidth / 2.0);
        var totalMinutes = items.Sum(i => i.Minutes);
        var startAngleDeg = -90.0;
        var fallbackColor = ThemeResourceHelper.ResolveColor(this, "Chart3Brush", Colors.DodgerBlue);

        foreach (var item in items)
        {
            var sliceColor = Color.TryParse(item.ColorHex, out var parsed)
                ? parsed
                : fallbackColor;
            var sliceBrush = new SolidColorBrush(sliceColor);
            var pen = new Pen(sliceBrush, strokeWidth, lineCap: PenLineCap.Flat);

            var sweepDeg = item.ShareFraction * 360.0;
            if (sweepDeg >= 359.5)
            {
                context.DrawEllipse(null, pen, center, drawRadius, drawRadius);
                break;
            }

            if (sweepDeg > 1.0)
            {
                var adjustedSweep = Math.Max(0.8, sweepDeg - 2.0);
                var startRad = startAngleDeg * Math.PI / 180.0;
                var endRad = (startAngleDeg + adjustedSweep) * Math.PI / 180.0;

                var startPt = new Point(
                    center.X + drawRadius * Math.Cos(startRad),
                    center.Y + drawRadius * Math.Sin(startRad));
                var endPt = new Point(
                    center.X + drawRadius * Math.Cos(endRad),
                    center.Y + drawRadius * Math.Sin(endRad));

                var geo = new StreamGeometry();
                using (var ctx = geo.Open())
                {
                    ctx.BeginFigure(startPt, isFilled: false);
                    ctx.ArcTo(
                        endPt,
                        new Size(drawRadius, drawRadius),
                        0,
                        adjustedSweep > 180.0,
                        SweepDirection.Clockwise);
                    ctx.EndFigure(isClosed: false);
                }

                context.DrawGeometry(null, pen, geo);
            }

            startAngleDeg += sweepDeg;
        }

        // Center label showing total study hours
        var centerLabelStr = totalMinutes >= 60
            ? $"{totalMinutes / 60}h {totalMinutes % 60}m"
            : $"{totalMinutes}m";
        var centerText = new FormattedText(centerLabelStr, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 13, textBrush);
        context.DrawText(centerText, new Point(center.X - centerText.Width / 2, center.Y - centerText.Height / 2));

        // Right-hand compact legend (with ellipsis trimming so narrow panels never clip outside bounds)
        var legendX = center.X + ringRadius + 16;
        var legendMaxWidth = Math.Max(48, bounds.Width - legendX - 10);
        var rowY = 12.0;
        foreach (var item in items.Take(5))
        {
            if (rowY + 16 > bounds.Height)
            {
                break;
            }

            var dotColor = Color.TryParse(item.ColorHex, out var c) ? c : fallbackColor;
            context.DrawEllipse(new SolidColorBrush(dotColor), null, new Point(legendX + 4, rowY + 7), 4, 4);

            var labelStr = $"{item.CourseCode} · {item.HoursDisplay}";
            var rowText = new FormattedText(labelStr, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, subTypeface, 11, textBrush)
            {
                MaxTextWidth = Math.Max(32, legendMaxWidth - 14),
                MaxLineCount = 1,
                Trimming = TextTrimming.CharacterEllipsis
            };
            context.DrawText(rowText, new Point(legendX + 14, rowY));

            rowY += 22;
        }
    }

    private IBrush ResolveBrush(string key, IBrush fallback) =>
        ThemeResourceHelper.ResolveBrush(this, key, fallback);
}

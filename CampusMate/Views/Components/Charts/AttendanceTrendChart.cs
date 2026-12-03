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
/// Pure Avalonia DrawingContext bar chart visualizing per-course attendance percentages
/// against target attendance thresholds with course-tinted rounded bars.
/// </summary>
public sealed class AttendanceTrendChart : Control
{
    public static readonly StyledProperty<IReadOnlyList<AttendanceBarPoint>?> ItemsProperty =
        AvaloniaProperty.Register<AttendanceTrendChart, IReadOnlyList<AttendanceBarPoint>?>(nameof(Items));

    private INotifyCollectionChanged? _subscribedCollection;
    private IDisposable? _themeSubscription;

    static AttendanceTrendChart()
    {
        AffectsRender<AttendanceTrendChart>(ItemsProperty);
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

    public IReadOnlyList<AttendanceBarPoint>? Items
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
        var width = double.IsInfinity(availableSize.Width) ? 480 : Math.Max(260, availableSize.Width);
        return new Size(width, 200);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var bounds = Bounds;
        if (bounds.Width <= 40 || bounds.Height <= 40)
        {
            return;
        }

        var textBrush = ResolveBrush("MutedTextBrush", Brushes.Gray);
        var primaryTextBrush = ResolveBrush("PrimaryTextBrush", Brushes.White);
        var borderBrush = ResolveBrush("BorderSubtleBrush", Brushes.DimGray);
        var warningBrush = ResolveBrush("WarningBrush", Brushes.Goldenrod);
        var typeface = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Medium);

        var items = Items?.Take(10).ToList() ?? [];
        if (items.Count == 0)
        {
            var emptyText = new FormattedText(
                "Record course attendance to see per-course percentage bars.",
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                typeface,
                12.5,
                textBrush);
            context.DrawText(emptyText, new Point(
                Math.Max(8, (bounds.Width - emptyText.Width) / 2),
                Math.Max(8, (bounds.Height - emptyText.Height) / 2)));
            return;
        }

        const double leftPad = 36;
        const double rightPad = 12;
        const double topPad = 14;
        const double bottomPad = 28;
        var plotW = Math.Max(40, bounds.Width - leftPad - rightPad);
        var plotH = Math.Max(40, bounds.Height - topPad - bottomPad);

        var gridPen = new Pen(borderBrush, 1);
        foreach (var tick in new[] { 0, 50, 75, 100 })
        {
            var y = topPad + plotH - (plotH * tick / 100.0);
            context.DrawLine(gridPen, new Point(leftPad, y), new Point(leftPad + plotW, y));

            var label = new FormattedText(
                $"{tick}%",
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                typeface,
                10,
                textBrush);
            context.DrawText(label, new Point(2, y - label.Height / 2));
        }

        // Draw global target reference line at average target
        var avgTarget = items.Average(i => i.TargetPercent);
        var targetY = topPad + plotH - (plotH * Math.Clamp(avgTarget, 0, 100) / 100.0);
        var dashPen = new Pen(warningBrush, 1.4, new DashStyle([4, 4], 0));
        context.DrawLine(dashPen, new Point(leftPad, targetY), new Point(leftPad + plotW, targetY));

        var slotW = plotW / items.Count;
        var barW = Math.Clamp(slotW * 0.56, 16, 46);

        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var centerX = leftPad + (i + 0.5) * slotW;
            var pct = Math.Clamp(item.Percentage, 0, 100);
            var barH = Math.Max(item.TotalClasses > 0 ? 4 : 2, plotH * (pct / 100.0));
            var barX = centerX - (barW / 2);
            var barY = topPad + plotH - barH;

            IBrush barBrush;
            if (!item.MeetsTarget)
            {
                barBrush = warningBrush;
            }
            else if (Color.TryParse(item.ColorHex, out var parsedColor))
            {
                barBrush = new SolidColorBrush(parsedColor);
            }
            else
            {
                barBrush = ResolveBrush("PrimaryBrush", Brushes.DodgerBlue);
            }

            context.DrawRectangle(barBrush, null, new Rect(barX, barY, barW, barH), 5, 5);

            var pctLabel = item.TotalClasses > 0 ? $"{pct:0}%" : "—";
            var valText = new FormattedText(pctLabel, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 10.5, primaryTextBrush);
            context.DrawText(valText, new Point(centerX - valText.Width / 2, Math.Max(0, barY - valText.Height - 3)));

            var xMaxWidth = Math.Max(26, slotW - 4);
            var xText = new FormattedText(item.CourseCode, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 10.5, textBrush)
            {
                MaxTextWidth = xMaxWidth,
                MaxLineCount = 1,
                Trimming = TextTrimming.CharacterEllipsis,
                TextAlignment = TextAlignment.Center
            };
            context.DrawText(xText, new Point(centerX - xMaxWidth / 2, topPad + plotH + 6));
        }
    }

    private IBrush ResolveBrush(string key, IBrush fallback) =>
        ThemeResourceHelper.ResolveBrush(this, key, fallback);
}

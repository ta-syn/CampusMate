using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using CampusMate.Infrastructure;
using CampusMate.Models;

namespace CampusMate.Views.Components.Charts;

/// <summary>
/// GitHub-inspired 16-week daily study consistency heatmap rendered natively via Avalonia DrawingContext.
/// </summary>
public sealed class StudyHeatmapControl : Control
{
    public static readonly StyledProperty<IReadOnlyList<StudyHeatmapCell>?> CellsProperty =
        AvaloniaProperty.Register<StudyHeatmapControl, IReadOnlyList<StudyHeatmapCell>?>(nameof(Cells));

    private INotifyCollectionChanged? _subscribedCollection;
    private IDisposable? _themeSubscription;

    static StudyHeatmapControl()
    {
        AffectsRender<StudyHeatmapControl>(CellsProperty);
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

    public IReadOnlyList<StudyHeatmapCell>? Cells
    {
        get => GetValue(CellsProperty);
        set => SetValue(CellsProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != CellsProperty)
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
        var width = double.IsInfinity(availableSize.Width) ? 420 : Math.Max(240, availableSize.Width);
        return new Size(width, 134);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var bounds = Bounds;
        var cells = Cells;
        if (bounds.Width <= 40 || bounds.Height <= 40 || cells is null || cells.Count == 0)
        {
            return;
        }

        var textBrush = ResolveBrush("MutedTextBrush", Brushes.Gray);
        var emptyCellBrush = ResolveBrush("MutedBrush", new SolidColorBrush(Color.FromArgb(40, 148, 163, 184)));
        var typeface = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Medium);

        var weeks = Math.Max(1, cells.Count / 7);
        const double leftPad = 26;
        const double topPad = 10;
        const double rightPad = 6;
        var gap = weeks > 26 ? 2.0 : 3.0;

        var cellSizeByW = Math.Floor((bounds.Width - leftPad - rightPad - ((weeks - 1) * gap)) / weeks);
        var cellSizeByH = Math.Floor((bounds.Height - topPad - 20 - (6 * gap)) / 7);
        var cellSize = Math.Clamp(Math.Min(cellSizeByW, cellSizeByH), 5, 16);

        var dayLabels = new[] { "Mon", "", "Wed", "", "Fri", "", "Sun" };
        for (var row = 0; row < 7; row++)
        {
            if (dayLabels[row].Length > 0)
            {
                var label = new FormattedText(dayLabels[row], CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 9.5, textBrush);
                var y = topPad + row * (cellSize + gap) + (cellSize - label.Height) / 2;
                context.DrawText(label, new Point(0, y));
            }
        }

        var chart3Color = ThemeResourceHelper.ResolveColor(this, "Chart3Brush", Colors.DodgerBlue);
        var chart4Color = ThemeResourceHelper.ResolveColor(this, "Chart4Brush", Colors.MediumSeaGreen);
        var levelBrushes = new IBrush[]
        {
            emptyCellBrush,
            new SolidColorBrush(Color.FromArgb(0x5A, chart3Color.R, chart3Color.G, chart3Color.B)),
            new SolidColorBrush(Color.FromArgb(0xA8, chart3Color.R, chart3Color.G, chart3Color.B)),
            new SolidColorBrush(Color.FromArgb(0xC8, chart4Color.R, chart4Color.G, chart4Color.B)),
            new SolidColorBrush(chart4Color)
        };

        for (var i = 0; i < cells.Count; i++)
        {
            var col = i / 7;
            var row = i % 7;
            var cell = cells[i];
            var x = leftPad + col * (cellSize + gap);
            var y = topPad + row * (cellSize + gap);
            var level = Math.Clamp(cell.IntensityLevel, 0, levelBrushes.Length - 1);
            context.DrawRectangle(levelBrushes[level], null, new Rect(x, y, cellSize, cellSize), 3, 3);
        }

        // Legend at bottom right
        var legendY = topPad + 7 * (cellSize + gap) + 4;
        var lessText = new FormattedText("Less", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 9.5, textBrush);
        var moreText = new FormattedText("More", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 9.5, textBrush);
        var legendW = lessText.Width + 6 + (5 * 11) + 4 + moreText.Width;
        var lx = Math.Max(leftPad, bounds.Width - rightPad - legendW);

        context.DrawText(lessText, new Point(lx, legendY));
        lx += lessText.Width + 6;
        for (var lvl = 0; lvl < levelBrushes.Length; lvl++)
        {
            context.DrawRectangle(levelBrushes[lvl], null, new Rect(lx, legendY + 1, 9, 9), 2, 2);
            lx += 11;
        }

        context.DrawText(moreText, new Point(lx + 2, legendY));
    }

    private IBrush ResolveBrush(string key, IBrush fallback) =>
        ThemeResourceHelper.ResolveBrush(this, key, fallback);
}

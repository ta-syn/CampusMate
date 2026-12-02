using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using CampusMate.Infrastructure;
using CampusMate.Services;

namespace CampusMate.Views.Components;

/// <summary>
/// Pure Avalonia native Markdown AST renderer displaying headings, checklists, lists,
/// code blocks, blockquotes, bold/italic/code inlines cleanly with zero WebView overhead.
/// </summary>
public sealed class MarkdownNoteView : Border
{
    public static readonly StyledProperty<string?> MarkdownTextProperty =
        AvaloniaProperty.Register<MarkdownNoteView, string?>(nameof(MarkdownText));

    private readonly StackPanel _container;
    private IDisposable? _themeSubscription;

    public MarkdownNoteView()
    {
        _container = new StackPanel
        {
            Spacing = 8
        };
        Child = _container;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _themeSubscription?.Dispose();
        _themeSubscription = ThemeResourceHelper.AttachThemeRefresh(this, RebuildBlocks);
        if (!string.IsNullOrWhiteSpace(MarkdownText))
        {
            RebuildBlocks();
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _themeSubscription?.Dispose();
        _themeSubscription = null;
    }

    public string? MarkdownText
    {
        get => GetValue(MarkdownTextProperty);
        set => SetValue(MarkdownTextProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == MarkdownTextProperty)
        {
            RebuildBlocks();
        }
    }

    private void RebuildBlocks()
    {
        _container.Children.Clear();
        var blocks = MarkdownBlockParser.Parse(MarkdownText);
        if (blocks.Count == 0)
        {
            _container.Children.Add(new TextBlock
            {
                Classes = { "meta-text" },
                Text = "Start typing Markdown notes (# headings, - [ ] checklists, **bold**, `code`) to preview..."
            });
            return;
        }

        foreach (var block in blocks)
        {
            _container.Children.Add(BuildControlForBlock(block));
        }
    }

    private Control BuildControlForBlock(MarkdownBlock block) => block switch
    {
        MarkdownHeadingBlock h => BuildHeading(h),
        MarkdownChecklistBlock c => BuildChecklist(c),
        MarkdownBulletBlock b => BuildListRow("•", b.Inlines),
        MarkdownNumberedBlock n => BuildListRow(n.NumberLabel, n.Inlines),
        MarkdownQuoteBlock q => BuildQuote(q),
        MarkdownCodeBlock code => BuildCodeBlock(code),
        MarkdownHorizontalRuleBlock => new Border
        {
            Height = 1,
            Margin = new Thickness(0, 4),
            Background = ResolveBrush("BorderSubtleBrush", Brushes.DimGray)
        },
        MarkdownParagraphBlock p => BuildRichText(p.Inlines, 14, FontWeight.Normal),
        _ => new TextBlock()
    };

    private SelectableTextBlock BuildHeading(MarkdownHeadingBlock heading)
    {
        var fontSize = heading.Level switch
        {
            1 => 20.0,
            2 => 17.0,
            _ => 15.0
        };
        var tb = BuildRichText(heading.Inlines, fontSize, FontWeight.SemiBold);
        tb.Margin = new Thickness(0, heading.Level == 1 ? 6 : 4, 0, 2);
        return tb;
    }

    private Grid BuildChecklist(MarkdownChecklistBlock item)
    {
        var row = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*"),
            ColumnSpacing = 8
        };

        var box = new Border
        {
            Width = 18,
            Height = 18,
            CornerRadius = new CornerRadius(5),
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 2, 0, 0),
            Background = item.IsChecked
                ? ResolveBrush("SuccessSoftBrush", Brushes.MediumSeaGreen)
                : Brushes.Transparent,
            BorderBrush = item.IsChecked
                ? ResolveBrush("SuccessBrush", Brushes.MediumSeaGreen)
                : ResolveBrush("BorderSubtleBrush", Brushes.Gray),
            BorderThickness = new Thickness(1.4),
            Child = new TextBlock
            {
                Text = item.IsChecked ? "✓" : string.Empty,
                FontSize = 11,
                FontWeight = FontWeight.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = ResolveBrush("SuccessForegroundBrush", Brushes.White)
            }
        };
        Grid.SetColumn(box, 0);

        var text = BuildRichText(item.Inlines, 13.5, FontWeight.Normal);
        if (item.IsChecked)
        {
            text.Opacity = 0.72;
        }

        Grid.SetColumn(text, 1);

        row.Children.Add(box);
        row.Children.Add(text);
        return row;
    }

    private Grid BuildListRow(string marker, IReadOnlyList<MarkdownInlineSpan> inlines)
    {
        var row = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*"),
            ColumnSpacing = 8,
            Margin = new Thickness(6, 0, 0, 0)
        };

        var bullet = new TextBlock
        {
            Text = marker,
            FontSize = 13.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = ResolveBrush("PrimaryBrush", Brushes.DodgerBlue),
            VerticalAlignment = VerticalAlignment.Top
        };
        Grid.SetColumn(bullet, 0);

        var text = BuildRichText(inlines, 13.5, FontWeight.Normal);
        Grid.SetColumn(text, 1);

        row.Children.Add(bullet);
        row.Children.Add(text);
        return row;
    }

    private Border BuildQuote(MarkdownQuoteBlock quote)
    {
        var inner = BuildRichText(quote.Inlines, 13.5, FontWeight.Normal);
        inner.FontStyle = FontStyle.Italic;
        inner.Foreground = ResolveBrush("MutedTextBrush", Brushes.LightGray);

        return new Border
        {
            Padding = new Thickness(12, 6, 8, 6),
            BorderThickness = new Thickness(3, 0, 0, 0),
            BorderBrush = ResolveBrush("PrimaryBrush", Brushes.DodgerBlue),
            Background = ResolveBrush("SurfaceBrush", Brushes.Transparent),
            Child = inner
        };
    }

    private Border BuildCodeBlock(MarkdownCodeBlock code)
    {
        return new Border
        {
            Padding = new Thickness(12, 10),
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            BorderBrush = ResolveBrush("BorderSubtleBrush", Brushes.DimGray),
            Background = ResolveBrush("AppBackgroundBrush", Brushes.Black),
            Child = new SelectableTextBlock
            {
                Text = code.Code,
                FontFamily = new FontFamily("JetBrains Mono, Consolas, Menlo, monospace"),
                FontSize = 12.5,
                TextWrapping = TextWrapping.Wrap,
                Foreground = ResolveBrush("PrimaryTextBrush", Brushes.White)
            }
        };
    }

    private SelectableTextBlock BuildRichText(IReadOnlyList<MarkdownInlineSpan> spans, double fontSize, FontWeight baseWeight)
    {
        var tb = new SelectableTextBlock
        {
            FontSize = fontSize,
            LineHeight = Math.Round(fontSize * 1.55),
            TextWrapping = TextWrapping.Wrap,
            FontWeight = baseWeight,
            Foreground = ResolveBrush("PrimaryTextBrush", Brushes.White)
        };

        var inlines = tb.Inlines;
        if (inlines is null)
        {
            return tb;
        }

        foreach (var span in spans)
        {
            var run = new Run(span.Text);
            switch (span.Kind)
            {
                case MarkdownInlineKind.Bold:
                    run.FontWeight = FontWeight.Bold;
                    break;
                case MarkdownInlineKind.Italic:
                    run.FontStyle = FontStyle.Italic;
                    break;
                case MarkdownInlineKind.BoldItalic:
                    run.FontWeight = FontWeight.Bold;
                    run.FontStyle = FontStyle.Italic;
                    break;
                case MarkdownInlineKind.InlineCode:
                    run.FontFamily = new FontFamily("JetBrains Mono, Consolas, Menlo, monospace");
                    run.Background = ResolveBrush("MutedBrush", Brushes.DarkSlateGray);
                    break;
            }

            inlines.Add(run);
        }

        return tb;
    }

    private IBrush ResolveBrush(string key, IBrush fallback) =>
        ThemeResourceHelper.ResolveBrush(this, key, fallback);
}

using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;

namespace CampusMate.Views.Components;

/// <summary>
/// Reusable SQL-backed Next/Previous pagination bar shared across list-heavy workspaces.
/// Automatically hides when all matching rows fit inside a single page.
/// </summary>
public partial class PagerBar : UserControl
{
    public static readonly StyledProperty<string> PageSummaryProperty =
        AvaloniaProperty.Register<PagerBar, string>(nameof(PageSummary), "Page 1 of 1");

    public static readonly StyledProperty<bool> HasPreviousPageProperty =
        AvaloniaProperty.Register<PagerBar, bool>(nameof(HasPreviousPage));

    public static readonly StyledProperty<bool> HasNextPageProperty =
        AvaloniaProperty.Register<PagerBar, bool>(nameof(HasNextPage));

    public static readonly StyledProperty<bool> IsMultiPageProperty =
        AvaloniaProperty.Register<PagerBar, bool>(nameof(IsMultiPage));

    public static readonly StyledProperty<ICommand?> PreviousCommandProperty =
        AvaloniaProperty.Register<PagerBar, ICommand?>(nameof(PreviousCommand));

    public static readonly StyledProperty<ICommand?> NextCommandProperty =
        AvaloniaProperty.Register<PagerBar, ICommand?>(nameof(NextCommand));

    public PagerBar()
    {
        InitializeComponent();
    }

    public string PageSummary
    {
        get => GetValue(PageSummaryProperty);
        set => SetValue(PageSummaryProperty, value);
    }

    public bool HasPreviousPage
    {
        get => GetValue(HasPreviousPageProperty);
        set => SetValue(HasPreviousPageProperty, value);
    }

    public bool HasNextPage
    {
        get => GetValue(HasNextPageProperty);
        set => SetValue(HasNextPageProperty, value);
    }

    public bool IsMultiPage
    {
        get => GetValue(IsMultiPageProperty);
        set => SetValue(IsMultiPageProperty, value);
    }

    public ICommand? PreviousCommand
    {
        get => GetValue(PreviousCommandProperty);
        set => SetValue(PreviousCommandProperty, value);
    }

    public ICommand? NextCommand
    {
        get => GetValue(NextCommandProperty);
        set => SetValue(NextCommandProperty, value);
    }
}

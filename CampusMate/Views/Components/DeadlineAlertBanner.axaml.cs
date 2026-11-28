using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using CampusMate.Models;

namespace CampusMate.Views.Components;

/// <summary>
/// Reusable non-mutating in-app deadline reminder card displaying urgent overdue assignments,
/// due-today/tomorrow tasks, and exams happening today or tomorrow.
/// </summary>
public partial class DeadlineAlertBanner : UserControl
{
    public static readonly StyledProperty<string> TitleProperty =
        AvaloniaProperty.Register<DeadlineAlertBanner, string>(nameof(Title), "Upcoming Deadline Reminders");

    public static readonly StyledProperty<string> SubtitleProperty =
        AvaloniaProperty.Register<DeadlineAlertBanner, string>(
            nameof(Subtitle),
            "Calculated live from your local SQLite dates — read-only reminders never alter saved records");

    public static readonly StyledProperty<IReadOnlyList<DeadlineAlertItem>?> AlertsProperty =
        AvaloniaProperty.Register<DeadlineAlertBanner, IReadOnlyList<DeadlineAlertItem>?>(nameof(Alerts));

    public DeadlineAlertBanner()
    {
        InitializeComponent();
        UpdateVisibility();
    }

    public string Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Subtitle
    {
        get => GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    public IReadOnlyList<DeadlineAlertItem>? Alerts
    {
        get => GetValue(AlertsProperty);
        set => SetValue(AlertsProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == AlertsProperty)
        {
            UpdateVisibility();
        }
    }

    private void UpdateVisibility()
    {
        IsVisible = Alerts is { Count: > 0 };
    }
}

using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;

namespace CampusMate.Views.Components;

/// <summary>
/// Reusable accessible confirmation dialog overlay used before destructive delete actions.
/// </summary>
public partial class ConfirmationDialog : UserControl
{
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<ConfirmationDialog, bool>(nameof(IsOpen));

    public static readonly StyledProperty<bool> IsBusyProperty =
        AvaloniaProperty.Register<ConfirmationDialog, bool>(nameof(IsBusy));

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<ConfirmationDialog, string?>(nameof(Title), "Confirm Action");

    public static readonly StyledProperty<string?> MessageProperty =
        AvaloniaProperty.Register<ConfirmationDialog, string?>(nameof(Message));

    public static readonly StyledProperty<string?> WarningNoteProperty =
        AvaloniaProperty.Register<ConfirmationDialog, string?>(nameof(WarningNote));

    public static readonly StyledProperty<string> ConfirmTextProperty =
        AvaloniaProperty.Register<ConfirmationDialog, string>(nameof(ConfirmText), "Delete");

    public static readonly StyledProperty<string> CancelTextProperty =
        AvaloniaProperty.Register<ConfirmationDialog, string>(nameof(CancelText), "Cancel");

    public static readonly StyledProperty<ICommand?> ConfirmCommandProperty =
        AvaloniaProperty.Register<ConfirmationDialog, ICommand?>(nameof(ConfirmCommand));

    public static readonly StyledProperty<ICommand?> CancelCommandProperty =
        AvaloniaProperty.Register<ConfirmationDialog, ICommand?>(nameof(CancelCommand));

    public ConfirmationDialog()
    {
        InitializeComponent();
        UpdateDialogVisibility();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsOpenProperty)
        {
            UpdateDialogVisibility();
        }
    }

    private void UpdateDialogVisibility()
    {
        IsVisible = IsOpen;
        IsHitTestVisible = IsOpen;
    }

    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public bool IsBusy
    {
        get => GetValue(IsBusyProperty);
        set => SetValue(IsBusyProperty, value);
    }

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Message
    {
        get => GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public string? WarningNote
    {
        get => GetValue(WarningNoteProperty);
        set => SetValue(WarningNoteProperty, value);
    }

    public string ConfirmText
    {
        get => GetValue(ConfirmTextProperty);
        set => SetValue(ConfirmTextProperty, value);
    }

    public string CancelText
    {
        get => GetValue(CancelTextProperty);
        set => SetValue(CancelTextProperty, value);
    }

    public ICommand? ConfirmCommand
    {
        get => GetValue(ConfirmCommandProperty);
        set => SetValue(ConfirmCommandProperty, value);
    }

    public ICommand? CancelCommand
    {
        get => GetValue(CancelCommandProperty);
        set => SetValue(CancelCommandProperty, value);
    }
}
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;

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

    private TopLevel? _hookedTopLevel;

    public ConfirmationDialog()
    {
        InitializeComponent();
        Focusable = true;
        UpdateDialogVisibility();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        UpdateTopLevelEscapeHook();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        UnhookTopLevelEscape();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsOpenProperty)
        {
            UpdateDialogVisibility();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape && IsOpen && !IsBusy && TryInvokeCancel())
        {
            e.Handled = true;
        }
    }

    private void OnBackdropPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!IsOpen || IsBusy)
        {
            return;
        }

        if (ReferenceEquals(e.Source, BackdropRoot) && TryInvokeCancel())
        {
            e.Handled = true;
        }
    }

    private void OnTopLevelKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && IsOpen && !IsBusy && TryInvokeCancel())
        {
            e.Handled = true;
        }
    }

    private void UpdateDialogVisibility()
    {
        IsVisible = IsOpen;
        IsHitTestVisible = IsOpen;
        UpdateTopLevelEscapeHook();

        if (IsOpen)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (IsOpen)
                {
                    CancelButton?.Focus();
                }
            }, DispatcherPriority.Input);
        }
    }

    private void UpdateTopLevelEscapeHook()
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (!IsOpen || topLevel is null)
        {
            UnhookTopLevelEscape();
            return;
        }

        if (ReferenceEquals(_hookedTopLevel, topLevel))
        {
            return;
        }

        UnhookTopLevelEscape();
        _hookedTopLevel = topLevel;
        _hookedTopLevel.AddHandler(KeyDownEvent, OnTopLevelKeyDown, RoutingStrategies.Tunnel);
    }

    private void UnhookTopLevelEscape()
    {
        if (_hookedTopLevel is not null)
        {
            _hookedTopLevel.RemoveHandler(KeyDownEvent, OnTopLevelKeyDown);
            _hookedTopLevel = null;
        }
    }

    private bool TryInvokeCancel()
    {
        var command = CancelCommand;
        if (command is null || !command.CanExecute(null))
        {
            return false;
        }

        command.Execute(null);
        return true;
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

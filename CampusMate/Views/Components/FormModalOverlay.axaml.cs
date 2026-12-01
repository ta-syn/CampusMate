using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace CampusMate.Views.Components;

/// <summary>
/// Focused modal overlay host for Add/Edit entity forms so opening forms preserves underlying
/// list scroll position, supports Escape &amp; backdrop dismissal, and scrolls comfortably on compact windows.
/// </summary>
public partial class FormModalOverlay : UserControl
{
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<FormModalOverlay, bool>(nameof(IsOpen));

    public static readonly StyledProperty<bool> IsBusyProperty =
        AvaloniaProperty.Register<FormModalOverlay, bool>(nameof(IsBusy));

    public static readonly StyledProperty<double> MaxModalWidthProperty =
        AvaloniaProperty.Register<FormModalOverlay, double>(nameof(MaxModalWidth), 780.0);

    public static readonly StyledProperty<ICommand?> CancelCommandProperty =
        AvaloniaProperty.Register<FormModalOverlay, ICommand?>(nameof(CancelCommand));

    public static readonly StyledProperty<object?> ModalContentProperty =
        AvaloniaProperty.Register<FormModalOverlay, object?>(nameof(ModalContent));

    private TopLevel? _hookedTopLevel;

    public FormModalOverlay()
    {
        InitializeComponent();
        Focusable = true;
        UpdateOverlayVisibility();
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
            UpdateOverlayVisibility();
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

    private void UpdateOverlayVisibility()
    {
        IsVisible = IsOpen;
        IsHitTestVisible = IsOpen;
        UpdateTopLevelEscapeHook();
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

    public bool IsOpen { get => GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    public bool IsBusy { get => GetValue(IsBusyProperty); set => SetValue(IsBusyProperty, value); }
    public double MaxModalWidth { get => GetValue(MaxModalWidthProperty); set => SetValue(MaxModalWidthProperty, value); }
    public ICommand? CancelCommand { get => GetValue(CancelCommandProperty); set => SetValue(CancelCommandProperty, value); }
    public object? ModalContent { get => GetValue(ModalContentProperty); set => SetValue(ModalContentProperty, value); }
}

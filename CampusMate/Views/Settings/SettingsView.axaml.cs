using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace CampusMate.Views.Settings;

public partial class SettingsView : UserControl
{
    private MainWindow? _attachedWindow;

    public SettingsView()
    {
        InitializeComponent();
        AttachedToVisualTree += OnViewAttachedToVisualTree;
        DetachedFromVisualTree += OnViewDetachedFromVisualTree;
    }

    private void OnViewAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is MainWindow window)
        {
            if (_attachedWindow is not null && !ReferenceEquals(_attachedWindow, window))
            {
                _attachedWindow.DesktopScreenFillChanged -= OnDesktopScreenFillChanged;
            }

            _attachedWindow = window;
            _attachedWindow.DesktopScreenFillChanged -= OnDesktopScreenFillChanged;
            _attachedWindow.DesktopScreenFillChanged += OnDesktopScreenFillChanged;
            SyncFillScreenButtonState(window.IsDesktopScreenFilled);
        }
    }

    private void OnViewDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (_attachedWindow is not null)
        {
            _attachedWindow.DesktopScreenFillChanged -= OnDesktopScreenFillChanged;
            _attachedWindow = null;
        }
    }

    private void OnDesktopScreenFillChanged(bool isFilled) => SyncFillScreenButtonState(isFilled);

    private void SyncFillScreenButtonState(bool isFilled)
    {
        FillDesktopScreenLabel.Text = isFilled ? "Restore Size" : "Fill Screen";
        FillDesktopScreenButton.Classes.Set("active", isFilled);
    }

    private void OnFillDesktopScreenClicked(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is MainWindow mainWindow)
        {
            mainWindow.ToggleFillDesktopWorkspace();
            SyncFillScreenButtonState(mainWindow.IsDesktopScreenFilled);
        }
    }
}

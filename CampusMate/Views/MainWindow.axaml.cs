using Avalonia.Controls;
using Avalonia.Input;
using CampusMate.ViewModels;

namespace CampusMate.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        KeyDown += OnWindowKeyDown;
    }

    private void OnSearchBackdropPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is MainViewModel vm && vm.ShowGlobalSearchOverlay)
        {
            vm.CloseGlobalSearchCommand.Execute(null);
        }
    }

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && DataContext is MainViewModel vm && vm.ShowGlobalSearchOverlay)
        {
            vm.CloseGlobalSearchCommand.Execute(null);
            e.Handled = true;
        }
    }
}

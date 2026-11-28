using Avalonia.Controls;
using Avalonia.Input;
using CampusMate.ViewModels;

namespace CampusMate.Views.Components;

/// <summary>
/// Reusable application top header bar with section context, live cross-module search,
/// theme toggle, and profile shortcut.
/// </summary>
public partial class AppHeader : UserControl
{
    public AppHeader()
    {
        InitializeComponent();
    }

    private void OnGlobalSearchGotFocus(object? sender, FocusChangedEventArgs e)
    {
        if (DataContext is MainViewModel vm && vm.HasGlobalSearchText && !vm.IsGlobalSearchOpen)
        {
            vm.ReopenGlobalSearchCommand.Execute(null);
        }
    }

    /// <summary>
    /// Focuses the header global search input cleanly (e.g., on Cmd+K / Ctrl+K).
    /// </summary>
    public void FocusGlobalSearch() => HeaderSearchField.FocusInput();
}

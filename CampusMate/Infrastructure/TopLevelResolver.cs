using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace CampusMate.Infrastructure;

/// <summary>
/// Resolves the active desktop or single-view <see cref="TopLevel"/> for native file pickers.
/// </summary>
internal static class TopLevelResolver
{
    public static TopLevel? ResolveActiveTopLevel()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var activeWindow = desktop.Windows.FirstOrDefault(w => w.IsActive) ?? desktop.MainWindow;
            if (activeWindow is not null)
            {
                return TopLevel.GetTopLevel(activeWindow);
            }
        }

        if (Application.Current?.ApplicationLifetime is ISingleViewApplicationLifetime singleView &&
            singleView.MainView is not null)
        {
            return TopLevel.GetTopLevel(singleView.MainView);
        }

        return null;
    }
}

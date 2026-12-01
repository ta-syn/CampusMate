using Avalonia;
using System;
using System.Threading;

namespace CampusMate;

sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        // Named kernel handle detected by the Windows Inno Setup installer (AppMutex + CloseApplications=yes)
        // so upgrades prompt/close running instances cleanly without locked-file write failures.
        using var installerInstanceMutex = new Mutex(initiallyOwned: false, name: "CampusMateDesktopSingleMutex");
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}

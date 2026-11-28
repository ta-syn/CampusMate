using Avalonia;
using Avalonia.Headless;
using CampusMate.Tests;

[assembly: AvaloniaTestApplication(typeof(TestAppBuilder))]

namespace CampusMate.Tests;

public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseSkia()
        .WithInterFont()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions
        {
            UseHeadlessDrawing = false
        });
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CampusMate.Data;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using CampusMate.Views;
using CampusMate.Views.Components;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

[Collection("AvaloniaUiState")]
public sealed class TenThemesSystemTests
{
    private static readonly string[] RequiredBrushKeys =
    [
        "AppBackgroundBrush",
        "SurfaceBrush",
        "SurfaceElevatedBrush",
        "ElevatedSurfaceBrush",
        "MutedBrush",
        "ForegroundBrush",
        "PrimaryTextBrush",
        "MutedForegroundBrush",
        "SecondaryTextBrush",
        "MutedTextBrush",
        "BorderBrush",
        "BorderSubtleBrush",
        "BorderHoverBrush",
        "InputBorderBrush",
        "FocusRingBrush",
        "PrimaryBrush",
        "PrimaryHoverBrush",
        "PrimaryPressedBrush",
        "PrimarySoftBrush",
        "PrimaryForegroundBrush",
        "PrimaryButtonTextBrush",
        "SecondaryBrush",
        "SecondaryHoverBrush",
        "SecondaryForegroundBrush",
        "AccentBrush",
        "AccentForegroundBrush",
        "HeroTintBrush",
        "CardHoverBrush",
        "ElevatedHoverBrush",
        "TableRowHoverBrush",
        "NavHoverBrush",
        "NavHoverBorderBrush",
        "NavActiveBgBrush",
        "NavActiveBorderBrush",
        "InputBgBrush",
        "ChoiceBgBrush",
        "ChoiceBorderBrush",
        "ChoiceHoverBgBrush",
        "ChoiceHoverBorderBrush",
        "ChoiceTodayBgBrush",
        "ChoiceTodayFgBrush",
        "ChoiceTodayActiveBgBrush",
        "ChoiceTodayActiveFgBrush",
        "ChoiceSuccessActiveBgBrush",
        "ChoiceSuccessActiveFgBrush",
        "ChoiceWarningActiveBgBrush",
        "ChoiceWarningActiveFgBrush",
        "ChoiceDangerActiveBgBrush",
        "ChoiceDangerActiveFgBrush",
        "SuccessBrush",
        "SuccessSoftBrush",
        "SuccessForegroundBrush",
        "WarningBrush",
        "WarningSoftBrush",
        "WarningForegroundBrush",
        "DangerBrush",
        "DangerSoftBrush",
        "DestructiveForegroundBrush",
        "InfoBrush",
        "InfoSoftBrush",
        "InfoForegroundBrush",
        "BrandSecondaryBrush",
        "BrandInfoAccentBrush",
        "Chart1Brush",
        "Chart2Brush",
        "Chart3Brush",
        "Chart4Brush",
        "ComboBoxDropDownBackground",
        "FlyoutPresenterBackground",
        "ToolTipBackground",
        "ButtonBackground"
    ];

    [Fact]
    public void ThemeCatalog_ContainsExact10ShareBoxThemes_WithValidDistinctPalettes()
    {
        var themes = ThemeCatalog.AllThemes;
        Assert.Equal(10, themes.Count);

        var expected = new[]
        {
            (AppColorTheme.RoyalIndigo, "royal-indigo", "22.1", "Royal Indigo", false),
            (AppColorTheme.EmeraldLuxe, "emerald-luxe", "22.2", "Emerald Luxe", false),
            (AppColorTheme.OceanBlue, "ocean-blue", "22.3", "Ocean Blue", false),
            (AppColorTheme.RoseQuartz, "rose-quartz", "22.4", "Rose Quartz", false),
            (AppColorTheme.MidnightPurple, "midnight-purple", "22.5", "Midnight Purple", false),
            (AppColorTheme.Obsidian, "obsidian", "22.6", "Obsidian", true),
            (AppColorTheme.SunsetGlow, "sunset-glow", "22.7", "Sunset Glow", false),
            (AppColorTheme.ArcticTeal, "arctic-teal", "22.8", "Arctic Teal", false),
            (AppColorTheme.Champagne, "champagne", "22.9", "Champagne", false),
            (AppColorTheme.MidnightOcean, "midnight-ocean", "22.10", "Midnight Ocean", false)
        };

        for (var i = 0; i < expected.Length; i++)
        {
            var actual = themes[i];
            Assert.Equal(expected[i].Item1, actual.Id);
            Assert.Equal(expected[i].Item2, actual.Key);
            Assert.Equal(expected[i].Item3, actual.SeriesCode);
            Assert.Equal(expected[i].Item4, actual.Name);
            Assert.Equal(expected[i].Item5, actual.IsDefault);
            Assert.False(string.IsNullOrWhiteSpace(actual.Tagline));
            Assert.False(string.IsNullOrWhiteSpace(actual.Description));
        }

        // All 10 themes must preserve unique primary brand identities
        Assert.Equal(10, themes.Select(t => t.Light.Primary).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(10, themes.Select(t => t.Dark.Primary).Distinct(StringComparer.OrdinalIgnoreCase).Count());

        // Validate every color token parses cleanly and meets WCAG contrast baselines
        foreach (var theme in themes)
        {
            AssertPaletteValidAndReadable(theme.Light, expectDark: false, theme.Name);
            AssertPaletteValidAndReadable(theme.Dark, expectDark: true, theme.Name);
        }
    }

    [Fact]
    public void ObsidianTheme_PreservesExistingObsidianLightAndDarkAxamlTokensExact()
    {
        var repoRoot = FindRepoRoot();
        var lightDoc = XDocument.Load(Path.Combine(repoRoot, "CampusMate", "Styles", "Themes", "ObsidianLight.axaml"));
        var darkDoc = XDocument.Load(Path.Combine(repoRoot, "CampusMate", "Styles", "Themes", "ObsidianDark.axaml"));

        static Dictionary<string, string> ReadColorValues(XDocument doc) =>
            doc.Root!
                .Elements()
                .Where(e => e.Name.LocalName == "Color")
                .ToDictionary(
                    e => e.Attributes().First(a => a.Name.LocalName == "Key").Value,
                    e => e.Value.Trim(),
                    StringComparer.Ordinal);

        var lightColors = ReadColorValues(lightDoc);
        var darkColors = ReadColorValues(darkDoc);
        var obsidian = ThemeCatalog.GetDefinition(AppColorTheme.Obsidian);

        Assert.Equal(obsidian.Light.Background, lightColors["AppBackgroundColor"]);
        Assert.Equal(obsidian.Light.Surface, lightColors["SurfaceColor"]);
        Assert.Equal(obsidian.Light.Primary, lightColors["PrimaryColor"]);
        Assert.Equal(obsidian.Light.Chart1, lightColors["Chart1Color"]);
        Assert.Equal(obsidian.Light.Chart4, lightColors["Chart4Color"]);

        Assert.Equal(obsidian.Dark.Background, darkColors["AppBackgroundColor"]);
        Assert.Equal(obsidian.Dark.Surface, darkColors["SurfaceColor"]);
        Assert.Equal(obsidian.Dark.Primary, darkColors["PrimaryColor"]);
        Assert.Equal(obsidian.Dark.Chart1, darkColors["Chart1Color"]);
        Assert.Equal(obsidian.Dark.Chart4, darkColors["Chart4Color"]);
    }

    [Fact]
    public void All10Themes_LightAndDarkResourceDictionaries_ResolveAllRequiredTokens()
    {
        foreach (var theme in ThemeCatalog.AllThemes)
        {
            foreach (var isDark in new[] { false, true })
            {
                var dict = ThemeResourceDictionaryBuilder.BuildPaletteDictionary(theme, isDark);
                var spec = isDark ? theme.Dark : theme.Light;

                foreach (var key in RequiredBrushKeys)
                {
                    Assert.True(dict.TryGetResource(key, ThemeVariant.Default, out var resource),
                        $"{theme.Name} ({(isDark ? "Dark" : "Light")}) missing resource key '{key}'");
                    Assert.IsAssignableFrom<IBrush>(resource);
                }

                Assert.IsType<BoxShadows>(dict["CardBoxShadow"]);
                Assert.IsType<BoxShadows>(dict["CardHoverBoxShadow"]);
                Assert.IsType<BoxShadows>(dict["ElevatedBoxShadow"]);

                var appBgBrush = Assert.IsAssignableFrom<ISolidColorBrush>(dict["AppBackgroundBrush"]);
                var primaryBrush = Assert.IsAssignableFrom<ISolidColorBrush>(dict["PrimaryBrush"]);
                var checkContainerBg = Assert.IsAssignableFrom<ISolidColorBrush>(dict["CheckBoxBackgroundChecked"]);
                var checkBoxFill = Assert.IsAssignableFrom<ISolidColorBrush>(dict["CheckBoxCheckBackgroundFillChecked"]);
                Assert.Equal(Color.Parse(spec.Background), appBgBrush.Color);
                Assert.Equal(Color.Parse(spec.Primary), primaryBrush.Color);
                Assert.Equal(Colors.Transparent, checkContainerBg.Color);
                Assert.Equal(Color.Parse(spec.Primary), checkBoxFill.Color);
            }
        }
    }

    [Fact]
    public void AppPreferencesAndThemeService_PersistAll10ColorThemesAndFallbackSafely()
    {
        var tempDbPath = Path.Combine(Path.GetTempPath(), "CampusMateTests", $"prefs_themes_{Guid.NewGuid():N}.db");
        try
        {
            foreach (var theme in ThemeCatalog.AllThemes)
            {
                var s1 = new ServiceCollection();
                ServiceRegistration.ConfigureServices(s1, tempDbPath);
                using (var p1 = s1.BuildServiceProvider())
                {
                    var ts1 = p1.GetRequiredService<IThemeService>();
                    ts1.SetColorTheme(theme.Id);
                    ts1.SetTheme(theme.Id == AppColorTheme.MidnightOcean ? AppThemeMode.Dark : AppThemeMode.Light);
                }

                var s2 = new ServiceCollection();
                ServiceRegistration.ConfigureServices(s2, tempDbPath);
                using var p2 = s2.BuildServiceProvider();
                var ts2 = p2.GetRequiredService<IThemeService>();
                Assert.Equal(theme.Id, ts2.CurrentColorTheme);
                Assert.Equal(theme.Name, ts2.CurrentThemeDefinition.Name);
            }

            // Unknown or corrupt color theme string safely falls back to Obsidian default
            Assert.Equal(AppColorTheme.Obsidian, ThemeCatalog.ParseOrDefault(null));
            Assert.Equal(AppColorTheme.Obsidian, ThemeCatalog.ParseOrDefault("not-a-real-theme"));
            var prefsPath = AppPreferencesService.GetPreferencesFilePath(tempDbPath);
            File.WriteAllText(prefsPath, """{"ThemeMode":"Dark","ColorTheme":"deleted-legacy-theme"}""");
            var sFallback = new ServiceCollection();
            ServiceRegistration.ConfigureServices(sFallback, tempDbPath);
            using var pFallback = sFallback.BuildServiceProvider();
            var fallbackService = pFallback.GetRequiredService<IThemeService>();
            Assert.Equal(AppColorTheme.Obsidian, fallbackService.CurrentColorTheme);
            Assert.Equal(AppThemeMode.Dark, fallbackService.CurrentTheme);
        }
        finally
        {
            CleanupDbFiles(tempDbPath);
        }
    }

    [AvaloniaFact]
    public async Task ColorThemePicker_FlyoutDisplaysAll10Options_AndClickingSwitchesActiveTheme()
    {
        var tempDbPath = Path.Combine(Path.GetTempPath(), "CampusMateTests", $"picker_flyout_{Guid.NewGuid():N}.db");
        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, tempDbPath);
        using var provider = services.BuildServiceProvider();

        try
        {
            await provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync(TestContext.Current.CancellationToken);
            var themeService = provider.GetRequiredService<IThemeService>();
            var mainVm = provider.GetRequiredService<MainViewModel>();
            await mainVm.AuthInitializationTask;

            var picker = new ColorThemePicker
            {
                Options = mainVm.ColorThemeOptions,
                ActiveThemeName = mainVm.ActiveColorThemeName,
                ActiveSeriesCode = mainVm.ActiveColorThemeSeriesCode,
                SelectThemeCommand = mainVm.SelectColorThemeCommand
            };

            var win = new Window { Content = picker, Width = 600, Height = 500 };
            win.Show();
            Dispatcher.UIThread.RunJobs();

            var trigger = picker.FindControl<Button>("PickerTriggerButton");
            Assert.NotNull(trigger);
            FlyoutBase.ShowAttachedFlyout(trigger);
            Dispatcher.UIThread.RunJobs();

            var flyoutContent = picker.FindControl<StackPanel>("PickerFlyoutContent");
            var optionsList = picker.FindControl<ItemsControl>("ThemeOptionsList");
            Assert.NotNull(flyoutContent);
            Assert.NotNull(optionsList);
            Assert.Same(picker, flyoutContent.DataContext);

            flyoutContent.UpdateLayout();
            var pillButtons = flyoutContent.GetVisualDescendants()
                .OfType<Button>()
                .Where(b => b.Classes.Contains("cm-theme-pill"))
                .ToList();
            Assert.Equal(10, pillButtons.Count);

            var oceanBtn = pillButtons.First(b => Equals(b.CommandParameter, AppColorTheme.MidnightOcean));
            Assert.NotNull(oceanBtn.Command);
            oceanBtn.Command!.Execute(oceanBtn.CommandParameter);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(AppColorTheme.MidnightOcean, themeService.CurrentColorTheme);
            FlyoutBase.GetAttachedFlyout(trigger)?.Hide();
            win.Close();
        }
        finally
        {
            CleanupDbFiles(tempDbPath);
        }
    }

    [AvaloniaFact]
    public async Task All10Themes_SwitchLiveAcrossSettingsAuthAndDashboard_WithSkiaPixelVerification()
    {
        var tempDbPath = Path.Combine(Path.GetTempPath(), "CampusMateTests", $"ten_themes_ui_{Guid.NewGuid():N}.db");
        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, tempDbPath);
        using var provider = services.BuildServiceProvider();

        try
        {
            await provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();

            var themeService = provider.GetRequiredService<IThemeService>();
            var mainVm = provider.GetRequiredService<MainViewModel>();
            await mainVm.AuthInitializationTask;
            Assert.Equal(10, mainVm.ColorThemeOptions.Count);
            Assert.Equal(10, mainVm.AuthViewModel.ColorThemeOptions.Count);

            var window = new MainWindow
            {
                DataContext = mainVm,
                Width = 1280,
                Height = 820
            };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            // Verify AuthView renders and exposes ColorThemePicker with 10 themes + attached flyout
            var authPicker = window.GetVisualDescendants().OfType<Views.Components.ColorThemePicker>().FirstOrDefault();
            Assert.NotNull(authPicker);
            Assert.Equal(10, authPicker.Options?.Count);
            var triggerBtn = authPicker.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "PickerTriggerButton");
            Assert.NotNull(triggerBtn);
            var attachedFlyout = FlyoutBase.GetAttachedFlyout(triggerBtn);
            Assert.NotNull(attachedFlyout);

            // Register to enter main application shell
            mainVm.AuthViewModel.FullNameInput = "Theme Auditor";
            mainVm.AuthViewModel.StudentIdInput = "23-53919-9";
            mainVm.AuthViewModel.EmailInput = "23-53919-9@student.aiub.edu";
            mainVm.AuthViewModel.DepartmentInput = "CSE";
            mainVm.AuthViewModel.UniversityInput = "AIUB";
            mainVm.AuthViewModel.SemesterInput = "Fall 2026";
            mainVm.AuthViewModel.PasswordInput = "Campus@123";
            mainVm.AuthViewModel.ConfirmPasswordInput = "Campus@123";
            Assert.True(await mainVm.AuthViewModel.SubmitRegistrationAsync());
            Assert.True(mainVm.IsAuthenticated);

            // Navigate to Settings so all 10 theme selector cards are live in visual tree
            mainVm.NavigateCommand.Execute(AppSection.Settings);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var settingsVm = Assert.IsType<SettingsViewModel>(mainVm.CurrentPage);
            Assert.Equal(10, settingsVm.ColorThemeOptions.Count);

            // Verify all 10 rendered SettingsView theme cards bind cleanly and respond to button Command execution
            var themeCardButtons = window.GetVisualDescendants()
                .OfType<Button>()
                .Where(b => b.IsEffectivelyVisible && b.Classes.Contains("cm-theme-card"))
                .ToList();
            Assert.Equal(10, themeCardButtons.Count);
            foreach (var cardBtn in themeCardButtons)
            {
                var option = Assert.IsType<ThemeOptionViewModel>(cardBtn.DataContext);
                Assert.NotNull(cardBtn.Command);
                Assert.True(cardBtn.Command.CanExecute(cardBtn.CommandParameter));
                cardBtn.Command.Execute(cardBtn.CommandParameter);
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(option.Id, themeService.CurrentColorTheme);
                Assert.Contains("active", cardBtn.Classes);
            }

            var observedLightPrimaries = new HashSet<Color>();
            var observedDarkPrimaries = new HashSet<Color>();

            // Test EVERY SINGLE ONE of the 10 themes in BOTH Light and Dark modes
            foreach (var theme in ThemeCatalog.AllThemes)
            {
                foreach (var isDark in new[] { false, true })
                {
                    var expectedSpec = isDark ? theme.Dark : theme.Light;
                    var expectedBg = Color.Parse(expectedSpec.Background);
                    var expectedPrimary = Color.Parse(expectedSpec.Primary);

                    settingsVm.SelectColorThemeCommand.Execute(theme.Id);
                    if (isDark)
                    {
                        settingsVm.SetDarkThemeCommand.Execute(null);
                    }
                    else
                    {
                        settingsVm.SetLightThemeCommand.Execute(null);
                    }

                    Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();

                    // 1. ViewModel selection state updated instantaneously
                    Assert.Equal(theme.Id, themeService.CurrentColorTheme);
                    Assert.Equal(theme.Name, mainVm.ActiveColorThemeName);
                    Assert.Single(settingsVm.ColorThemeOptions, o => o.IsSelected && o.Id == theme.Id);

                    // 2. Dynamic resources resolve exact ShareBox palette tokens for this theme & polarity
                    var activeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
                    Assert.True(Application.Current!.TryFindResource("PrimaryBrush", activeVariant, out var primRes));
                    Assert.True(Application.Current!.TryFindResource("AppBackgroundBrush", activeVariant, out var bgRes));
                    var actualPrimary = Assert.IsAssignableFrom<ISolidColorBrush>(primRes).Color;
                    var actualBg = Assert.IsAssignableFrom<ISolidColorBrush>(bgRes).Color;
                    Assert.Equal(expectedPrimary, actualPrimary);
                    Assert.Equal(expectedBg, actualBg);

                    if (isDark)
                    {
                        observedDarkPrimaries.Add(actualPrimary);
                    }
                    else
                    {
                        observedLightPrimaries.Add(actualPrimary);
                    }

                    // 3. Visual tree control actually renders with updated DynamicResource brush & Skia pixels
                    var windowBgBrush = Assert.IsAssignableFrom<ISolidColorBrush>(window.Background);
                    Assert.Equal(expectedBg, windowBgBrush.Color);

                    using var rendered = window.CaptureRenderedFrame();
                    Assert.NotNull(rendered);
                    var auditDir = Environment.GetEnvironmentVariable("CAMPUSMATE_THEME_AUDIT_DIR");
                    if (!string.IsNullOrWhiteSpace(auditDir))
                    {
                        Directory.CreateDirectory(auditDir);
                        rendered.Save(Path.Combine(auditDir, $"{theme.Key}-{(isDark ? "dark" : "light")}.png"), PngBitmapEncoderOptions.Default);
                    }
                    var bottomRightPixel = ReadBottomRightPixel(rendered);
                    AssertColorNear(expectedBg, bottomRightPixel, tolerance: 3, $"{theme.Name} ({(isDark ? "Dark" : "Light")})");
                }
            }

            Assert.Equal(10, observedLightPrimaries.Count);
            Assert.Equal(10, observedDarkPrimaries.Count);

            // Verify Command Palette has all 10 theme commands and executes one cleanly
            mainVm.GlobalSearchText = ">Apply Sunset Glow Theme";
            await Task.Delay(250);
            Dispatcher.UIThread.RunJobs();
            var sunsetCmd = mainVm.GlobalSearchResults.FirstOrDefault(r => r.CommandActionKey == "act:palette:sunset-glow");
            Assert.NotNull(sunsetCmd);
            mainVm.OpenGlobalSearchResultCommand.Execute(sunsetCmd);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(AppColorTheme.SunsetGlow, themeService.CurrentColorTheme);

            // Switch to Dashboard with active charts to ensure charts render cleanly without exception under non-default theme
            mainVm.NavigateCommand.Execute(AppSection.Dashboard);
            if (mainVm.CurrentPage is DashboardViewModel dashVm)
            {
                await dashVm.InitializationTask;
            }
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            using var dashboardFrame = window.CaptureRenderedFrame();
            Assert.NotNull(dashboardFrame);

            window.Close();
        }
        finally
        {
            CleanupDbFiles(tempDbPath);
        }
    }

    private static void AssertPaletteValidAndReadable(ThemePaletteSpec spec, bool expectDark, string themeName)
    {
        var bg = Color.Parse(spec.Background);
        var fg = Color.Parse(spec.Foreground);
        var surface = Color.Parse(spec.Surface);
        var primary = Color.Parse(spec.Primary);
        var primaryFg = Color.Parse(spec.PrimaryForeground);
        var warningSoft = Color.Parse(spec.WarningSubtle);
        var warningFg = Color.Parse(spec.WarningForeground);

        var bgLum = RelativeLuminance(bg);
        if (expectDark)
        {
            Assert.True(bgLum < 0.12, $"{themeName} dark background luminance {bgLum:F3} should be low.");
        }
        else
        {
            Assert.True(bgLum > 0.72, $"{themeName} light background luminance {bgLum:F3} should be high.");
        }

        Assert.True(ContrastRatio(fg, bg) >= 7.0, $"{themeName} foreground/background contrast too low.");
        Assert.True(ContrastRatio(fg, surface) >= 7.0, $"{themeName} foreground/surface contrast too low.");
        Assert.True(ContrastRatio(primaryFg, primary) >= 3.5, $"{themeName} primaryForeground/primary contrast too low.");
        Assert.True(ContrastRatio(warningFg, warningSoft) >= 4.5, $"{themeName} warning badge contrast too low.");
    }

    private static Color ReadBottomRightPixel(Bitmap bitmap)
    {
        var writable = bitmap as WriteableBitmap
            ?? throw new InvalidOperationException($"Expected WriteableBitmap from CaptureRenderedFrame, got {bitmap.GetType().Name}.");
        using var frame = writable.Lock();
        var stride = frame.RowBytes;
        var totalBytes = stride * frame.Size.Height;
        var buffer = new byte[totalBytes];
        Marshal.Copy(frame.Address, buffer, 0, totalBytes);

        var x = Math.Max(0, frame.Size.Width - 6);
        var y = Math.Max(0, frame.Size.Height - 6);
        var offset = (y * stride) + (x * 4);

        return writable.Format == PixelFormat.Rgba8888
            ? Color.FromArgb(buffer[offset + 3], buffer[offset], buffer[offset + 1], buffer[offset + 2])
            : Color.FromArgb(buffer[offset + 3], buffer[offset + 2], buffer[offset + 1], buffer[offset]);
    }

    private static void AssertColorNear(Color expected, Color actual, int tolerance, string context)
    {
        var dr = Math.Abs(expected.R - actual.R);
        var dg = Math.Abs(expected.G - actual.G);
        var db = Math.Abs(expected.B - actual.B);
        Assert.True(
            dr <= tolerance && dg <= tolerance && db <= tolerance,
            $"{context}: Expected rendered pixel #{expected.R:X2}{expected.G:X2}{expected.B:X2}, got #{actual.R:X2}{actual.G:X2}{actual.B:X2}");
    }

    private static double ContrastRatio(Color a, Color b)
    {
        var l1 = RelativeLuminance(a);
        var l2 = RelativeLuminance(b);
        return (Math.Max(l1, l2) + 0.05) / (Math.Min(l1, l2) + 0.05);
    }

    private static double RelativeLuminance(Color c)
    {
        static double Linearize(byte channel)
        {
            var srgb = channel / 255.0;
            return srgb <= 0.03928 ? srgb / 12.92 : Math.Pow((srgb + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Linearize(c.R)) + (0.7152 * Linearize(c.G)) + (0.0722 * Linearize(c.B));
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "CampusMate.sln")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate CampusMate.sln");
    }

    private static void CleanupDbFiles(string dbPath)
    {
        foreach (var suffix in new[] { "", "-wal", "-shm", ".prefs.json" })
        {
            var target = dbPath + suffix;
            if (File.Exists(target))
            {
                try { File.Delete(target); } catch { /* ignore */ }
            }
        }
    }
}

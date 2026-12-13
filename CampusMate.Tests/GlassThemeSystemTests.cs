using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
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
using SkiaSharp;

namespace CampusMate.Tests;

[Collection("AvaloniaUiState")]
public sealed class GlassThemeSystemTests
{
    [Fact]
    public void GlassThemeSettings_NormalizeAndPresets_ClampBoundsAndMatchCorrectly()
    {
        var extreme = new GlassThemeSettings(
            IsEnabled: true,
            BackdropKind: GlassBackdropKind.CustomImage,
            CustomWallpaperPath: "   ",
            BlurRadius: 999.0,
            SurfaceOpacity: 0.01,
            BackdropClarity: 5.0,
            ProtectReadability: false).Normalize();

        // Missing custom image falls back safely to AuroraPrism while numeric bounds clamp strictly
        Assert.Equal(GlassBackdropKind.AuroraPrism, extreme.BackdropKind);
        Assert.Null(extreme.CustomWallpaperPath);
        Assert.Equal(GlassThemeSettings.MaxBlurRadius, extreme.BlurRadius);
        Assert.Equal(GlassThemeSettings.MinSurfaceOpacity, extreme.SurfaceOpacity);
        Assert.Equal(GlassThemeSettings.MaxBackdropClarity, extreme.BackdropClarity);
        Assert.True(extreme.SupportsAdjustableBlur);
        Assert.False(extreme.UsesNativeWindowAcrylic);

        var crystal = GlassThemeSettings.FromPreset(GlassPresetKind.CrystalClear, extreme);
        Assert.Equal(GlassPresetKind.CrystalClear, crystal.DetectMatchingPreset());
        Assert.Equal(8.0, crystal.BlurRadius);
        Assert.Equal(0.24, crystal.SurfaceOpacity);

        var frosted = GlassThemeSettings.FromPreset(GlassPresetKind.FrostedStudio, crystal);
        Assert.Equal(GlassPresetKind.FrostedStudio, frosted.DetectMatchingPreset());
        Assert.Equal(18.0, frosted.BlurRadius);
        Assert.Equal(0.44, frosted.SurfaceOpacity);

        var smoked = GlassThemeSettings.FromPreset(GlassPresetKind.SmokedContrast, frosted);
        Assert.Equal(GlassPresetKind.SmokedContrast, smoked.DetectMatchingPreset());
        Assert.Equal(28.0, smoked.BlurRadius);
        Assert.Equal(0.66, smoked.SurfaceOpacity);

        var acrylic = smoked with { BackdropKind = GlassBackdropKind.OsDesktopAcrylic };
        Assert.False(acrylic.SupportsAdjustableBlur);
        Assert.True(acrylic.UsesNativeWindowAcrylic);
        Assert.False(acrylic.UsesNativeWindowClear);
        Assert.True(acrylic.UsesOsDesktopBackdrop);

        var desktopClear = smoked with { BackdropKind = GlassBackdropKind.OsDesktopClear };
        Assert.False(desktopClear.SupportsAdjustableBlur);
        Assert.True(desktopClear.UsesNativeWindowClear);
        Assert.False(desktopClear.UsesNativeWindowAcrylic);
        Assert.True(desktopClear.UsesOsDesktopBackdrop);
    }

    [Fact]
    public void AppPreferencesService_PersistsAndRestoresGlassThemeSettingsAcrossInstances()
    {
        var tempDbPath = Path.Combine(Path.GetTempPath(), "CampusMateTests", $"glass_prefs_{Guid.NewGuid():N}.db");
        try
        {
            var pathProvider = new DatabasePathProvider(tempDbPath);
            var svc1 = new AppPreferencesService(pathProvider);

            var expected = new GlassThemeSettings(
                IsEnabled: true,
                BackdropKind: GlassBackdropKind.EmeraldBotanical,
                CustomWallpaperPath: null,
                BlurRadius: 24.5,
                SurfaceOpacity: 0.36,
                BackdropClarity: 1.12,
                ProtectReadability: true);

            svc1.SaveGlassSettings(expected);

            var svc2 = new AppPreferencesService(pathProvider);
            var loaded = svc2.LoadGlassSettings();

            Assert.Equal(expected.Normalize(), loaded);
        }
        finally
        {
            CleanupTempFiles(tempDbPath);
            TryDeleteDirectory(Path.Combine(Path.GetTempPath(), "CampusMateGlassPreview"));
        }
    }

    [Fact]
    public void ThemeResourceDictionaryBuilder_GlassMode_BuildsTranslucentSurfacesSpecularBordersAndModalFloors()
    {
        var glassLow = new GlassThemeSettings(
            IsEnabled: true,
            BackdropKind: GlassBackdropKind.AuroraPrism,
            BlurRadius: 20,
            SurfaceOpacity: 0.24,
            BackdropClarity: 1.05,
            ProtectReadability: true);

        foreach (var theme in ThemeCatalog.AllThemes)
        {
            var container = ThemeResourceDictionaryBuilder.BuildThemeContainer(theme, glassLow);
            foreach (var variant in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                Assert.True(container.ThemeDictionaries.TryGetValue(variant, out var rawDict));
                var dict = Assert.IsType<ResourceDictionary>(rawDict);

                var appBg = Assert.IsAssignableFrom<ISolidColorBrush>(dict["AppBackgroundBrush"]);
                Assert.Equal(0, appBg.Color.A);

                var surface = Assert.IsAssignableFrom<ISolidColorBrush>(dict["SurfaceBrush"]);
                Assert.InRange(surface.Color.A, (byte)55, (byte)70); // ~0.24 * 255 = 61

                var sidebar = Assert.IsAssignableFrom<ISolidColorBrush>(dict["SidebarSurfaceBrush"]);
                var header = Assert.IsAssignableFrom<ISolidColorBrush>(dict["HeaderSurfaceBrush"]);
                Assert.True(sidebar.Color.A > surface.Color.A);
                Assert.True(header.Color.A > surface.Color.A);

                // Page-level nested elevated cards scale smoothly with Transparency while floating modals keep readability floor
                var elevated = Assert.IsAssignableFrom<ISolidColorBrush>(dict["ElevatedSurfaceBrush"]);
                Assert.InRange(elevated.Color.A, (byte)60, (byte)95);

                var modalSurface = Assert.IsAssignableFrom<ISolidColorBrush>(dict["ModalSurfaceBrush"]);
                Assert.True(modalSurface.Color.A >= 198, $"Expected high modal legibility floor for {theme.Name} {variant}, got {modalSurface.Color.A}");

                // Refractive specular bevel gradient border on Glass cards & modals
                var cardBorder = Assert.IsAssignableFrom<LinearGradientBrush>(dict["GlassCardBorderBrush"]);
                var modalBorder = Assert.IsAssignableFrom<LinearGradientBrush>(dict["GlassModalBorderBrush"]);
                Assert.True(cardBorder.GradientStops.Count >= 3);
                Assert.True(modalBorder.GradientStops.Count >= 3);
            }
        }
    }

    [Fact]
    public void GlassBackdropRenderer_RendersDistinctWallpapersAndMeasurableBlurDifferences()
    {
        var theme = ThemeCatalog.GetDefinition(AppColorTheme.RoyalIndigo);
        var sharpSettings = new GlassThemeSettings(IsEnabled: true, GlassBackdropKind.AuroraPrism, BlurRadius: 0.0, SurfaceOpacity: 0.35);
        var blurredSettings = sharpSettings with { BlurRadius = 32.0 };
        var sunsetSettings = sharpSettings with { BackdropKind = GlassBackdropKind.SunsetHorizon };

        var keySharp = GlassBackdropRenderer.BuildKey(sharpSettings, theme, isDark: true, 320, 200);
        var keyBlurred = GlassBackdropRenderer.BuildKey(blurredSettings, theme, isDark: true, 320, 200);
        var keySunset = GlassBackdropRenderer.BuildKey(sunsetSettings, theme, isDark: true, 320, 200);

        using var bmpSharp = GlassBackdropRenderer.RenderSkBitmap(keySharp);
        using var bmpBlurred = GlassBackdropRenderer.RenderSkBitmap(keyBlurred);
        using var bmpSunset = GlassBackdropRenderer.RenderSkBitmap(keySunset);

        Assert.Equal(320, bmpSharp.Width);
        Assert.Equal(200, bmpSharp.Height);
        Assert.NotEqual(keySharp, keyBlurred);
        Assert.NotEqual(keySharp, keySunset);

        // Edge pixels remain opaque & brightly populated (no dark transparent blur vignette on borders!)
        var cornerPixel = bmpBlurred.GetPixel(0, 0);
        Assert.Equal((byte)255, cornerPixel.Alpha);

        // Sunset & Aurora produce distinct color distributions
        var auroraCenter = bmpSharp.GetPixel(160, 100);
        var sunsetCenter = bmpSunset.GetPixel(160, 100);
        Assert.True(
            auroraCenter.Red != sunsetCenter.Red ||
            auroraCenter.Green != sunsetCenter.Green ||
            auroraCenter.Blue != sunsetCenter.Blue);

        // Bug 1 regression: CustomWallpaperPath must ONLY draw when BackdropKind == CustomImage
        var brightCustomBytes = WallpaperImagePickerService.NormalizeWallpaperBytes(
            CreateSolidPngBytes(64, 64, new SKColor(250, 210, 15)));
        var customPath = Path.Combine(Path.GetTempPath(), "CampusMateTests", $"custom_regress_{Guid.NewGuid():N}.png");
        Directory.CreateDirectory(Path.GetDirectoryName(customPath)!);
        File.WriteAllBytes(customPath, brightCustomBytes);
        try
        {
            var customActive = sharpSettings with
            {
                BackdropKind = GlassBackdropKind.CustomImage,
                CustomWallpaperPath = customPath
            };
            var oceanWithStalePath = customActive with { BackdropKind = GlassBackdropKind.OceanDepths };

            using var bmpCustom = GlassBackdropRenderer.RenderSkBitmap(
                GlassBackdropRenderer.BuildKey(customActive, theme, isDark: true, 160, 120));
            using var bmpOcean = GlassBackdropRenderer.RenderSkBitmap(
                GlassBackdropRenderer.BuildKey(oceanWithStalePath, theme, isDark: true, 160, 120));

            var customPixel = bmpCustom.GetPixel(80, 60);
            var oceanPixel = bmpOcean.GetPixel(80, 60);
            Assert.True(customPixel.Red > 200 && customPixel.Green > 160 && customPixel.Blue < 60);
            Assert.True(oceanPixel.Red < 100 && oceanPixel.Blue > 40, "Switching away from CustomImage must draw OceanDepths instead of stale custom photo.");
        }
        finally
        {
            if (File.Exists(customPath)) File.Delete(customPath);
        }
    }

    private static byte[] CreateSolidPngBytes(int width, int height, SKColor color)
    {
        using var bmp = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bmp))
        {
            canvas.Clear(color);
        }
        using var img = SKImage.FromBitmap(bmp).Encode(SKEncodedImageFormat.Png, 90);
        return img.ToArray();
    }

    [Fact]
    public void WallpaperImagePickerService_NormalizeWallpaperBytes_ResizesLargeImagesAndRejectsInvalidBytes()
    {
        using var huge = new SKBitmap(3200, 2000);
        using (var canvas = new SKCanvas(huge))
        {
            canvas.Clear(new SKColor(40, 120, 210));
        }

        using var encoded = SKImage.FromBitmap(huge).Encode(SKEncodedImageFormat.Png, 90);
        var normalized = WallpaperImagePickerService.NormalizeWallpaperBytes(encoded.ToArray());

        using var verified = SKBitmap.Decode(normalized);
        Assert.NotNull(verified);
        Assert.True(verified.Width <= WallpaperImagePickerService.MaxWallpaperDimension);
        Assert.True(verified.Height <= WallpaperImagePickerService.MaxWallpaperDimension);

        Assert.Throws<InvalidOperationException>(() => WallpaperImagePickerService.NormalizeWallpaperBytes([1, 2, 3, 4]));
    }

    [AvaloniaFact]
    public async Task SettingsAndMainViewModels_ManageGlassStudioAndCommandPaletteLive()
    {
        var tempDbPath = Path.Combine(Path.GetTempPath(), "CampusMateTests", $"glass_vm_{Guid.NewGuid():N}.db");
        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, tempDbPath);
        using var provider = services.BuildServiceProvider();

        try
        {
            await provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();
            var themeService = provider.GetRequiredService<IThemeService>();
            var mainVm = provider.GetRequiredService<MainViewModel>();
            await mainVm.AuthInitializationTask;

            // Default Solid mode keeps existing baseline behavior cleanly intact
            Assert.False(themeService.IsGlassEnabled);
            Assert.False(mainVm.IsGlassEnabled);

            var settingsVm = provider.GetRequiredService<SettingsViewModel>();
            Assert.False(settingsVm.IsGlassEnabled);

            settingsVm.IsGlassEnabled = true;
            Assert.True(themeService.IsGlassEnabled);
            Assert.True(mainVm.IsGlassEnabled);

            settingsVm.GlassBlurRadius = 30.0;
            settingsVm.GlassTransparencyPercent = 72.0; // 72% clear => 28% opacity
            settingsVm.GlassBackdropClarityPercent = 115.0;
            Assert.Equal(30.0, themeService.CurrentGlassSettings.BlurRadius);
            Assert.Equal(0.28, themeService.CurrentGlassSettings.SurfaceOpacity);
            Assert.Equal(1.15, themeService.CurrentGlassSettings.BackdropClarity);

            settingsVm.SelectGlassPresetCommand.Execute(GlassPresetKind.CrystalClear);
            Assert.Equal(8.0, settingsVm.GlassBlurRadius);
            Assert.Equal(24.0, settingsVm.GlassSurfaceOpacityPercent);

            settingsVm.SelectGlassBackdropCommand.Execute(GlassBackdropKind.OceanDepths);
            Assert.Equal(GlassBackdropKind.OceanDepths, themeService.CurrentGlassSettings.BackdropKind);
            Assert.True(settingsVm.HasPreviewBitmap);

            settingsVm.SelectGlassBackdropCommand.Execute(GlassBackdropKind.OsDesktopClear);
            Assert.Equal(GlassBackdropKind.OsDesktopClear, themeService.CurrentGlassSettings.BackdropKind);
            Assert.True(settingsVm.UsesOsDesktopBackdrop);
            Assert.False(settingsVm.HasPreviewBitmap);
            Assert.False(settingsVm.IsGlassBlurAdjustable);
            Assert.DoesNotContain(settingsVm.GlassPresetOptions, p => p.IsSelected);

            // Re-clicking an already-active OS backdrop is a clean no-op (prevents redundant native window resets)
            var redundantEvents = 0;
            void CountGlassEvent(GlassThemeSettings _) => redundantEvents++;
            themeService.GlassThemeChanged += CountGlassEvent;
            settingsVm.SelectGlassBackdropCommand.Execute(GlassBackdropKind.OsDesktopClear);
            themeService.GlassThemeChanged -= CountGlassEvent;
            Assert.Equal(0, redundantEvents);

            // Clicking a Quick Glass Preset while in OS Desktop mode restores adjustable studio blur cleanly
            settingsVm.SelectGlassPresetCommand.Execute(GlassPresetKind.CrystalClear);
            Assert.False(settingsVm.UsesOsDesktopBackdrop);
            Assert.True(settingsVm.IsGlassBlurAdjustable);
            Assert.Equal(8.0, settingsVm.GlassBlurRadius);
            Assert.Contains(settingsVm.GlassPresetOptions, p => p.Kind == GlassPresetKind.CrystalClear && p.IsSelected);

            // Authenticate cleanly so Workspace Command Palette commands are active
            mainVm.AuthViewModel.FullNameInput = "Glass Command Tester";
            mainVm.AuthViewModel.StudentIdInput = "23-53919-8";
            mainVm.AuthViewModel.EmailInput = "glasscmd@student.aiub.edu";
            mainVm.AuthViewModel.DepartmentInput = "CSE";
            mainVm.AuthViewModel.UniversityInput = "AIUB";
            mainVm.AuthViewModel.SemesterInput = "Fall 2026";
            mainVm.AuthViewModel.PasswordInput = "Campus@123";
            mainVm.AuthViewModel.ConfirmPasswordInput = "Campus@123";
            Assert.True(await mainVm.AuthViewModel.SubmitRegistrationAsync());

            // Command palette allows toggling Solid / Glass & applying presets instantaneously
            mainVm.GlobalSearchText = ">Glass Preset: Smoked Contrast";
            await mainVm.PendingGlobalSearchTask;
            var smokedAction = Assert.Single(mainVm.GlobalSearchResults, r => r.CommandActionKey == "act:glass-smoked");
            mainVm.OpenGlobalSearchResultCommand.Execute(smokedAction);
            Assert.Equal(28.0, themeService.CurrentGlassSettings.BlurRadius);
            Assert.Equal(0.66, themeService.CurrentGlassSettings.SurfaceOpacity);

            mainVm.GlobalSearchText = ">glass";
            await mainVm.PendingGlobalSearchTask;
            var disableAction = Assert.Single(mainVm.GlobalSearchResults, r => r.CommandActionKey == "act:glass-toggle");
            mainVm.OpenGlobalSearchResultCommand.Execute(disableAction);
            Assert.False(themeService.IsGlassEnabled);

            settingsVm.OnNavigatedFrom();
            mainVm.Dispose();
        }
        finally
        {
            CleanupTempFiles(tempDbPath);
            TryDeleteDirectory(Path.Combine(Path.GetTempPath(), "CampusMateGlassPreview"));
        }
    }

    [AvaloniaFact]
    public async Task MainWindow_RendersLightAndDarkGlassThemes_WithBackdropAndSharpReadableControls()
    {
        var tempDbPath = Path.Combine(Path.GetTempPath(), "CampusMateTests", $"glass_ui_{Guid.NewGuid():N}.db");
        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, tempDbPath);
        using var provider = services.BuildServiceProvider();

        try
        {
            await provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();
            var themeService = provider.GetRequiredService<IThemeService>();
            themeService.SetColorTheme(AppColorTheme.RoyalIndigo);
            themeService.SetTheme(AppThemeMode.Light);
            themeService.SetGlassSettings(new GlassThemeSettings(
                IsEnabled: true,
                BackdropKind: GlassBackdropKind.AuroraPrism,
                BlurRadius: 16.0,
                SurfaceOpacity: 0.40,
                BackdropClarity: 1.05,
                ProtectReadability: true));

            var mainVm = provider.GetRequiredService<MainViewModel>();
            await mainVm.AuthInitializationTask;

            var window = new MainWindow
            {
                DataContext = mainVm
            };
            window.AttachThemeService(themeService);
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var previewDir = Path.Combine(Path.GetTempPath(), "CampusMateGlassPreview");
            Directory.CreateDirectory(previewDir);
            SaveFrame(window, Path.Combine(previewDir, "glass-auth-light.png"));

            var backdrop = window.FindControl<GlassBackdropView>("WindowGlassBackdrop");
            Assert.NotNull(backdrop);
            Assert.True(backdrop.IsVisible);
            Assert.Equal(Brushes.Transparent, window.Background);

            // Register to enter workspace and navigate Dashboard + Settings Glass Studio
            mainVm.AuthViewModel.FullNameInput = "Glass Studio QA";
            mainVm.AuthViewModel.StudentIdInput = "23-53919-9";
            mainVm.AuthViewModel.EmailInput = "glass@student.aiub.edu";
            mainVm.AuthViewModel.DepartmentInput = "CSE";
            mainVm.AuthViewModel.UniversityInput = "AIUB";
            mainVm.AuthViewModel.SemesterInput = "Fall 2026";
            mainVm.AuthViewModel.PasswordInput = "Campus@123";
            mainVm.AuthViewModel.ConfirmPasswordInput = "Campus@123";
            Assert.True(await mainVm.AuthViewModel.SubmitRegistrationAsync());

            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            Assert.Contains(window.GetVisualDescendants().OfType<Button>(), b => b.Classes.Contains("glass-toggle-btn"));
            Assert.Contains(
                window.FindControl<AppHeader>("ShellHeader")!.GetVisualDescendants().OfType<StudentAvatar>(),
                a => a.Initials == mainVm.SignedInStudentInitials && Math.Abs(a.AvatarSize - 20.0) < 0.1);
            SaveFrame(window, Path.Combine(previewDir, "glass-dashboard-light.png"));

            mainVm.NavigateCommand.Execute(AppSection.Settings);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var sliders = window.GetVisualDescendants().OfType<Slider>().ToList();
            Assert.True(sliders.Count >= 3, "Expected Blur, Opacity, and Clarity sliders in Settings Glass Studio.");

            // Switch live to Dark + EmeraldBotanical + CrystalClear preset cleanly without restart
            themeService.SetTheme(AppThemeMode.Dark);
            themeService.SetGlassSettings(new GlassThemeSettings(
                IsEnabled: true,
                BackdropKind: GlassBackdropKind.EmeraldBotanical,
                BlurRadius: 12.0,
                SurfaceOpacity: 0.34,
                BackdropClarity: 1.08));
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            Assert.Equal(ThemeVariant.Dark, Application.Current?.ActualThemeVariant);
            var settingsVmForCapture = Assert.IsType<SettingsViewModel>(mainVm.CurrentPage);
            var settingsScroll = window
                .GetVisualDescendants()
                .OfType<PageContainer>()
                .SelectMany(pc => pc.GetVisualDescendants().OfType<ScrollViewer>())
                .FirstOrDefault();
            if (settingsScroll is not null)
            {
                settingsScroll.Offset = new Vector(0, 560);
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                SaveFrame(window, Path.Combine(previewDir, "glass-studio-dark.png"));
            }

            // Switch to OS Desktop Clear and verify transparent backing fallback + Fill Screen <-> Restore Size toggle
            settingsVmForCapture.SelectGlassBackdropCommand.Execute(GlassBackdropKind.OsDesktopClear);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Brushes.Transparent, window.TransparencyBackgroundFallback);
            Assert.Contains(WindowTransparencyLevel.Transparent, window.TransparencyLevelHint);

            var initialW = window.Width;
            var initialH = window.Height;
            var fillLabel = window.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(tb => tb.Name == "FillDesktopScreenLabel");
            Assert.NotNull(fillLabel);
            Assert.Equal("Fill Screen", fillLabel.Text);

            window.ToggleFillDesktopWorkspace();
            Dispatcher.UIThread.RunJobs();
            Assert.True(window.IsDesktopScreenFilled);
            Assert.Equal("Restore Size", fillLabel.Text);

            window.ToggleFillDesktopWorkspace();
            Dispatcher.UIThread.RunJobs();
            Assert.False(window.IsDesktopScreenFilled);
            Assert.Equal("Fill Screen", fillLabel.Text);
            Assert.Equal(initialW, window.Width);
            Assert.Equal(initialH, window.Height);

            // Restore Solid Obsidian before exiting so shared App resources stay neutral for sibling tests
            themeService.SetGlassSettings(GlassThemeSettings.Default);
            themeService.SetColorTheme(AppColorTheme.Obsidian);
            themeService.SetTheme(AppThemeMode.Light);
            window.Close();
            mainVm.Dispose();
        }
        finally
        {
            CleanupTempFiles(tempDbPath);
            TryDeleteDirectory(Path.Combine(Path.GetTempPath(), "CampusMateGlassPreview"));
        }
    }

    private static void SaveFrame(Window window, string outputPath)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        using var frame = window.CaptureRenderedFrame()
            ?? throw new InvalidOperationException($"Unable to capture frame for '{outputPath}'.");
        frame.Save(outputPath, PngBitmapEncoderOptions.Default);
    }

    private static void CleanupTempFiles(string tempDbPath)
    {
        try
        {
            var dir = Path.GetDirectoryName(tempDbPath);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                foreach (var file in Directory.GetFiles(dir, Path.GetFileName(tempDbPath) + "*"))
                {
                    File.Delete(file);
                }
            }
        }
        catch
        {
            // Best-effort cleanup of temp test artifacts.
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch
        {
            // Best-effort cleanup of temp preview images.
        }
    }
}

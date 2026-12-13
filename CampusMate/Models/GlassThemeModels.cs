using System;
using System.Collections.Generic;
using Avalonia.Media;

namespace CampusMate.Models;

/// <summary>
/// Backdrop visual source rendered behind translucent Glassmorphism surfaces.
/// </summary>
public enum GlassBackdropKind
{
    AuroraPrism,
    EmeraldBotanical,
    SunsetHorizon,
    OceanDepths,
    MinimalistSilk,
    CustomImage,
    OsDesktopClear,
    OsDesktopAcrylic
}

/// <summary>
/// Curated one-click Glassmorphism calibration presets.
/// </summary>
public enum GlassPresetKind
{
    Custom,
    CrystalClear,
    FrostedStudio,
    SmokedContrast
}

/// <summary>
/// Immutable, clamped configuration governing CampusMate's live Glassmorphism surface engine.
/// </summary>
public sealed record GlassThemeSettings(
    bool IsEnabled = false,
    GlassBackdropKind BackdropKind = GlassBackdropKind.AuroraPrism,
    string? CustomWallpaperPath = null,
    double BlurRadius = GlassThemeSettings.DefaultBlurRadius,
    double SurfaceOpacity = GlassThemeSettings.DefaultSurfaceOpacity,
    double BackdropClarity = GlassThemeSettings.DefaultBackdropClarity,
    bool ProtectReadability = true)
{
    public const double MinBlurRadius = 0.0;
    public const double MaxBlurRadius = 40.0;
    public const double DefaultBlurRadius = 18.0;

    public const double MinSurfaceOpacity = 0.15;
    public const double MaxSurfaceOpacity = 0.88;
    public const double DefaultSurfaceOpacity = 0.44;

    public const double MinBackdropClarity = 0.50;
    public const double MaxBackdropClarity = 1.30;
    public const double DefaultBackdropClarity = 1.00;

    public static GlassThemeSettings Default { get; } = new();

    public GlassThemeSettings Normalize()
    {
        var normalizedBackdrop = Enum.IsDefined(BackdropKind)
            ? BackdropKind
            : GlassBackdropKind.AuroraPrism;

        var normalizedPath = string.IsNullOrWhiteSpace(CustomWallpaperPath)
            ? null
            : CustomWallpaperPath.Trim();

        if (normalizedBackdrop == GlassBackdropKind.CustomImage && string.IsNullOrWhiteSpace(normalizedPath))
        {
            normalizedBackdrop = GlassBackdropKind.AuroraPrism;
        }

        return new GlassThemeSettings(
            IsEnabled: IsEnabled,
            BackdropKind: normalizedBackdrop,
            CustomWallpaperPath: normalizedPath,
            BlurRadius: double.IsFinite(BlurRadius)
                ? Math.Round(Math.Clamp(BlurRadius, MinBlurRadius, MaxBlurRadius), 1)
                : DefaultBlurRadius,
            SurfaceOpacity: double.IsFinite(SurfaceOpacity)
                ? Math.Round(Math.Clamp(SurfaceOpacity, MinSurfaceOpacity, MaxSurfaceOpacity), 3)
                : DefaultSurfaceOpacity,
            BackdropClarity: double.IsFinite(BackdropClarity)
                ? Math.Round(Math.Clamp(BackdropClarity, MinBackdropClarity, MaxBackdropClarity), 2)
                : DefaultBackdropClarity,
            ProtectReadability: ProtectReadability);
    }

    public bool UsesOsDesktopBackdrop =>
        IsEnabled && (BackdropKind == GlassBackdropKind.OsDesktopClear || BackdropKind == GlassBackdropKind.OsDesktopAcrylic);

    public bool SupportsAdjustableBlur =>
        IsEnabled && !UsesOsDesktopBackdrop;

    public bool UsesNativeWindowAcrylic =>
        IsEnabled && BackdropKind == GlassBackdropKind.OsDesktopAcrylic;

    public bool UsesNativeWindowClear =>
        IsEnabled && BackdropKind == GlassBackdropKind.OsDesktopClear;

    public GlassPresetKind DetectMatchingPreset()
    {
        if (UsesOsDesktopBackdrop)
        {
            return GlassPresetKind.Custom;
        }

        if (Math.Abs(BlurRadius - 8.0) <= 1.0 &&
            Math.Abs(SurfaceOpacity - 0.24) <= 0.025 &&
            Math.Abs(BackdropClarity - 1.08) <= 0.03)
        {
            return GlassPresetKind.CrystalClear;
        }

        if (Math.Abs(BlurRadius - 18.0) <= 1.0 &&
            Math.Abs(SurfaceOpacity - 0.44) <= 0.025 &&
            Math.Abs(BackdropClarity - 1.00) <= 0.03)
        {
            return GlassPresetKind.FrostedStudio;
        }

        if (Math.Abs(BlurRadius - 28.0) <= 1.0 &&
            Math.Abs(SurfaceOpacity - 0.66) <= 0.025 &&
            Math.Abs(BackdropClarity - 0.88) <= 0.03)
        {
            return GlassPresetKind.SmokedContrast;
        }

        return GlassPresetKind.Custom;
    }

    public static GlassThemeSettings FromPreset(
        GlassPresetKind preset,
        GlassThemeSettings? current = null)
    {
        var baseSettings = (current ?? Default).Normalize();
        var effectiveBackdrop = baseSettings.UsesOsDesktopBackdrop
            ? (!string.IsNullOrWhiteSpace(baseSettings.CustomWallpaperPath) && System.IO.File.Exists(baseSettings.CustomWallpaperPath)
                ? GlassBackdropKind.CustomImage
                : GlassBackdropKind.AuroraPrism)
            : baseSettings.BackdropKind;

        return preset switch
        {
            GlassPresetKind.CrystalClear => (baseSettings with
            {
                IsEnabled = true,
                BackdropKind = effectiveBackdrop,
                BlurRadius = 8.0,
                SurfaceOpacity = 0.24,
                BackdropClarity = 1.08
            }).Normalize(),
            GlassPresetKind.FrostedStudio => (baseSettings with
            {
                IsEnabled = true,
                BackdropKind = effectiveBackdrop,
                BlurRadius = 18.0,
                SurfaceOpacity = 0.44,
                BackdropClarity = 1.00
            }).Normalize(),
            GlassPresetKind.SmokedContrast => (baseSettings with
            {
                IsEnabled = true,
                BackdropKind = effectiveBackdrop,
                BlurRadius = 28.0,
                SurfaceOpacity = 0.66,
                BackdropClarity = 0.88
            }).Normalize(),
            _ => baseSettings with { IsEnabled = true }
        };
    }
}

/// <summary>
/// Metadata describing a selectable Glass backdrop scene for the Settings Studio picker.
/// </summary>
public sealed record GlassBackdropDefinition(
    GlassBackdropKind Kind,
    string Name,
    string Subtitle,
    string LightGradientStart,
    string LightGradientEnd,
    string DarkGradientStart,
    string DarkGradientEnd,
    string AccentStop)
{
    public static IReadOnlyList<GlassBackdropDefinition> All { get; } =
    [
        new(
            GlassBackdropKind.AuroraPrism,
            "Aurora Prism",
            "Luminous indigo, cyan & violet light waves",
            "#DCE7FF", "#E4F8F2",
            "#0D142E", "#12263F",
            "#6366F1"),
        new(
            GlassBackdropKind.EmeraldBotanical,
            "Emerald Botanical",
            "Fresh jade, mint & deep forest light glass",
            "#D8F6EA", "#E6F4FE",
            "#071E1B", "#0E2E2B",
            "#10B981"),
        new(
            GlassBackdropKind.SunsetHorizon,
            "Sunset Horizon",
            "Warm amber, rose & twilight coral glow",
            "#FCE5DA", "#FDEBF7",
            "#24111D", "#331926",
            "#F97316"),
        new(
            GlassBackdropKind.OceanDepths,
            "Ocean Depths",
            "Refracted sapphire & crystal seafoam waves",
            "#D8EEFF", "#EAF2FF",
            "#09192F", "#102C49",
            "#0EA5E9"),
        new(
            GlassBackdropKind.MinimalistSilk,
            "Minimalist Silk",
            "Editorial silver-slate studio mist",
            "#EAEEF5", "#F5F7FB",
            "#141720", "#1E2330",
            "#94A3B8"),
        new(
            GlassBackdropKind.CustomImage,
            "Custom Photo",
            "Your own high-res wallpaper behind the glass",
            "#E2E8F0", "#F8FAFC",
            "#18181B", "#27272A",
            "#8B5CF6"),
        new(
            GlassBackdropKind.OsDesktopClear,
            "OS Desktop Clear",
            "True see-through macOS / Windows desktop glass",
            "#DBEAFE", "#F8FAFC",
            "#0F172A", "#1E293B",
            "#06B6D4"),
        new(
            GlassBackdropKind.OsDesktopAcrylic,
            "OS Desktop Frost",
            "Native OS blurred window vibrancy (Acrylic / HUD)",
            "#DCE3EE", "#F1F5F9",
            "#111827", "#1F2937",
            "#38BDF8")
    ];

    public static GlassBackdropDefinition Get(GlassBackdropKind kind)
    {
        foreach (var item in All)
        {
            if (item.Kind == kind)
            {
                return item;
            }
        }

        return All[0];
    }

    public IBrush BuildPreviewBrush(bool isDark)
    {
        var start = Color.Parse(isDark ? DarkGradientStart : LightGradientStart);
        var end = Color.Parse(isDark ? DarkGradientEnd : LightGradientEnd);
        var accent = Color.Parse(AccentStop);
        var blendedMid = Color.FromArgb(
            0xFF,
            (byte)Math.Round(start.R * 0.55 + accent.R * 0.45),
            (byte)Math.Round(start.G * 0.55 + accent.G * 0.45),
            (byte)Math.Round(start.B * 0.55 + accent.B * 0.45));

        return new LinearGradientBrush
        {
            StartPoint = new Avalonia.RelativePoint(0, 0, Avalonia.RelativeUnit.Relative),
            EndPoint = new Avalonia.RelativePoint(1, 1, Avalonia.RelativeUnit.Relative),
            GradientStops =
            [
                new GradientStop(start, 0.0),
                new GradientStop(blendedMid, 0.55),
                new GradientStop(end, 1.0)
            ]
        };
    }
}

/// <summary>
/// Metadata describing a curated Glass preset button.
/// </summary>
public sealed record GlassPresetDefinition(
    GlassPresetKind Kind,
    string Name,
    string Summary)
{
    public static IReadOnlyList<GlassPresetDefinition> All { get; } =
    [
        new(GlassPresetKind.CrystalClear, "Crystal Clear", "8px blur · 76% clear"),
        new(GlassPresetKind.FrostedStudio, "Frosted Studio", "18px blur · 56% clear"),
        new(GlassPresetKind.SmokedContrast, "Smoked Contrast", "28px blur · 34% clear")
    ];
}

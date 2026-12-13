using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CampusMate.Models;
using SkiaSharp;

namespace CampusMate.Infrastructure;

/// <summary>
/// High-speed SkiaSharp atmospheric backdrop &amp; Gaussian pre-blur engine for CampusMate's Glassmorphism theme.
/// Generates vibrant mesh studio scenes or custom wallpaper textures with edge-clamped blur and clarity control
/// so scrolling and UI interactions stay locked at 60 FPS with zero per-frame blur overhead.
/// </summary>
public static class GlassBackdropRenderer
{
    public readonly record struct RenderKey(
        GlassBackdropKind BackdropKind,
        string? CustomWallpaperPath,
        long CustomFileWriteTicks,
        bool IsDark,
        string PrimaryHex,
        string BrandSecondaryHex,
        double BlurRadius,
        double Clarity,
        int PixelWidth,
        int PixelHeight);

    public static RenderKey BuildKey(
        GlassThemeSettings settings,
        ThemeDefinition theme,
        bool isDark,
        int targetWidth,
        int targetHeight)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(theme);

        var normalized = settings.Normalize();
        var spec = isDark ? theme.Dark : theme.Light;
        var width = Math.Clamp(targetWidth, 240, 2560);
        var height = Math.Clamp(targetHeight, 160, 1440);

        long fileTicks = 0;
        if (normalized.BackdropKind == GlassBackdropKind.CustomImage &&
            !string.IsNullOrWhiteSpace(normalized.CustomWallpaperPath) &&
            File.Exists(normalized.CustomWallpaperPath))
        {
            try
            {
                fileTicks = File.GetLastWriteTimeUtc(normalized.CustomWallpaperPath).Ticks;
            }
            catch
            {
                fileTicks = 0;
            }
        }

        return new RenderKey(
            BackdropKind: normalized.BackdropKind,
            CustomWallpaperPath: normalized.CustomWallpaperPath,
            CustomFileWriteTicks: fileTicks,
            IsDark: isDark,
            PrimaryHex: spec.Primary,
            BrandSecondaryHex: spec.BrandSecondary,
            BlurRadius: normalized.BlurRadius,
            Clarity: normalized.BackdropClarity,
            PixelWidth: width,
            PixelHeight: height);
    }

    /// <summary>
    /// Renders the calibrated backdrop bitmap directly for Avalonia presentation.
    /// </summary>
    public static WriteableBitmap RenderWriteableBitmap(RenderKey key)
    {
        using var bitmap = RenderSkBitmap(key);
        var info = bitmap.Info;
        var writable = new WriteableBitmap(
            new PixelSize(info.Width, info.Height),
            new Vector(96, 96),
            PixelFormat.Bgra8888,
            AlphaFormat.Premul);

        using var frameBuffer = writable.Lock();
        var srcPixels = bitmap.GetPixels();
        var totalBytes = info.Width * info.Height * 4;
        var temp = new byte[totalBytes];
        Marshal.Copy(srcPixels, temp, 0, totalBytes);
        Marshal.Copy(temp, 0, frameBuffer.Address, totalBytes);
        return writable;
    }

    /// <summary>
    /// Renders the calibrated Skia bitmap (BGRA8888 Premul) with crisp atmospheric gradients,
    /// custom image cover-fit, clarity tuning, and edge-clamped blur filtering.
    /// </summary>
    public static SKBitmap RenderSkBitmap(RenderKey key)
    {
        var width = Math.Clamp(key.PixelWidth, 64, 2560);
        var height = Math.Clamp(key.PixelHeight, 64, 1440);
        var info = new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);

        using var baseSurface = SKSurface.Create(info)
            ?? throw new InvalidOperationException("Unable to allocate Skia backdrop surface.");
        var baseCanvas = baseSurface.Canvas;

        var useCustom = key.BackdropKind == GlassBackdropKind.CustomImage &&
            TryDrawCustomWallpaper(baseCanvas, width, height, key.CustomWallpaperPath);
        if (!useCustom)
        {
            DrawStudioScene(baseCanvas, width, height, key);
        }

        // Apply optional Blur + Clarity cleanly onto the final bitmap.
        // Overscan + clamp prevents dark vignette edges at high blur radius.
        var outputBitmap = new SKBitmap(info);
        using var outputCanvas = new SKCanvas(outputBitmap);
        using var snapshot = baseSurface.Snapshot();
        using var paint = new SKPaint
        {
            IsAntialias = true
        };

        var sigma = (float)Math.Clamp(key.BlurRadius * 0.65, 0.0, 28.0);
        if (sigma > 0.05f)
        {
            paint.ImageFilter = SKImageFilter.CreateBlur(sigma, sigma, SKShaderTileMode.Clamp);
        }

        if (Math.Abs(key.Clarity - 1.0) > 0.01)
        {
            paint.ColorFilter = CreateClarityColorFilter((float)key.Clarity, key.IsDark);
        }

        outputCanvas.DrawImage(snapshot, new SKRect(0, 0, width, height), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear), paint);
        outputCanvas.Flush();
        return outputBitmap;
    }

    private static bool TryDrawCustomWallpaper(
        SKCanvas canvas,
        int width,
        int height,
        string? wallpaperPath)
    {
        if (string.IsNullOrWhiteSpace(wallpaperPath) || !File.Exists(wallpaperPath))
        {
            return false;
        }

        try
        {
            using var decoded = SKBitmap.Decode(wallpaperPath);
            if (decoded is null || decoded.Width <= 0 || decoded.Height <= 0)
            {
                return false;
            }

            // Cover-fit crop so aspect ratio is always preserved without distortion or black bars.
            var scale = Math.Max((float)width / decoded.Width, (float)height / decoded.Height);
            var drawnWidth = decoded.Width * scale;
            var drawnHeight = decoded.Height * scale;
            var offsetX = (width - drawnWidth) * 0.5f;
            var offsetY = (height - drawnHeight) * 0.5f;

            using var image = SKImage.FromBitmap(decoded);
            using var paint = new SKPaint
            {
                IsAntialias = true
            };
            canvas.DrawImage(
                image,
                new SKRect(0, 0, decoded.Width, decoded.Height),
                new SKRect(offsetX, offsetY, offsetX + drawnWidth, offsetY + drawnHeight),
                new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear),
                paint);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void DrawStudioScene(SKCanvas canvas, int width, int height, RenderKey key)
    {
        var palette = ResolveSceneColors(key);
        canvas.Clear(palette.BaseStart);

        // 1. Rich multi-stop diagonal studio base gradient
        using (var bgPaint = new SKPaint { IsAntialias = true })
        {
            bgPaint.Shader = SKShader.CreateLinearGradient(
                new SKPoint(0, 0),
                new SKPoint(width, height),
                [palette.BaseStart, palette.BaseMid, palette.BaseEnd],
                [0f, 0.52f, 1f],
                SKShaderTileMode.Clamp);
            canvas.DrawRect(0, 0, width, height, bgPaint);
        }

        // 2. Sculpted luminous depth orbs that refract cleanly behind frosted cards
        var maxDim = Math.Max(width, height);
        DrawGlowOrb(canvas, width * 0.16f, height * 0.18f, maxDim * 0.44f, palette.GlowA, key.IsDark ? 0.55f : 0.62f);
        DrawGlowOrb(canvas, width * 0.84f, height * 0.22f, maxDim * 0.40f, palette.GlowB, key.IsDark ? 0.50f : 0.58f);
        DrawGlowOrb(canvas, width * 0.54f, height * 0.86f, maxDim * 0.48f, palette.GlowC, key.IsDark ? 0.46f : 0.52f);
        DrawGlowOrb(canvas, width * 0.12f, height * 0.78f, maxDim * 0.30f, palette.GlowD, key.IsDark ? 0.36f : 0.42f);

        // 3. Crisp architectural ribbon curves for clear visual recognition even at lower blur
        using var ribbonPaint = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Fill
        };
        using var ribbonPath = new SKPath();
        ribbonPath.MoveTo(0, height * 0.58f);
        ribbonPath.CubicTo(
            width * 0.28f, height * 0.32f,
            width * 0.68f, height * 0.76f,
            width, height * 0.44f);
        ribbonPath.LineTo(width, height);
        ribbonPath.LineTo(0, height);
        ribbonPath.Close();

        ribbonPaint.Shader = SKShader.CreateLinearGradient(
            new SKPoint(0, height * 0.35f),
            new SKPoint(width, height),
            [
                palette.GlowB.WithAlpha((byte)(key.IsDark ? 48 : 54)),
                palette.GlowA.WithAlpha((byte)(key.IsDark ? 24 : 32)),
                SKColors.Transparent
            ],
            [0f, 0.55f, 1f],
            SKShaderTileMode.Clamp);
        canvas.DrawPath(ribbonPath, ribbonPaint);

        // 4. Secondary delicate geometric arc ring so low-blur Crystal Clear looks art-directed
        using var ringPaint = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = Math.Max(1.5f, width * 0.0022f),
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(width * 0.2f, height * 0.1f),
                new SKPoint(width * 0.85f, height * 0.9f),
                [
                    palette.Highlight.WithAlpha((byte)(key.IsDark ? 72 : 135)),
                    palette.GlowC.WithAlpha((byte)(key.IsDark ? 36 : 85)),
                    SKColors.Transparent
                ],
                [0f, 0.5f, 1f],
                SKShaderTileMode.Clamp)
        };
        canvas.DrawCircle(width * 0.72f, height * 0.36f, maxDim * 0.26f, ringPaint);
        canvas.DrawCircle(width * 0.30f, height * 0.72f, maxDim * 0.19f, ringPaint);
    }

    private static void DrawGlowOrb(
        SKCanvas canvas,
        float cx,
        float cy,
        float radius,
        SKColor color,
        float intensity)
    {
        var peakAlpha = (byte)Math.Clamp(Math.Round(255f * intensity), 0, 255);
        var midAlpha = (byte)Math.Clamp(Math.Round(255f * intensity * 0.42f), 0, 255);

        using var paint = new SKPaint
        {
            IsAntialias = true,
            Shader = SKShader.CreateRadialGradient(
                new SKPoint(cx, cy),
                Math.Max(16f, radius),
                [color.WithAlpha(peakAlpha), color.WithAlpha(midAlpha), color.WithAlpha(0)],
                [0f, 0.50f, 1f],
                SKShaderTileMode.Clamp)
        };

        canvas.DrawCircle(cx, cy, radius, paint);
    }

    private static SKColorFilter CreateClarityColorFilter(float clarity, bool isDark)
    {
        // Balanced clarity curve: preserves vivid colors across 50%-130% without crushing darks into muddy brown.
        var clamped = Math.Clamp(clarity, 0.50f, 1.30f);
        var gain = 0.72f + (clamped - 0.50f) * 0.65f;
        var offset = isDark
            ? (clamped - 1.0f) * 0.04f
            : (clamped - 1.0f) * 0.06f;

        var matrix = new[]
        {
            gain, 0,    0,    0, offset,
            0,    gain, 0,    0, offset,
            0,    0,    gain, 0, offset,
            0,    0,    0,    1, 0
        };
        return SKColorFilter.CreateColorMatrix(matrix);
    }

    private static ScenePalette ResolveSceneColors(RenderKey key)
    {
        var primary = ParseSkColor(key.PrimaryHex, SKColor.Parse("#4F46E5"));
        var brandSecondary = ParseSkColor(key.BrandSecondaryHex, SKColor.Parse("#0EA5E9"));

        return (key.BackdropKind, key.IsDark) switch
        {
            (GlassBackdropKind.AuroraPrism, false) => new(
                SKColor.Parse("#DCE8FF"), SKColor.Parse("#EAF2FF"), SKColor.Parse("#DDF9F1"),
                SKColor.Parse("#6366F1"), SKColor.Parse("#06B6D4"), SKColor.Parse("#8B5CF6"),
                SKColor.Parse("#10B981"), SKColor.Parse("#FFFFFF")),
            (GlassBackdropKind.AuroraPrism, true) => new(
                SKColor.Parse("#0A1024"), SKColor.Parse("#0F1A38"), SKColor.Parse("#0B253A"),
                SKColor.Parse("#4F46E5"), SKColor.Parse("#0EA5E9"), SKColor.Parse("#7C3AED"),
                SKColor.Parse("#10B981"), SKColor.Parse("#A5B4FC")),

            (GlassBackdropKind.EmeraldBotanical, false) => new(
                SKColor.Parse("#D6F7EA"), SKColor.Parse("#E8FCF5"), SKColor.Parse("#DCF2FE"),
                SKColor.Parse("#10B981"), SKColor.Parse("#06B6D4"), SKColor.Parse("#34D399"),
                SKColor.Parse("#0EA5E9"), SKColor.Parse("#FFFFFF")),
            (GlassBackdropKind.EmeraldBotanical, true) => new(
                SKColor.Parse("#061715"), SKColor.Parse("#0A2622"), SKColor.Parse("#0B2533"),
                SKColor.Parse("#059669"), SKColor.Parse("#0891B2"), SKColor.Parse("#10B981"),
                SKColor.Parse("#38BDF8"), SKColor.Parse("#6EE7B7")),

            (GlassBackdropKind.SunsetHorizon, false) => new(
                SKColor.Parse("#FDE5DA"), SKColor.Parse("#FFF0E8"), SKColor.Parse("#FBE3F4"),
                SKColor.Parse("#F97316"), SKColor.Parse("#EC4899"), SKColor.Parse("#F59E0B"),
                SKColor.Parse("#A855F7"), SKColor.Parse("#FFFFFF")),
            (GlassBackdropKind.SunsetHorizon, true) => new(
                SKColor.Parse("#1A0D18"), SKColor.Parse("#291322"), SKColor.Parse("#24152D"),
                SKColor.Parse("#EA580C"), SKColor.Parse("#DB2777"), SKColor.Parse("#D97706"),
                SKColor.Parse("#9333EA"), SKColor.Parse("#FDBA74")),

            (GlassBackdropKind.OceanDepths, false) => new(
                SKColor.Parse("#D7EDFF"), SKColor.Parse("#EAF6FF"), SKColor.Parse("#E2E8FF"),
                SKColor.Parse("#0284C7"), SKColor.Parse("#38BDF8"), SKColor.Parse("#3B82F6"),
                SKColor.Parse("#14B8A6"), SKColor.Parse("#FFFFFF")),
            (GlassBackdropKind.OceanDepths, true) => new(
                SKColor.Parse("#071326"), SKColor.Parse("#0B1F3A"), SKColor.Parse("#09293D"),
                SKColor.Parse("#0284C7"), SKColor.Parse("#06B6D4"), SKColor.Parse("#2563EB"),
                SKColor.Parse("#14B8A6"), SKColor.Parse("#7DD3FC")),

            (GlassBackdropKind.MinimalistSilk, false) => new(
                SKColor.Parse("#E7ECF4"), SKColor.Parse("#F2F5FA"), SKColor.Parse("#E2E8F0"),
                Blend(primary, SKColor.Parse("#CBD5E1"), 0.55f),
                Blend(brandSecondary, SKColor.Parse("#E2E8F0"), 0.60f),
                SKColor.Parse("#94A3B8"),
                SKColor.Parse("#CBD5E1"),
                SKColor.Parse("#FFFFFF")),
            (GlassBackdropKind.MinimalistSilk, true) => new(
                SKColor.Parse("#10131A"), SKColor.Parse("#171C26"), SKColor.Parse("#1B212E"),
                Blend(primary, SKColor.Parse("#334155"), 0.55f),
                Blend(brandSecondary, SKColor.Parse("#1E293B"), 0.60f),
                SKColor.Parse("#475569"),
                SKColor.Parse("#334155"),
                SKColor.Parse("#CBD5E1")),

            (_, false) => new(
                Blend(primary, SKColors.White, 0.80f),
                Blend(brandSecondary, SKColors.White, 0.85f),
                SKColor.Parse("#EEF4FF"),
                primary,
                brandSecondary,
                Blend(primary, SKColor.Parse("#38BDF8"), 0.5f),
                Blend(brandSecondary, SKColor.Parse("#10B981"), 0.45f),
                SKColors.White),
            (_, true) => new(
                Blend(primary, SKColor.Parse("#070B14"), 0.86f),
                Blend(brandSecondary, SKColor.Parse("#0B1120"), 0.84f),
                SKColor.Parse("#0F172A"),
                primary,
                brandSecondary,
                Blend(primary, SKColor.Parse("#38BDF8"), 0.5f),
                Blend(brandSecondary, SKColor.Parse("#10B981"), 0.45f),
                SKColor.Parse("#E2E8F0"))
        };
    }

    private static SKColor ParseSkColor(string hex, SKColor fallback)
    {
        return SKColor.TryParse(hex, out var color) ? color : fallback;
    }

    private static SKColor Blend(SKColor a, SKColor b, float t)
    {
        var amount = Math.Clamp(t, 0f, 1f);
        return new SKColor(
            (byte)Math.Round(a.Red + (b.Red - a.Red) * amount),
            (byte)Math.Round(a.Green + (b.Green - a.Green) * amount),
            (byte)Math.Round(a.Blue + (b.Blue - a.Blue) * amount),
            255);
    }

    private readonly record struct ScenePalette(
        SKColor BaseStart,
        SKColor BaseMid,
        SKColor BaseEnd,
        SKColor GlowA,
        SKColor GlowB,
        SKColor GlowC,
        SKColor GlowD,
        SKColor Highlight);
}

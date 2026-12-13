using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using CampusMate.Models;

namespace CampusMate.Infrastructure;

/// <summary>
/// Builds complete Avalonia Light &amp; Dark ResourceDictionaries from any <see cref="ThemeDefinition"/>,
/// populating every semantic color, brush, Fluent2 override, nav/choice state, shadow, and chart token.
/// </summary>
public static class ThemeResourceDictionaryBuilder
{
    public static ResourceDictionary BuildThemeContainer(
        ThemeDefinition theme,
        GlassThemeSettings? glass = null)
    {
        ArgumentNullException.ThrowIfNull(theme);
        var normalizedGlass = glass?.Normalize();

        var container = new ResourceDictionary();
        container.ThemeDictionaries[ThemeVariant.Light] = BuildPaletteDictionary(theme, isDark: false, normalizedGlass);
        container.ThemeDictionaries[ThemeVariant.Dark] = BuildPaletteDictionary(theme, isDark: true, normalizedGlass);
        return container;
    }

    public static ResourceDictionary BuildPaletteDictionary(
        ThemeDefinition theme,
        bool isDark,
        GlassThemeSettings? glass = null)
    {
        ArgumentNullException.ThrowIfNull(theme);
        var normalizedGlass = glass?.Normalize();
        var isGlass = normalizedGlass is { IsEnabled: true };

        var spec = isDark ? theme.Dark : theme.Light;
        var dict = new ResourceDictionary();

        var baseBg = Color.Parse(spec.Background);
        var fg = Color.Parse(spec.Foreground);
        var baseSurface = Color.Parse(spec.Surface);
        var baseSurfaceElevated = Color.Parse(spec.SurfaceElevated);
        var baseMuted = Color.Parse(spec.Muted);
        var baseMutedFg = Color.Parse(spec.MutedForeground);
        var mutedFg = isGlass ? Blend(baseMutedFg, fg, 0.28) : baseMutedFg;
        var baseBorder = Color.Parse(spec.Border);
        var baseInput = Color.Parse(spec.Input);
        var ring = Color.Parse(spec.Ring);

        var primary = Color.Parse(spec.Primary);
        var primaryHover = Color.Parse(spec.PrimaryHover);
        var primaryPressed = Color.Parse(spec.PrimaryActive);
        var basePrimarySubtle = Color.Parse(spec.PrimarySubtle);
        var primaryFg = Color.Parse(spec.PrimaryForeground);

        var baseSecondary = Color.Parse(spec.Secondary);
        var baseSecondaryHover = Color.Parse(spec.SecondaryHover);
        var secondaryFg = Color.Parse(spec.SecondaryForeground);

        var baseAccent = Color.Parse(spec.Accent);
        var accentFg = Color.Parse(spec.AccentForeground);
        var baseHeroTint = Color.Parse(spec.HeroTint);

        var success = Color.Parse(spec.Success);
        var baseSuccessSubtle = Color.Parse(spec.SuccessSubtle);
        var successFg = Color.Parse(spec.SuccessForeground);

        var warning = Color.Parse(spec.Warning);
        var baseWarningSubtle = Color.Parse(spec.WarningSubtle);
        var warningFg = Color.Parse(spec.WarningForeground);

        var destructive = Color.Parse(spec.Destructive);
        var destructiveHover = Color.Parse(spec.DestructiveHover);
        var baseDestructiveSubtle = Color.Parse(spec.DestructiveSubtle);
        var destructiveFg = Color.Parse(spec.DestructiveForeground);

        var info = Color.Parse(spec.Info);
        var baseInfoSubtle = Color.Parse(spec.InfoSubtle);
        var infoFg = Color.Parse(spec.InfoForeground);

        var brandSecondary = Color.Parse(spec.BrandSecondary);
        var brandInfoAccent = Color.Parse(spec.BrandInfoAccent);

        var chart1 = Color.Parse(spec.Chart1);
        var chart2 = Color.Parse(spec.Chart2);
        var chart3 = Color.Parse(spec.Chart3);
        var chart4 = Color.Parse(spec.Chart4);

        var surfaceOpacity = isGlass
            ? Math.Clamp(normalizedGlass!.SurfaceOpacity, GlassThemeSettings.MinSurfaceOpacity, GlassThemeSettings.MaxSurfaceOpacity)
            : 1.0;
        var protectReadability = !isGlass || normalizedGlass!.ProtectReadability;

        // Derive Glass-aware luminous bases so Dark mode never muddies the backdrop and Light mode keeps crisp clarity.
        var glassSurfaceRgb = isGlass
            ? isDark
                ? Blend(Blend(baseSurfaceElevated, primary, 0.08), Colors.White, 0.04)
                : Blend(Colors.White, basePrimarySubtle, 0.20)
            : baseSurface;

        var glassElevatedRgb = isGlass
            ? isDark
                ? Blend(baseSurfaceElevated, Colors.White, 0.07)
                : Blend(Colors.White, baseSurface, 0.35)
            : baseSurfaceElevated;

        var appBg = isGlass
            ? (normalizedGlass!.UsesOsDesktopBackdrop
                ? Color.FromArgb(0x01, glassSurfaceRgb.R, glassSurfaceRgb.G, glassSurfaceRgb.B)
                : Colors.Transparent)
            : baseBg;

        var surface = isGlass
            ? WithOpacity(glassSurfaceRgb, surfaceOpacity)
            : baseSurface;

        var modalFloor = protectReadability
            ? (isDark ? 0.82 : 0.80)
            : 0.32;
        var modalAlpha = isGlass
            ? Math.Clamp(Math.Max(surfaceOpacity + 0.18, modalFloor), 0.28, 0.94)
            : 1.0;
        var modalSurface = isGlass
            ? WithOpacity(glassElevatedRgb, modalAlpha)
            : baseSurfaceElevated;

        // Nested cards (sliders, presets, scenes, sidebar footer) track user Transparency smoothly without getting pinned at 82%
        var elevatedAlpha = isGlass
            ? Math.Clamp(surfaceOpacity + 0.06, 0.18, 0.90)
            : 1.0;
        var surfaceElevated = isGlass
            ? WithOpacity(glassElevatedRgb, elevatedAlpha)
            : baseSurfaceElevated;

        var sidebarOpacity = isGlass
            ? Math.Clamp(surfaceOpacity + 0.04, 0.16, 0.90)
            : 1.0;
        var sidebarSurface = isGlass
            ? WithOpacity(glassSurfaceRgb, sidebarOpacity)
            : baseSurface;

        var headerOpacity = isGlass
            ? Math.Clamp(surfaceOpacity + 0.05, 0.17, 0.90)
            : 1.0;
        var headerSurface = isGlass
            ? WithOpacity(glassSurfaceRgb, headerOpacity)
            : baseSurface;

        var muted = isGlass
            ? WithOpacity(isDark ? Blend(baseMuted, Colors.White, 0.08) : Colors.White, Math.Clamp(surfaceOpacity + 0.10, 0.22, 0.85))
            : baseMuted;

        var border = isGlass
            ? WithOpacity(isDark ? Colors.White : Blend(Colors.White, baseBorder, 0.35), isDark ? 0.22 : 0.62)
            : baseBorder;

        var input = isGlass
            ? WithOpacity(isDark ? Colors.White : baseInput, isDark ? 0.28 : 0.45)
            : baseInput;

        var primarySubtle = isGlass
            ? WithOpacity(isDark ? Blend(basePrimarySubtle, primary, 0.35) : basePrimarySubtle, Math.Clamp(surfaceOpacity + 0.20, 0.40, 0.88))
            : basePrimarySubtle;

        var secondary = isGlass
            ? WithOpacity(isDark ? Blend(baseSecondary, Colors.White, 0.10) : Colors.White, Math.Clamp(surfaceOpacity + 0.12, 0.26, 0.86))
            : baseSecondary;
        var secondaryHover = isGlass
            ? WithOpacity(isDark ? Blend(baseSecondaryHover, Colors.White, 0.16) : Colors.White, Math.Clamp(surfaceOpacity + 0.24, 0.38, 0.94))
            : baseSecondaryHover;

        var accent = isGlass
            ? WithOpacity(baseAccent, Math.Clamp(surfaceOpacity + 0.24, 0.46, 0.90))
            : baseAccent;

        var heroTint = isGlass
            ? WithOpacity(Blend(glassSurfaceRgb, basePrimarySubtle, isDark ? 0.20 : 0.32), Math.Clamp(surfaceOpacity + 0.08, 0.22, 0.90))
            : baseHeroTint;

        var successSubtle = isGlass ? WithOpacity(baseSuccessSubtle, 0.78) : baseSuccessSubtle;
        var warningSubtle = isGlass ? WithOpacity(baseWarningSubtle, 0.78) : baseWarningSubtle;
        var destructiveSubtle = isGlass ? WithOpacity(baseDestructiveSubtle, 0.78) : baseDestructiveSubtle;
        var infoSubtle = isGlass ? WithOpacity(baseInfoSubtle, 0.78) : baseInfoSubtle;

        var isObsidian = !isGlass && theme.Id == AppColorTheme.Obsidian;

        var borderHover = isGlass
            ? WithOpacity(isDark ? Colors.White : primary, isDark ? 0.42 : 0.55)
            : isObsidian
                ? Color.Parse(isDark ? "#90909C" : "#62626D")
                : isDark ? Blend(baseInput, fg, 0.25) : Blend(baseInput, fg, 0.14);

        var secondaryPressed = isGlass
            ? WithOpacity(isDark ? Colors.White : baseSecondaryHover, Math.Clamp(surfaceOpacity + 0.30, 0.44, 0.96))
            : isObsidian
                ? Color.Parse(isDark ? "#34343E" : "#D4D4DC")
                : isDark ? Blend(baseSecondaryHover, fg, 0.08) : Blend(baseSecondaryHover, fg, 0.06);

        var heroHover = isGlass
            ? WithOpacity(Blend(glassSurfaceRgb, basePrimarySubtle, isDark ? 0.28 : 0.42), Math.Clamp(surfaceOpacity + 0.16, 0.30, 0.94))
            : isObsidian
                ? Color.Parse(isDark ? "#1D1D23" : "#ECECF0")
                : isDark ? Blend(baseHeroTint, basePrimarySubtle, 0.28) : Blend(baseHeroTint, basePrimarySubtle, 0.35);

        var cardHover = isGlass
            ? WithOpacity(Blend(glassSurfaceRgb, Colors.White, isDark ? 0.08 : 0.50), Math.Clamp(surfaceOpacity + 0.11, 0.24, 0.94))
            : isObsidian
                ? Color.Parse(isDark ? "#18181D" : "#F9F9FB")
                : isDark ? Blend(baseSurface, baseSurfaceElevated, 0.65) : Blend(baseSurface, baseSurfaceElevated, 0.55);

        var elevatedHover = isGlass
            ? WithOpacity(Blend(glassElevatedRgb, Colors.White, isDark ? 0.10 : 0.40), Math.Clamp(elevatedAlpha + 0.08, 0.38, 0.96))
            : isObsidian
                ? Color.Parse(isDark ? "#24242A" : "#E9E9EE")
                : isDark ? Blend(baseSurfaceElevated, baseMuted, 0.55) : Blend(baseSurfaceElevated, baseMuted, 0.65);

        var tableRowHover = isGlass
            ? WithOpacity(isDark ? Colors.White : primary, isDark ? 0.10 : 0.08)
            : isObsidian
                ? Color.Parse(isDark ? "#1B1B20" : "#F3F3F6")
                : isDark ? Blend(baseBg, baseMuted, 0.45) : Blend(baseSurface, baseMuted, 0.50);

        var navHoverBg = isGlass
            ? WithOpacity(isDark ? Colors.White : Colors.White, isDark ? 0.14 : Math.Clamp(surfaceOpacity + 0.24, 0.42, 0.88))
            : isObsidian
                ? Color.Parse(isDark ? "#1F1F26" : "#ECECF0")
                : isDark ? Blend(baseSurface, basePrimarySubtle, 0.40) : Blend(baseSurface, baseMuted, 0.72);
        var navHoverBorder = isGlass
            ? WithOpacity(Colors.White, isDark ? 0.24 : 0.72)
            : isObsidian
                ? Color.Parse(isDark ? "#3B3B45" : "#D4D4DC")
                : isDark ? Blend(baseBorder, primary, 0.30) : Blend(baseBorder, baseInput, 0.35);
        var navActiveBg = isGlass
            ? WithOpacity(isDark ? Blend(primary, Colors.White, 0.18) : Colors.White, isDark ? 0.28 : Math.Clamp(surfaceOpacity + 0.34, 0.58, 0.94))
            : isObsidian
                ? Color.Parse(isDark ? "#2B2B34" : "#E2E2E8")
                : isDark ? Blend(basePrimarySubtle, baseSurfaceElevated, 0.32) : Blend(basePrimarySubtle, baseAccent, 0.45);
        var navActiveBorder = isGlass
            ? WithOpacity(isDark ? Colors.White : primary, isDark ? 0.38 : 0.48)
            : isObsidian
                ? Color.Parse(isDark ? "#5E5E6C" : "#A1A1AA")
                : isDark ? Blend(baseBorder, primary, 0.55) : Blend(baseBorder, primary, 0.45);

        var inputBg = isGlass
            ? WithOpacity(isDark ? Blend(baseBg, glassSurfaceRgb, 0.50) : Colors.White, Math.Clamp(surfaceOpacity + (protectReadability ? 0.22 : 0.08), 0.26, 0.90))
            : (isDark ? baseBg : baseSurface);
        var modalBackdrop = isGlass
            ? Color.FromArgb((byte)(isDark ? 0x7A : 0x42), 0x05, 0x0A, 0x18)
            : isDark
                ? Color.FromArgb(0x99, 0x00, 0x00, 0x00)
                : Color.FromArgb(0x55, fg.R, fg.G, fg.B);

        var destructiveBadgeFg = isObsidian
            ? Color.Parse(isDark ? "#FCA5A5" : "#B91C1C")
            : isDark ? Blend(destructive, fg, 0.35) : destructiveHover;

        var choiceBg = isGlass
            ? WithOpacity(glassSurfaceRgb, Math.Clamp(surfaceOpacity + 0.10, 0.24, 0.88))
            : isObsidian
                ? Color.Parse(isDark ? "#16161B" : "#FFFFFF")
                : isDark ? Blend(baseBg, baseSurfaceElevated, 0.50) : baseSurface;
        var choiceBorder = isGlass
            ? border
            : isObsidian
                ? Color.Parse(isDark ? "#3A3A44" : "#D1D1D8")
                : baseBorder;
        var choiceHoverBg = isGlass
            ? WithOpacity(isDark ? Blend(glassSurfaceRgb, primary, 0.22) : Colors.White, Math.Clamp(surfaceOpacity + 0.26, 0.42, 0.94))
            : isObsidian
                ? Color.Parse(isDark ? "#26262F" : "#EAEAEF")
                : isDark ? Blend(baseSurfaceElevated, basePrimarySubtle, 0.35) : Blend(baseMuted, basePrimarySubtle, 0.55);
        var choiceHoverBorder = isGlass
            ? borderHover
            : isObsidian
                ? Color.Parse(isDark ? "#A1A1AA" : "#52525B")
                : isDark ? Blend(baseBorder, primary, 0.45) : mutedFg;
        var choicePressedBg = isGlass
            ? WithOpacity(baseAccent, Math.Clamp(surfaceOpacity + 0.32, 0.50, 0.95))
            : isObsidian
                ? Color.Parse(isDark ? "#30303B" : "#DEDEE6")
                : isDark ? Blend(baseMuted, basePrimarySubtle, 0.45) : baseAccent;

        var choiceTodayBg = successSubtle;
        var choiceTodayFg = successFg;
        var choiceTodayActiveBg = isObsidian
            ? Color.Parse(isDark ? "#065F46" : "#0B7A51")
            : isDark ? Blend(successSubtle, success, 0.42) : Blend(success, successFg, 0.30);
        var choiceTodayActiveFg = isObsidian
            ? Color.Parse(isDark ? "#ECFDF5" : "#FFFFFF")
            : isDark ? successFg : Colors.White;

        var choiceSuccessActiveBg = isObsidian && !isDark ? Color.Parse("#0B7A51") : success;
        var choiceSuccessActiveHover = isObsidian
            ? Color.Parse(isDark ? "#4ADE80" : "#096442")
            : isDark ? Blend(success, fg, 0.16) : Blend(success, successFg, 0.25);
        var choiceSuccessActiveFg = isDark ? baseBg : Colors.White;

        var choiceWarningActiveBg = warning;
        var choiceWarningActiveHover = isObsidian
            ? Color.Parse(isDark ? "#FCD34D" : "#92400E")
            : isDark ? Blend(warning, fg, 0.16) : Blend(warning, warningFg, 0.25);
        var choiceWarningActiveFg = isDark ? baseBg : Colors.White;

        var choiceDangerActiveBg = destructive;
        var choiceDangerActiveHover = isDark ? Blend(destructive, fg, 0.20) : destructiveHover;
        var choiceDangerActiveFg = destructiveFg;

        var comboHoverBg = isGlass
            ? WithOpacity(isDark ? Colors.White : primary, isDark ? 0.16 : 0.12)
            : isObsidian
                ? Color.Parse(isDark ? "#26262E" : "#EAEAEF")
                : choiceHoverBg;
        var comboSelectedHoverBg = isGlass
            ? WithOpacity(primary, isDark ? 0.34 : 0.22)
            : isObsidian
                ? Color.Parse(isDark ? "#32323A" : "#D4D4DC")
                : choicePressedBg;

        var scrollThumb = Color.FromArgb((byte)(isDark ? 0x45 : 0x38), mutedFg.R, mutedFg.G, mutedFg.B);
        var scrollThumbHover = Color.FromArgb((byte)(isDark ? 0x80 : 0x70), mutedFg.R, mutedFg.G, mutedFg.B);
        var scrollThumbPressed = Color.FromArgb((byte)(isDark ? 0xB3 : 0x99), ring.R, ring.G, ring.B);

        // Raw Color tokens
        dict["AppBackgroundColor"] = appBg;
        dict["ForegroundColor"] = fg;
        dict["SurfaceColor"] = surface;
        dict["SurfaceElevatedColor"] = surfaceElevated;
        dict["MutedColor"] = muted;
        dict["MutedForegroundColor"] = mutedFg;
        dict["BorderColor"] = border;
        dict["BorderHoverColor"] = borderHover;
        dict["InputBorderColor"] = input;
        dict["FocusRingColor"] = ring;

        dict["PrimaryColor"] = primary;
        dict["PrimaryHoverColor"] = primaryHover;
        dict["PrimaryPressedColor"] = primaryPressed;
        dict["PrimarySubtleColor"] = primarySubtle;
        dict["PrimaryForegroundColor"] = primaryFg;

        dict["SecondaryColor"] = secondary;
        dict["SecondaryHoverColor"] = secondaryHover;
        dict["SecondaryPressedColor"] = secondaryPressed;
        dict["SecondaryForegroundColor"] = secondaryFg;

        dict["AccentColor"] = accent;
        dict["AccentForegroundColor"] = accentFg;
        dict["HeroTintColor"] = heroTint;
        dict["HeroHoverColor"] = heroHover;

        dict["CardHoverColor"] = cardHover;
        dict["ElevatedHoverColor"] = elevatedHover;
        dict["TableRowHoverColor"] = tableRowHover;

        dict["SuccessColor"] = success;
        dict["SuccessSubtleColor"] = successSubtle;
        dict["SuccessForegroundColor"] = successFg;

        dict["WarningColor"] = warning;
        dict["WarningSubtleColor"] = warningSubtle;
        dict["WarningForegroundColor"] = warningFg;

        dict["DestructiveColor"] = destructive;
        dict["DestructiveHoverColor"] = destructiveHover;
        dict["DestructiveSubtleColor"] = destructiveSubtle;
        dict["DestructiveForegroundColor"] = destructiveFg;
        dict["DestructiveBadgeForegroundColor"] = destructiveBadgeFg;

        dict["InfoColor"] = info;
        dict["InfoSubtleColor"] = infoSubtle;
        dict["InfoForegroundColor"] = infoFg;

        dict["ModalBackdropColor"] = modalBackdrop;
        dict["SystemAccentColor"] = primary;
        dict["SystemAccentColorLight1"] = primaryHover;
        dict["SystemAccentColorLight2"] = ring;
        dict["SystemAccentColorLight3"] = accent;

        dict["Chart1Color"] = chart1;
        dict["Chart2Color"] = chart2;
        dict["Chart3Color"] = chart3;
        dict["Chart4Color"] = chart4;

        // Semantic Brushes + Aliases
        AddBrush(dict, "AppBackgroundBrush", appBg);
        AddBrush(dict, "ForegroundBrush", fg);
        AddBrush(dict, "PrimaryTextBrush", fg);
        AddBrush(dict, "SurfaceBrush", surface);
        AddBrush(dict, "SidebarSurfaceBrush", sidebarSurface);
        AddBrush(dict, "HeaderSurfaceBrush", headerSurface);
        AddBrush(dict, "SurfaceElevatedBrush", surfaceElevated);
        AddBrush(dict, "ElevatedSurfaceBrush", surfaceElevated);
        AddBrush(dict, "ModalSurfaceBrush", modalSurface);
        AddBrush(dict, "MutedBrush", muted);
        AddBrush(dict, "MutedForegroundBrush", mutedFg);
        AddBrush(dict, "SecondaryTextBrush", mutedFg);
        AddBrush(dict, "MutedTextBrush", mutedFg);

        AddBrush(dict, "BorderBrush", border);
        AddBrush(dict, "BorderSubtleBrush", border);
        AddBrush(dict, "BorderHoverBrush", borderHover);
        AddBrush(dict, "InputBorderBrush", input);
        AddBrush(dict, "BorderStrongBrush", input);
        AddBrush(dict, "FocusRingBrush", ring);

        // Specular bevel highlight borders for Glass cards, sidebars, headers & modals (clean fallback in Solid mode)
        dict["GlassCardBorderBrush"] = isGlass
            ? BuildSpecularGlassBorderBrush(isDark, highlightAlpha: isDark ? 0.36 : 0.85, lowAlpha: isDark ? 0.14 : 0.34)
            : new SolidColorBrush(border);
        dict["GlassModalBorderBrush"] = isGlass
            ? BuildSpecularGlassBorderBrush(isDark, highlightAlpha: isDark ? 0.44 : 0.90, lowAlpha: isDark ? 0.18 : 0.42)
            : new SolidColorBrush(border);
        dict["GlassShellBorderBrush"] = isGlass
            ? WithOpacityBrush(Colors.White, isDark ? 0.18 : 0.60)
            : new SolidColorBrush(border);

        AddBrush(dict, "PrimaryBrush", primary);
        AddBrush(dict, "PrimaryHoverBrush", primaryHover);
        AddBrush(dict, "PrimaryPressedBrush", primaryPressed);
        AddBrush(dict, "PrimarySubtleBrush", primarySubtle);
        AddBrush(dict, "PrimarySoftBrush", primarySubtle);
        AddBrush(dict, "PrimaryForegroundBrush", primaryFg);
        AddBrush(dict, "PrimaryButtonTextBrush", primaryFg);

        AddBrush(dict, "SecondaryBrush", secondary);
        AddBrush(dict, "SecondaryHoverBrush", secondaryHover);
        AddBrush(dict, "SecondaryPressedBrush", secondaryPressed);
        AddBrush(dict, "SecondaryForegroundBrush", secondaryFg);

        AddBrush(dict, "AccentBrush", accent);
        AddBrush(dict, "AccentSoftBrush", accent);
        AddBrush(dict, "AccentForegroundBrush", accentFg);
        AddBrush(dict, "HeroTintBrush", heroTint);
        AddBrush(dict, "HeroHoverBrush", heroHover);

        AddBrush(dict, "CardHoverBrush", cardHover);
        AddBrush(dict, "ElevatedHoverBrush", elevatedHover);
        AddBrush(dict, "TableRowHoverBrush", tableRowHover);

        AddBrush(dict, "NavHoverBrush", navHoverBg);
        AddBrush(dict, "NavHoverBorderBrush", navHoverBorder);
        AddBrush(dict, "NavActiveBgBrush", navActiveBg);
        AddBrush(dict, "NavActiveBorderBrush", navActiveBorder);
        AddBrush(dict, "InputBgBrush", inputBg);
        AddBrush(dict, "ModalBackdropBrush", modalBackdrop);

        AddBrush(dict, "ChoiceBgBrush", choiceBg);
        AddBrush(dict, "ChoiceBorderBrush", choiceBorder);
        AddBrush(dict, "ChoiceHoverBgBrush", choiceHoverBg);
        AddBrush(dict, "ChoiceHoverBorderBrush", choiceHoverBorder);
        AddBrush(dict, "ChoicePressedBgBrush", choicePressedBg);
        AddBrush(dict, "ChoiceTodayBgBrush", choiceTodayBg);
        AddBrush(dict, "ChoiceTodayFgBrush", choiceTodayFg);
        AddBrush(dict, "ChoiceTodayActiveBgBrush", choiceTodayActiveBg);
        AddBrush(dict, "ChoiceTodayActiveFgBrush", choiceTodayActiveFg);
        AddBrush(dict, "ChoiceSuccessActiveBgBrush", choiceSuccessActiveBg);
        AddBrush(dict, "ChoiceSuccessActiveHoverBrush", choiceSuccessActiveHover);
        AddBrush(dict, "ChoiceSuccessActiveFgBrush", choiceSuccessActiveFg);
        AddBrush(dict, "ChoiceWarningActiveBgBrush", choiceWarningActiveBg);
        AddBrush(dict, "ChoiceWarningActiveHoverBrush", choiceWarningActiveHover);
        AddBrush(dict, "ChoiceWarningActiveFgBrush", choiceWarningActiveFg);
        AddBrush(dict, "ChoiceDangerActiveBgBrush", choiceDangerActiveBg);
        AddBrush(dict, "ChoiceDangerActiveHoverBrush", choiceDangerActiveHover);
        AddBrush(dict, "ChoiceDangerActiveFgBrush", choiceDangerActiveFg);

        AddBrush(dict, "SuccessBrush", success);
        AddBrush(dict, "SuccessSoftBrush", successSubtle);
        AddBrush(dict, "SuccessForegroundBrush", successFg);

        AddBrush(dict, "WarningBrush", warning);
        AddBrush(dict, "WarningSoftBrush", warningSubtle);
        AddBrush(dict, "WarningForegroundBrush", warningFg);

        AddBrush(dict, "DangerBrush", destructive);
        AddBrush(dict, "DestructiveHoverBrush", destructiveHover);
        AddBrush(dict, "DangerSoftBrush", destructiveSubtle);
        AddBrush(dict, "DangerBadgeForegroundBrush", destructiveBadgeFg);
        AddBrush(dict, "DestructiveForegroundBrush", destructiveFg);

        AddBrush(dict, "InfoBrush", info);
        AddBrush(dict, "InfoSoftBrush", infoSubtle);
        AddBrush(dict, "InfoForegroundBrush", infoFg);

        AddBrush(dict, "BrandSecondaryBrush", brandSecondary);
        AddBrush(dict, "BrandInfoAccentBrush", brandInfoAccent);

        AddBrush(dict, "Chart1Brush", chart1);
        AddBrush(dict, "Chart2Brush", chart2);
        AddBrush(dict, "Chart3Brush", chart3);
        AddBrush(dict, "Chart4Brush", chart4);

        // Elevation Shadows calibrated per Light vs Dark & Solid vs Glass mode
        var lightShadowTint = Color.FromArgb((byte)(isGlass ? 0x16 : 0x14), fg.R, fg.G, fg.B);
        var lightHoverShadowTint = Color.FromArgb((byte)(isGlass ? 0x24 : 0x22), primary.R, primary.G, primary.B);
        var lightElevatedTint = Color.FromArgb((byte)(isGlass ? 0x22 : 0x1C), fg.R, fg.G, fg.B);

        dict["CardBoxShadow"] = isDark
            ? BoxShadows.Parse(isGlass ? "0 8 24 0 #66000000" : "0 6 18 0 #73000000")
            : new BoxShadows(new BoxShadow { OffsetX = 0, OffsetY = isGlass ? 6 : 4, Blur = isGlass ? 20 : 14, Color = lightShadowTint });
        dict["CardHoverBoxShadow"] = isDark
            ? BoxShadows.Parse("0 8 24 0 #9E000000")
            : new BoxShadows(new BoxShadow { OffsetX = 0, OffsetY = 6, Blur = 18, Color = lightHoverShadowTint });
        dict["ElevatedBoxShadow"] = isDark
            ? BoxShadows.Parse("0 16 38 0 #99000000")
            : new BoxShadows(new BoxShadow { OffsetX = 0, OffsetY = 16, Blur = 36, Color = lightElevatedTint });

        // Fluent2 Control Overrides (keep inputs, combos, popups, calendars, checkboxes, toggles cohesive across all 10 themes + Glass)
        AddBrush(dict, "SystemAccentColorBrush", primary);
        AddBrush(dict, "SystemAccentColorLight1Brush", primaryHover);
        AddBrush(dict, "SystemAccentColorLight2Brush", ring);
        AddBrush(dict, "SystemAccentColorLight3Brush", accent);
        AddBrush(dict, "TextControlForeground", fg);
        AddBrush(dict, "TextControlForegroundPointerOver", fg);
        AddBrush(dict, "TextControlForegroundFocused", fg);
        AddBrush(dict, "TextControlPlaceholderForeground", mutedFg);
        AddBrush(dict, "TextControlPlaceholderForegroundPointerOver", mutedFg);
        AddBrush(dict, "TextControlPlaceholderForegroundFocused", mutedFg);
        AddBrush(dict, "TextControlSelectionHighlightColor", primarySubtle);
        AddBrush(dict, "ComboBoxBackground", inputBg);
        AddBrush(dict, "ComboBoxBackgroundPointerOver", isDark ? secondary : surfaceElevated);
        AddBrush(dict, "ComboBoxBackgroundPressed", muted);
        AddBrush(dict, "ComboBoxForeground", fg);
        AddBrush(dict, "ComboBoxForegroundFocused", fg);
        AddBrush(dict, "ComboBoxBorderBrush", input);
        AddBrush(dict, "ComboBoxBorderBrushPointerOver", ring);
        AddBrush(dict, "ComboBoxDropDownBackground", modalSurface);
        AddBrush(dict, "ComboBoxDropDownBorderBrush", border);
        AddBrush(dict, "ComboBoxItemBackgroundPointerOver", comboHoverBg);
        AddBrush(dict, "ComboBoxItemForegroundPointerOver", fg);
        AddBrush(dict, "ComboBoxItemBackgroundSelected", accent);
        AddBrush(dict, "ComboBoxItemForegroundSelected", accentFg);
        AddBrush(dict, "ComboBoxItemBackgroundSelectedPointerOver", comboSelectedHoverBg);
        AddBrush(dict, "ComboBoxItemPillFill", primary);
        AddBrush(dict, "FlyoutPresenterBackground", modalSurface);
        AddBrush(dict, "FlyoutBorderThemeBrush", border);
        AddBrush(dict, "FlyoutThemeBorderBrush", border);
        AddBrush(dict, "ToolTipBackground", modalSurface);
        AddBrush(dict, "ToolTipForeground", fg);
        AddBrush(dict, "ToolTipBorderBrush", border);
        AddBrush(dict, "ScrollBarBackground", Colors.Transparent);
        AddBrush(dict, "ScrollBarBorderBrush", Colors.Transparent);
        AddBrush(dict, "ScrollBarForeground", mutedFg);
        AddBrush(dict, "ScrollBarTrackFill", Colors.Transparent);
        AddBrush(dict, "ScrollBarTrackStroke", Colors.Transparent);
        AddBrush(dict, "ScrollBarThumbBackground", scrollThumb);
        AddBrush(dict, "ScrollBarThumbFill", scrollThumb);
        AddBrush(dict, "ScrollBarThumbFillPointerOver", scrollThumbHover);
        AddBrush(dict, "ScrollBarThumbFillPressed", scrollThumbPressed);
        AddBrush(dict, "CalendarDatePickerBackground", inputBg);
        AddBrush(dict, "CalendarDatePickerBorderBrush", input);
        AddBrush(dict, "CalendarBackground", surfaceElevated);
        AddBrush(dict, "CalendarBorderBrush", border);
        AddBrush(dict, "CalendarForeground", fg);
        AddBrush(dict, "CalendarHoverBorderBrush", ring);
        AddBrush(dict, "CalendarTodayForeground", primary);
        AddBrush(dict, "CalendarViewBackground", surfaceElevated);
        AddBrush(dict, "CalendarViewSelectedBorderBrush", primary);
        AddBrush(dict, "CalendarViewHoverBorderBrush", ring);
        AddBrush(dict, "CheckBoxBackgroundUnchecked", Colors.Transparent);
        AddBrush(dict, "CheckBoxBackgroundUncheckedPointerOver", Colors.Transparent);
        AddBrush(dict, "CheckBoxBackgroundUncheckedPressed", Colors.Transparent);
        AddBrush(dict, "CheckBoxBackgroundChecked", Colors.Transparent);
        AddBrush(dict, "CheckBoxBackgroundCheckedPointerOver", Colors.Transparent);
        AddBrush(dict, "CheckBoxBackgroundCheckedPressed", Colors.Transparent);
        AddBrush(dict, "CheckBoxBorderBrushUnchecked", Colors.Transparent);
        AddBrush(dict, "CheckBoxBorderBrushChecked", Colors.Transparent);
        AddBrush(dict, "CheckBoxForegroundUnchecked", fg);
        AddBrush(dict, "CheckBoxForegroundUncheckedPointerOver", fg);
        AddBrush(dict, "CheckBoxForegroundUncheckedPressed", fg);
        AddBrush(dict, "CheckBoxForegroundChecked", fg);
        AddBrush(dict, "CheckBoxForegroundCheckedPointerOver", fg);
        AddBrush(dict, "CheckBoxForegroundCheckedPressed", fg);
        AddBrush(dict, "CheckBoxCheckBackgroundFillUnchecked", inputBg);
        AddBrush(dict, "CheckBoxCheckBackgroundFillUncheckedPointerOver", secondary);
        AddBrush(dict, "CheckBoxCheckBackgroundFillUncheckedPressed", muted);
        AddBrush(dict, "CheckBoxCheckBackgroundStrokeUnchecked", input);
        AddBrush(dict, "CheckBoxCheckBackgroundStrokeUncheckedPointerOver", ring);
        AddBrush(dict, "CheckBoxCheckBackgroundStrokeUncheckedPressed", ring);
        AddBrush(dict, "CheckBoxCheckBackgroundFillChecked", primary);
        AddBrush(dict, "CheckBoxCheckBackgroundFillCheckedPointerOver", primaryHover);
        AddBrush(dict, "CheckBoxCheckBackgroundFillCheckedPressed", primaryPressed);
        AddBrush(dict, "CheckBoxCheckBackgroundStrokeChecked", primary);
        AddBrush(dict, "CheckBoxCheckBackgroundStrokeCheckedPointerOver", primaryHover);
        AddBrush(dict, "CheckBoxCheckBackgroundStrokeCheckedPressed", primaryPressed);
        AddBrush(dict, "CheckBoxCheckGlyphForegroundChecked", primaryFg);
        AddBrush(dict, "CheckBoxCheckGlyphForegroundCheckedPointerOver", primaryFg);
        AddBrush(dict, "CheckBoxCheckGlyphForegroundCheckedPressed", primaryFg);
        AddBrush(dict, "ToggleSwitchFillOff", muted);
        AddBrush(dict, "ToggleSwitchFillOn", primary);
        AddBrush(dict, "ToggleSwitchFillOnPressed", primaryPressed);
        AddBrush(dict, "ToggleSwitchKnobFillOff", mutedFg);
        AddBrush(dict, "ToggleSwitchStrokeOff", input);
        AddBrush(dict, "ToggleSwitchStrokeOn", primary);
        AddBrush(dict, "TimePickerSpacerFill", border);
        AddBrush(dict, "ButtonBackground", secondary);
        AddBrush(dict, "ButtonBackgroundPointerOver", secondaryHover);
        AddBrush(dict, "ButtonBackgroundPressed", secondaryPressed);
        AddBrush(dict, "ButtonBorderBrush", border);
        AddBrush(dict, "ButtonBorderBrushPointerOver", borderHover);
        AddBrush(dict, "ButtonBorderBrushPressed", ring);
        AddBrush(dict, "ButtonForeground", secondaryFg);
        AddBrush(dict, "ButtonForegroundPointerOver", fg);
        AddBrush(dict, "ButtonForegroundPressed", fg);

        return dict;
    }

    private static void AddBrush(ResourceDictionary dict, string key, Color color) =>
        dict[key] = new SolidColorBrush(color);

    private static SolidColorBrush WithOpacityBrush(Color color, double opacity) =>
        new(WithOpacity(color, opacity));

    private static Color WithOpacity(Color color, double opacity)
    {
        var alpha = (byte)Math.Clamp(Math.Round(opacity * 255.0), 0, 255);
        return Color.FromArgb(alpha, color.R, color.G, color.B);
    }

    private static LinearGradientBrush BuildSpecularGlassBorderBrush(
        bool isDark,
        double highlightAlpha,
        double lowAlpha)
    {
        var rimColor = isDark ? Colors.White : Colors.White;
        var midColor = isDark ? Color.Parse("#CBD5E1") : Color.Parse("#E2E8F0");
        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops =
            [
                new GradientStop(WithOpacity(rimColor, highlightAlpha), 0.0),
                new GradientStop(WithOpacity(midColor, lowAlpha), 0.48),
                new GradientStop(WithOpacity(rimColor, highlightAlpha * 0.55), 1.0)
            ]
        };
    }

    private static Color Blend(Color from, Color to, double amount)
    {
        var t = Math.Clamp(amount, 0.0, 1.0);
        return Color.FromArgb(
            (byte)Math.Round(from.A + (to.A - from.A) * t),
            (byte)Math.Round(from.R + (to.R - from.R) * t),
            (byte)Math.Round(from.G + (to.G - from.G) * t),
            (byte)Math.Round(from.B + (to.B - from.B) * t));
    }
}

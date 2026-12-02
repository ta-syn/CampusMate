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
    public static ResourceDictionary BuildThemeContainer(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);

        var container = new ResourceDictionary();
        container.ThemeDictionaries[ThemeVariant.Light] = BuildPaletteDictionary(theme, isDark: false);
        container.ThemeDictionaries[ThemeVariant.Dark] = BuildPaletteDictionary(theme, isDark: true);
        return container;
    }

    public static ResourceDictionary BuildPaletteDictionary(ThemeDefinition theme, bool isDark)
    {
        ArgumentNullException.ThrowIfNull(theme);

        var spec = isDark ? theme.Dark : theme.Light;
        var dict = new ResourceDictionary();

        var appBg = Color.Parse(spec.Background);
        var fg = Color.Parse(spec.Foreground);
        var surface = Color.Parse(spec.Surface);
        var surfaceElevated = Color.Parse(spec.SurfaceElevated);
        var muted = Color.Parse(spec.Muted);
        var mutedFg = Color.Parse(spec.MutedForeground);
        var border = Color.Parse(spec.Border);
        var input = Color.Parse(spec.Input);
        var ring = Color.Parse(spec.Ring);

        var primary = Color.Parse(spec.Primary);
        var primaryHover = Color.Parse(spec.PrimaryHover);
        var primaryPressed = Color.Parse(spec.PrimaryActive);
        var primarySubtle = Color.Parse(spec.PrimarySubtle);
        var primaryFg = Color.Parse(spec.PrimaryForeground);

        var secondary = Color.Parse(spec.Secondary);
        var secondaryHover = Color.Parse(spec.SecondaryHover);
        var secondaryFg = Color.Parse(spec.SecondaryForeground);

        var accent = Color.Parse(spec.Accent);
        var accentFg = Color.Parse(spec.AccentForeground);
        var heroTint = Color.Parse(spec.HeroTint);

        var success = Color.Parse(spec.Success);
        var successSubtle = Color.Parse(spec.SuccessSubtle);
        var successFg = Color.Parse(spec.SuccessForeground);

        var warning = Color.Parse(spec.Warning);
        var warningSubtle = Color.Parse(spec.WarningSubtle);
        var warningFg = Color.Parse(spec.WarningForeground);

        var destructive = Color.Parse(spec.Destructive);
        var destructiveHover = Color.Parse(spec.DestructiveHover);
        var destructiveSubtle = Color.Parse(spec.DestructiveSubtle);
        var destructiveFg = Color.Parse(spec.DestructiveForeground);

        var info = Color.Parse(spec.Info);
        var infoSubtle = Color.Parse(spec.InfoSubtle);
        var infoFg = Color.Parse(spec.InfoForeground);

        var brandSecondary = Color.Parse(spec.BrandSecondary);
        var brandInfoAccent = Color.Parse(spec.BrandInfoAccent);

        var chart1 = Color.Parse(spec.Chart1);
        var chart2 = Color.Parse(spec.Chart2);
        var chart3 = Color.Parse(spec.Chart3);
        var chart4 = Color.Parse(spec.Chart4);

        var isObsidian = theme.Id == AppColorTheme.Obsidian;

        var borderHover = isObsidian
            ? Color.Parse(isDark ? "#90909C" : "#62626D")
            : isDark ? Blend(input, fg, 0.25) : Blend(input, fg, 0.14);

        var secondaryPressed = isObsidian
            ? Color.Parse(isDark ? "#34343E" : "#D4D4DC")
            : isDark ? Blend(secondaryHover, fg, 0.08) : Blend(secondaryHover, fg, 0.06);

        var heroHover = isObsidian
            ? Color.Parse(isDark ? "#1D1D23" : "#ECECF0")
            : isDark ? Blend(heroTint, primarySubtle, 0.28) : Blend(heroTint, primarySubtle, 0.35);

        var cardHover = isObsidian
            ? Color.Parse(isDark ? "#18181D" : "#F9F9FB")
            : isDark ? Blend(surface, surfaceElevated, 0.65) : Blend(surface, surfaceElevated, 0.55);

        var elevatedHover = isObsidian
            ? Color.Parse(isDark ? "#24242A" : "#E9E9EE")
            : isDark ? Blend(surfaceElevated, muted, 0.55) : Blend(surfaceElevated, muted, 0.65);

        var tableRowHover = isObsidian
            ? Color.Parse(isDark ? "#1B1B20" : "#F3F3F6")
            : isDark ? Blend(appBg, muted, 0.45) : Blend(surface, muted, 0.50);

        var navHoverBg = isObsidian
            ? Color.Parse(isDark ? "#1F1F26" : "#ECECF0")
            : isDark ? Blend(surface, primarySubtle, 0.40) : Blend(surface, muted, 0.72);
        var navHoverBorder = isObsidian
            ? Color.Parse(isDark ? "#3B3B45" : "#D4D4DC")
            : isDark ? Blend(border, primary, 0.30) : Blend(border, input, 0.35);
        var navActiveBg = isObsidian
            ? Color.Parse(isDark ? "#2B2B34" : "#E2E2E8")
            : isDark ? Blend(primarySubtle, surfaceElevated, 0.32) : Blend(primarySubtle, accent, 0.45);
        var navActiveBorder = isObsidian
            ? Color.Parse(isDark ? "#5E5E6C" : "#A1A1AA")
            : isDark ? Blend(border, primary, 0.55) : Blend(border, primary, 0.45);

        var inputBg = isDark ? appBg : surface;
        var modalBackdrop = isDark
            ? Color.FromArgb(0x99, 0x00, 0x00, 0x00)
            : Color.FromArgb(0x55, fg.R, fg.G, fg.B);

        var destructiveBadgeFg = isObsidian
            ? Color.Parse(isDark ? "#FCA5A5" : "#B91C1C")
            : isDark ? Blend(destructive, fg, 0.35) : destructiveHover;

        var choiceBg = isObsidian
            ? Color.Parse(isDark ? "#16161B" : "#FFFFFF")
            : isDark ? Blend(appBg, surfaceElevated, 0.50) : surface;
        var choiceBorder = isObsidian
            ? Color.Parse(isDark ? "#3A3A44" : "#D1D1D8")
            : border;
        var choiceHoverBg = isObsidian
            ? Color.Parse(isDark ? "#26262F" : "#EAEAEF")
            : isDark ? Blend(surfaceElevated, primarySubtle, 0.35) : Blend(muted, primarySubtle, 0.55);
        var choiceHoverBorder = isObsidian
            ? Color.Parse(isDark ? "#A1A1AA" : "#52525B")
            : isDark ? Blend(border, primary, 0.45) : mutedFg;
        var choicePressedBg = isObsidian
            ? Color.Parse(isDark ? "#30303B" : "#DEDEE6")
            : isDark ? Blend(muted, primarySubtle, 0.45) : accent;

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
        var choiceSuccessActiveFg = isDark ? appBg : Colors.White;

        var choiceWarningActiveBg = warning;
        var choiceWarningActiveHover = isObsidian
            ? Color.Parse(isDark ? "#FCD34D" : "#92400E")
            : isDark ? Blend(warning, fg, 0.16) : Blend(warning, warningFg, 0.25);
        var choiceWarningActiveFg = isDark ? appBg : Colors.White;

        var choiceDangerActiveBg = destructive;
        var choiceDangerActiveHover = isDark ? Blend(destructive, fg, 0.20) : destructiveHover;
        var choiceDangerActiveFg = destructiveFg;

        var comboHoverBg = isObsidian
            ? Color.Parse(isDark ? "#26262E" : "#EAEAEF")
            : choiceHoverBg;
        var comboSelectedHoverBg = isObsidian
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
        AddBrush(dict, "SurfaceElevatedBrush", surfaceElevated);
        AddBrush(dict, "ElevatedSurfaceBrush", surfaceElevated);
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

        // Elevation Shadows calibrated per Light vs Dark palette
        var lightShadowTint = Color.FromArgb(0x14, fg.R, fg.G, fg.B);
        var lightHoverShadowTint = Color.FromArgb(0x22, primary.R, primary.G, primary.B);
        var lightElevatedTint = Color.FromArgb(0x1C, fg.R, fg.G, fg.B);

        dict["CardBoxShadow"] = isDark
            ? BoxShadows.Parse("0 6 18 0 #73000000")
            : new BoxShadows(new BoxShadow { OffsetX = 0, OffsetY = 4, Blur = 14, Color = lightShadowTint });
        dict["CardHoverBoxShadow"] = isDark
            ? BoxShadows.Parse("0 8 24 0 #9E000000")
            : new BoxShadows(new BoxShadow { OffsetX = 0, OffsetY = 6, Blur = 18, Color = lightHoverShadowTint });
        dict["ElevatedBoxShadow"] = isDark
            ? BoxShadows.Parse("0 16 38 0 #99000000")
            : new BoxShadows(new BoxShadow { OffsetX = 0, OffsetY = 16, Blur = 36, Color = lightElevatedTint });

        // Fluent2 Control Overrides (keep inputs, combos, popups, calendars, checkboxes, toggles cohesive across all 10 themes)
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
        AddBrush(dict, "ComboBoxDropDownBackground", surfaceElevated);
        AddBrush(dict, "ComboBoxDropDownBorderBrush", border);
        AddBrush(dict, "ComboBoxItemBackgroundPointerOver", comboHoverBg);
        AddBrush(dict, "ComboBoxItemForegroundPointerOver", fg);
        AddBrush(dict, "ComboBoxItemBackgroundSelected", accent);
        AddBrush(dict, "ComboBoxItemForegroundSelected", accentFg);
        AddBrush(dict, "ComboBoxItemBackgroundSelectedPointerOver", comboSelectedHoverBg);
        AddBrush(dict, "ComboBoxItemPillFill", primary);
        AddBrush(dict, "FlyoutPresenterBackground", surfaceElevated);
        AddBrush(dict, "FlyoutBorderThemeBrush", border);
        AddBrush(dict, "FlyoutThemeBorderBrush", border);
        AddBrush(dict, "ToolTipBackground", surfaceElevated);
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

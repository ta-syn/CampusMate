namespace CampusMate.Models;

/// <summary>
/// Supported application color themes matching the 10-theme ShareBox design system.
/// Obsidian is the default palette.
/// </summary>
public enum AppColorTheme
{
    RoyalIndigo = 0,
    EmeraldLuxe = 1,
    OceanBlue = 2,
    RoseQuartz = 3,
    MidnightPurple = 4,
    Obsidian = 5,
    SunsetGlow = 6,
    ArcticTeal = 7,
    Champagne = 8,
    MidnightOcean = 9
}

/// <summary>
/// Preview swatch hex colors displayed in theme cards and header quick-picker menus.
/// </summary>
public sealed record ThemePreviewSwatches(
    string Primary,
    string Secondary,
    string Accent,
    string LightSurface,
    string DarkSurface);

/// <summary>
/// Complete light or dark semantic hex palette calibrated for WCAG AA contrast.
/// Matches ShareBox ThemePaletteTokens alongside elevation shadow parameters.
/// </summary>
public sealed record ThemePaletteSpec(
    string Background,
    string Foreground,
    string Surface,
    string SurfaceElevated,
    string Muted,
    string MutedForeground,
    string Border,
    string Input,
    string Primary,
    string PrimaryHover,
    string PrimaryActive,
    string PrimarySubtle,
    string PrimaryForeground,
    string Secondary,
    string SecondaryHover,
    string SecondaryForeground,
    string Accent,
    string AccentForeground,
    string Ring,
    string BrandSecondary,
    string BrandInfoAccent,
    string Success,
    string SuccessSubtle,
    string SuccessForeground,
    string Warning,
    string WarningSubtle,
    string WarningForeground,
    string Destructive,
    string DestructiveHover,
    string DestructiveSubtle,
    string DestructiveForeground,
    string Info,
    string InfoSubtle,
    string InfoForeground,
    string HeroTint,
    string Chart1,
    string Chart2,
    string Chart3,
    string Chart4);

/// <summary>
/// Canonical metadata and paired Light/Dark palettes for one of CampusMate's 10 themes.
/// </summary>
public sealed record ThemeDefinition(
    AppColorTheme Id,
    string Key,
    string SeriesCode,
    string Name,
    string Tagline,
    string Description,
    bool IsDefault,
    ThemePreviewSwatches PreviewSwatches,
    ThemePaletteSpec Light,
    ThemePaletteSpec Dark);

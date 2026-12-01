# 10-Theme Design System Guide — CampusMate (`ShareBox Series 22.1–22.10` · `Light` / `Dark` / `System`)

এই গাইডে **CampusMate**-এর সম্পূর্ণ **১০-থিম ডিজাইন সিস্টেম** (`ShareBox Series 22.1–22.10`, ডিফল্ট হিসেবে **Obsidian `22.6`** সংরক্ষিত), প্রতিটি থিমের Light ও Dark প্যালেট, স্টার্টআপে flash ছাড়াই `ThemeService` কীভাবে থিম লোড করে, `ColorThemePicker` + `SettingsView` + Command Palette কীভাবে সাথে সাথে পুরো অ্যাপ (চার্ট, Markdown নোটস ও Fluent2 কন্ট্রোলসহ) আপডেট করে তা **English + বাংলা**-তে বোঝানো হয়েছে।

---

## 1. All 10 Supported Flagship Themes (`ThemeCatalog.cs`)

Every theme includes calibrated **Light** (`L > 0.72`) and **Dark** (`L < 0.12`) semantic palettes across 41 color tokens (plus hover/active blends, navigation states, choice pills, elevation shadows, chart tokens `Chart1`–`Chart4`, and Fluent2 control overrides):

| Series | `AppColorTheme` | Theme Name | Preview Identity (`Primary` / `Secondary` / `Accent`) | Default |
|---|---|---|---|---|
| `22.1` | `RoyalIndigo` | **Royal Indigo** | `#4F46E5` / `#7C3AED` / `#2563EB` | No |
| `22.2` | `EmeraldLuxe` | **Emerald Luxe** | `#059669` / `#0D9488` / `#10B981` | No |
| `22.3` | `OceanBlue` | **Ocean Blue** | `#0284C7` / `#2563EB` / `#0EA5E9` | No |
| `22.4` | `RoseQuartz` | **Rose Quartz** | `#E11D48` / `#DB2777` / `#F43F5E` | No |
| `22.5` | `MidnightPurple` | **Midnight Purple** | `#7C3AED` / `#6D28D9` / `#8B5CF6` | No |
| `22.6` | `Obsidian` | **Obsidian** | `#18181B` / `#52525B` / `#E4E4E7` | **Yes (Default)** |
| `22.7` | `SunsetGlow` | **Sunset Glow** | `#EA580C` / `#F59E0B` / `#F97316` | No |
| `22.8` | `ArcticTeal` | **Arctic Teal** | `#0D9488` / `#0891B2` / `#14B8A6` | No |
| `22.9` | `Champagne` | **Champagne** | `#B45309` / `#CA8A04` / `#D97706` | No |
| `22.10` | `MidnightOcean` | **Midnight Ocean** | `#1D4ED8` / `#0EA5E9` / `#3B82F6` | No |

---

## 2. Multi-Layer Architecture (`Models`, `Services`, `Infrastructure`, `Styles`, `Views`)

1. **`Models/ThemeModels.cs` & `Services/ThemeCatalog.cs`:**
   - `AppColorTheme` (`0..9`), `ThemePreviewSwatches`, `ThemePaletteSpec` (41 semantic hex tokens), and `ThemeDefinition`.
   - `ThemeCatalog.AllThemes` holds the exact 10 ShareBox palettes; `ParseOrDefault` falls back safely to `AppColorTheme.Obsidian` when saved values are missing or unrecognized.
2. **`Styles/Themes/ObsidianLight.axaml` & `Styles/Themes/ObsidianDark.axaml` (+ `Tokens.axaml`):**
   - Preserved verbatim for **Obsidian** default boot (`Light` `#F7F7F8` / `#18181B`, `Dark` `#09090B` / `#E4E4E7`) with matching `BrandSecondaryBrush`, `BrandInfoAccentBrush`, and `Chart1Brush`–`Chart4Brush` keys across both `.axaml` files.
3. **`Infrastructure/ThemeResourceDictionaryBuilder.cs`:**
   - Dynamically constructs a Light & Dark `ThemeDictionaries` `ResourceDictionary` container (`BuildThemeContainer` / `BuildPaletteDictionary`) for whichever theme is selected — populating every semantic brush, nav highlight, `cm-choice-btn` active pill, `CardBoxShadow` / `CardHoverBoxShadow` / `ElevatedBoxShadow`, chart color, and `Fluent2` override (`SystemAccentColorBrush`, `TextControl*`, `ComboBox*`, `FlyoutPresenter*`, `ToolTip*`, `ScrollBarThumb*`, `Calendar*`, `CheckBox*`, `Button*`).
4. **`Infrastructure/ThemeResourceHelper.cs`:**
   - Shared helper used by custom drawing controls (`AttendanceTrendChart`, `WorkloadTimelineChart`, `StudyHoursDonutChart`, `StudyHeatmapControl`) and `MarkdownNoteView` to resolve brushes via `TryFindResource` and subscribe cleanly to `ActualThemeVariantChanged` + `Application.Current.ResourcesChanged` (detaching on visual tree detach to avoid memory leaks).
5. **`Services/ThemeService.cs` & `AppPreferencesService.cs`:**
   - `App.axaml.cs` resolves `IThemeService` synchronously **before** instantiating `MainWindow`, applying both saved `ThemeMode` (`Light` / `Dark` / `System`) and saved `ColorTheme` (`"royal-indigo"` … `"midnight-ocean"`) inside `Application.Current.Resources.MergedDictionaries` with zero startup flash.
   - `ThemeService` swaps only its tracked `_activeDynamicThemeDict` container on runtime switches, raises `ColorThemeChanged` & `ThemeChanged`, cleans up `_activeDynamicThemeDict` in `Dispose()`, and persists preferences atomically in `campusmate.db.prefs.json`.
6. **Three Integrated Selection Surfaces (`UI`):**
   - **`ColorThemePicker.axaml` (in `AppHeader` & `AuthView`):** Compact swatch pill + Flyout popover displaying all 10 palettes alongside `<components:ThemeSwitcher />` (`Light` | `Dark` | `Auto`).
   - **`SettingsView.axaml` -> Appearance & Theme:** 2-column visual showcase of all 10 theme cards (`cm-theme-card`) with Light/Dark surface chips, Primary/Secondary/Accent dots, Series code badges, taglines, and live active indicators (`ThemeOptionViewModel`).
   - **Command Palette (`Cmd+K` / `Ctrl+K` / `>`):** Includes `>Apply <Theme> Theme` and `>Switch to Dark/Light/System` commands.

---

## 3. Verification & Contrast Guarantees

- **Zero Flash & Zero Page Reload:** Switching themes updates every `{DynamicResource}`, Skia chart, Markdown checklist, popup, and sidebar highlight live without closing modals or reloading ViewModels.
- **Automated `TenThemesSystemTests` Coverage:** Validates exact 10-theme catalog definitions, WCAG AA/AAA contrast ratios (`Foreground/Background >= 7.0`, `PrimaryForeground/Primary >= 3.5`, `WarningForeground/WarningSoft >= 4.5`), presence of all `72+` required brush/shadow keys in Light & Dark for every theme, `.prefs.json` persistence + corrupt-JSON fallback, and **Avalonia Headless Skia pixel verification** across all 10 themes in both Light and Dark modes.

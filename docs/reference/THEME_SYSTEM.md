# Obsidian Theme System Guide — CampusMate (`Light` / `Dark` / `System`)

এই গাইডে **CampusMate**-এর নতুন **Obsidian Minimalist Black, Graphite & Silver** ডিজাইন সিস্টেম কীভাবে কাজ করে, `ObsidianLight.axaml` ও `ObsidianDark.axaml` কীভাবে সাজানো, `ThemeService` কীভাবে স্টার্টআপে flash ছাড়াই `Light` / `Dark` / `System` সিঙ্ক করে, এবং `Fluent2` ডিফল্ট কন্ট্রোলগুলোকে কীভাবে ডার্ক-মোড-সেফ করা হয়েছে তা **English + বাংলা**-তে বোঝানো হয়েছে।

---

## 1. Obsidian Theme Architecture (`4` Core Layers)

1. **`Styles/Themes/ObsidianLight.axaml` & `Styles/Themes/ObsidianDark.axaml`:**  
   - **Light Mode:** `AppBackground #F7F7F8`, `Foreground #18181B`, `Surface #FFFFFF`, `SurfaceElevated #F4F4F5`, `Muted #EDEDEF`, `Border #E4E4E7`, `InputBorder #71717A`, `FocusRing #3F3F46`, `Primary #18181B` (`PrimaryForeground #FFFFFF`), `HeroTint #F4F4F5`, `Info #0369A1`, `Success #0F9D68`, `Warning #B45309`, `Destructive #DC2626`, soft subtle shadows (`#1209090B`).
   - **Dark Mode:** `AppBackground #09090B`, `Foreground #F4F4F5`, `Surface #111113`, `SurfaceElevated #1A1A1D`, `Muted #222225`, `Border #303035`, `InputBorder #6B6B76`, `FocusRing #D4D4D8`, inverted `Primary #E4E4E7` (`PrimaryForeground #09090B`), `HeroTint #161619`, `Info #60A5FA`, `Success #34D399`, `Warning #FBBF24`, `Destructive #F87171`, deep shadows (`#73000000` / `#99000000`).
2. **`Styles/Tokens.axaml`:** Defines CornerRadius scale (`Small=6`, `Medium=8`, `Large=12`, `ExtraLarge=16`), typography stacks (`SansFontFamily` using `Inter, SF Pro Text, Segoe UI Variable` & `MonoFontFamily`), and includes `<ResourceInclude x:Key="Light" ... />` + `<ResourceInclude x:Key="Dark" ... />` inside `ThemeDictionaries`.
3. **`Styles/AppStyles.axaml`:** Applies `1px` crisp borders, card hover lift (`BorderHoverBrush` ~36% blend toward `Primary`), `Border.cm-hero` (`ExtraLargeCornerRadius=16`), `Border.cm-modal`, `Button.primary-btn` / `secondary-btn` / `cm-seg-btn` (`150ms` transitions + `2px FocusRing`), and built-in `TextBox`, `ComboBox`, `CalendarDatePicker`, `TimePicker`, `CheckBox`, `ScrollBar`, and `ToolTip` overrides blocking OS blue/white leaks.
4. **`Services/ThemeService.cs`, `AppPreferencesService.cs` & `Views/Components/ThemeSwitcher.axaml`:**  
   - Resolves `IThemeService` synchronously inside [App.axaml.cs](../../CampusMate/App.axaml.cs) **before** creating `MainWindow` (`RequestedThemeVariant="Default"` in `App.axaml`), preventing any white/dark flash on launch!
   - When `AppThemeMode.System` is selected (default on first launch), subscribes live to `Application.Current.ActualThemeVariantChanged` and `PlatformSettings.ColorValuesChanged`, updating `EffectiveTheme`, `IsDarkTheme`, macOS window frame, and UI views instantly when OS appearance changes.
   - Persists `Light` / `Dark` / `System` cleanly inside `campusmate.db.prefs.json`.

---

## 2. How Theme Switching Works Live (`Light` / `Dark` / `Auto`)

1. ইউজার `AppHeader`, `AuthView`, বা `SettingsView`-তে থাকা reusable `<components:ThemeSwitcher />` সেগমেন্টেড পিল (`Light` | `Dark` | `Auto`) থেকে যেকোনো মোড বেছে নেন।
2. `ThemeService.SetTheme(AppThemeMode)` পছন্দের মান JSON ফাইলে সেভ করে, UI থ্রেডে (`Dispatcher.UIThread`) `Application.Current.RequestedThemeVariant`-এ (`ThemeVariant.Light`, `ThemeVariant.Dark`, বা `ThemeVariant.Default`) বসিয়ে দেয় এবং `ThemeChanged` ইভেন্ট ছোড়ে।
3. সব রঙ `{DynamicResource ...}` দিয়ে বাঁধা থাকায় রিস্টার্ট ছাড়াই পর্দার প্রতিটি অংশ, macOS টাইটেল বার, কার্ড ও গ্লোবাল সার্চ ওভারলে তাৎক্ষণিকভাবে নতুন প্যালেটে রূপান্তরিত হয়।

---

## 3. Common Theme Problems Avoided (যে ভুলগুলো প্রতিরোধ করা হয়েছে)

1. **Inverted Primary CTA Contrast:** Light-এ `#18181B`-এর ওপর `#FFFFFF` আর Dark-এ `#E4E4E7`-এর ওপর `#09090B` লেখা নিশ্চিত করা হয়েছে (`PrimaryButtonTextBrush`)।
2. **Dark Mode `ComboBox` / `TextBox` / `Focus` Leaks:** `ObsidianLight.axaml` ও `ObsidianDark.axaml`-এ `SystemAccentColor`, `TextControl*`, `ComboBox*`, `CalendarView*`, `CheckBox*`, `ToolTip*`, ও `ScrollBarThumb*` কী ওভাররাইড করায় Dark Mode-এ ডিফল্ট নীল গ্লো বা সাদা ফ্লাইআউট দেখা যায় না।
3. **Zero Startup Flash:** `App.axaml.cs`-এ `MainWindow` বানানোর আগেই `_serviceProvider.GetRequiredService<IThemeService>()` কল করা হয়।
4. **Hover/Pressed ContentPresenter Contrast (`:pointerover`):** `Fluent2`-র ডিফল্ট `Button:pointerover /template/ ContentPresenter` সাদা `ButtonForegroundPointerOver` রঙ বসিয়ে দিত, ফলে Obsidian Dark মোডে সক্রিয় `Dark` বা `.primary-btn` বাটন হোভার করলে লেখা ও আইকন সাদার ওপর সাদা হয়ে অদৃশ্য হচ্ছিল। `AppStyles.axaml`-এ প্রতিটি বাটন ক্লাসের `/template/ ContentPresenter`-এ `:pointerover` ও `:pressed` `Foreground` (যেমন `PrimaryButtonTextBrush` `#09090B`/`#FFFFFF`) এবং `ObsidianDark`/`ObsidianLight`-এ `ButtonForegroundPointerOver`/`ButtonForegroundPressed` ওভাররাইড যুক্ত করে এটি স্থায়ীভাবে সমাধান করা হয়েছে।

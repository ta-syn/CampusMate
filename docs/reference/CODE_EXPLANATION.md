# Code Explanation — Phases 02 & 03

এই ডকুমেন্টে **Phase 02** (MVVM, DI, Navigation) এবং **Phase 03** (Design System, ThemeService, Reusable Components, Grouped Shell & Dashboard Preview)-এর প্রতিটি গুরুত্বপূর্ণ C# ও XAML ফাইল কী তৈরি করা হয়েছে, কেন তৈরি করা হয়েছে, XAML গঠন, C# কোড, Data Binding, Styling, কীভাবে পরিবর্তন (modify) করতে হবে এবং বাস্তব উদাহরণ **English + বাংলা**-তে দেওয়া হলো।

---

## Part A: Phase 02 Core Architecture Files

### 1. `CampusMate/Models/AppSection.cs` & `ViewModels/BaseViewModel.cs`
- **`AppSection` (`enum`):** ১০টি destination (`Dashboard`..`Settings`) নিরাপদভাবে চিহ্নিত করে — বানান ভুল হলে compile error আসে।
- **`BaseViewModel` (`abstract class BaseViewModel : ObservableObject`):** সব ViewModel-এ `INotifyPropertyChanged` ও `SetProperty` প্রদান করে।

### 2. `CampusMate/Services/INavigationService.cs` & `NavigationService.cs`
- **কাজ:** Constructor-এ `Func<AppSection, BaseViewModel>` ফ্যাক্টরি নিয়ে `NavigateTo(AppSection)` চালায় ও `CurrentPageChanged` ইভেন্ট ছোড়ে। এতে কোনো পেজই `MainWindow`-র ওপর নির্ভর করে না।
```csharp
public void NavigateTo(AppSection section)
{
    var nextPage = _viewModelFactory(section)
        ?? throw new InvalidOperationException($"ViewModel factory returned null for section '{section}'.");
    CurrentSection = section;
    CurrentPage = nextPage;
    CurrentPageChanged?.Invoke(section, nextPage);
}
```

### 3. `CampusMate/Infrastructure/ViewLocator.cs` & `ServiceRegistration.cs`
- **`ViewLocator`:** `ViewMappings` ডিকশনারি থেকে `BaseViewModel` -> `UserControl` ম্যাপ করে; mapping না থাকলে লাল error `Border` দেখায়।
- **`ServiceRegistration`:** (Phase 02–03 ইতিহাস) `IAppInfoService`, `IThemeService`, `IDashboardPreviewService` *(Phase 09 `BUG-05`-এ অবসৃত -> `IDashboardService`)*, `INavigationService`, ও `MainViewModel`-কে **Singleton**, আর ১০টি Page ViewModel-কে **Transient** হিসেবে রেজিস্টার করে (ফাইনাল `v1.0.0`-এ `IAuthService`, `IAppPreferencesService`, `IGlobalSearchService`, ও `IProfileImagePicker` সহ)।

---

## Part B: Phase 03 Design System, Theme & Major UI Implementations

### 4. `CampusMate/Styles/Tokens.axaml`, `Themes/ObsidianLight.axaml`, `Themes/ObsidianDark.axaml` & `Icons.axaml`
- **What & Why:** অবসিডিয়ান Dark (`#09090B` ক্যানভাস, `#111113` সারফেস, `#E4E4E7` সিলভার প্রাইমারি) ও Light (`#F7F7F8` ক্যানভাস, `#FFFFFF` সারফেস, `#18181B` কালো প্রাইমারি) রঙ, spacing (`4..32`), corner radius (`6/8/12/16`) ও vector `StreamGeometry` আইকন (`IconSystem`-সহ) কেন্দ্রীয় ডিকশনারিতে রাখে।
- **How to modify:** নতুন রঙ যোগ করতে `ObsidianDark.axaml` ও `ObsidianLight.axaml` উভয় ডিকশনারিতে একই `x:Key` দিয়ে `<SolidColorBrush>` বসাও; নতুন আইকন যোগ করতে `Icons.axaml`-এ `<StreamGeometry x:Key="IconName">...</StreamGeometry>` যোগ করো।

---

### 5. `CampusMate/Services/ThemeService.cs` & `Infrastructure/IconResourceConverter.cs`
- **What & Why:** `ThemeService` রিস্টার্ট ছাড়াই Obsidian `Light`, `Dark` ও `System` (`ThemeVariant.Default`) সুইচ করে, live OS appearance listener (`ActualThemeVariantChanged` / `PlatformSettings.ColorValuesChanged`) দিয়ে `System` মোডে অটো-আপডেট দেয়, এবং `IconResourceConverter` `"IconDashboard"`-এর মতো string key থেকে `StreamGeometry` খুঁজে দেয় যাতে ViewModel UI-মুক্ত থাকে।
- **C# Code (`ThemeService.SetTheme` -> `ApplyTheme`):**
```csharp
public void SetTheme(AppThemeMode mode) => ApplyTheme(mode, persistPreference: true);

private void ApplyTheme(AppThemeMode mode, bool persistPreference)
{
    CurrentTheme = mode;
    if (persistPreference)
    {
        _preferencesService?.SaveThemeMode(mode);
    }
    var variant = mode switch
    {
        AppThemeMode.Dark => ThemeVariant.Dark,
        AppThemeMode.Light => ThemeVariant.Light,
        _ => ThemeVariant.Default
    };
    // Updates Application.Current.RequestedThemeVariant cleanly on UIThread & raises ThemeChanged
}
```
- **How to modify:** স্টার্টআপ ফলব্যাক থিম বদলাতে চাইলে `AppPreferencesService.LoadThemeMode()` বা `ThemeService` constructor-এর default `AppThemeMode.System` পরিবর্তন করো।

---

### 6. `CampusMate/Views/MainWindow.axaml` & `ViewModels/MainViewModel.cs`
- **What & Why:** ২-কলামের মূল ডেস্কটপ shell (`252px` grouped sidebar + `*` workspace) যেখানে `NavigationGroups` (`MAIN`, `ACADEMICS`, `PRODUCTIVITY`, `SYSTEM`) দেখানো হয়।
- **XAML Structure:**
```xml
<Grid ColumnDefinitions="252,*">
    <Border Grid.Column="0" Classes="sidebar-panel"> <!-- Brand + Grouped ItemsControl + Footer --> </Border>
    <Grid Grid.Column="1" RowDefinitions="Auto,*">
        <components:AppHeader Grid.Row="0" />
        <ContentControl Grid.Row="1" Content="{Binding CurrentPage}" />
    </Grid>
</Grid>
```
- **Data Binding & Styling:** প্রতিটি sidebar `Button` `Classes.active="{Binding IsSelected}"` দিয়ে হাইলাইট হয় এবং `Command="{Binding #ShellWindow.((vm:MainViewModel)DataContext).NavigateCommand}"` চালায়।
- **How to modify:** নতুন sidebar group বা item যোগ করতে `MainViewModel.cs`-এর `NavigationGroups`-এ এন্ট্রি যোগ করলেই XAML-এ স্বয়ংক্রিয়ভাবে দেখায়।

---

### 7. `CampusMate/Views/Components/AppHeader.axaml` & `ThemeSwitcher.axaml`
- **What & Why:** সব পেজের ওপরে uniform title, subtitle, live cross-module `SearchField` (`GlobalSearchText`), shared segmented `ThemeSwitcher` (`Light | Dark | Auto`), এবং `Profile` shortcut (`OpenProfileCommand`) দেখায়।
- **Data Binding:** `MainViewModel` (`x:DataType="vm:MainViewModel"`) থেকে `CurrentPageTitle`, `GlobalSearchText`, `CurrentThemeMode`, `SetLightThemeCommand`, `SetDarkThemeCommand`, `SetSystemThemeCommand` পড়ে।
- **Current Implementation (`v1.0.0`):** `IsSearchEnabled="True"` (default) ও `Text="{Binding GlobalSearchText, Mode=TwoWay}"` ব্যবহার করে সব `7`টি ডাটা মডিউলে রিয়েল-টাইম `GlobalSearchService` সার্চ চালায়।

---

### 8. `CampusMate/Views/Components/SummaryCard.axaml(.cs)` & `StatusBadge.axaml(.cs)`
- **What & Why:** Reusable KPI card এবং semantic status pill (`Dot` + `Text`), যাতে শুধু রঙে status না বোঝানো হয়।
- **C# Code (`StyledProperty` + `Classes.Set`):**
```csharp
public static readonly StyledProperty<SemanticTone> ToneProperty =
    AvaloniaProperty.Register<StatusBadge, SemanticTone>(nameof(Tone), SemanticTone.Neutral);

private void ApplyToneClass(SemanticTone tone)
{
    BadgeBorder.Classes.Set("tone-success", tone == SemanticTone.Success);
    BadgeBorder.Classes.Set("tone-warning", tone == SemanticTone.Warning);
    // ...
}
```
- **Styling:** সরাসরি C# রঙ না দিয়ে `Classes.Set(...)` ব্যবহার করায় `AppStyles.axaml`-এর `{DynamicResource}` থিম বদলানোর সাথে সাথে রঙ পরিবর্তন করে।
- **How to modify:** নতুন tone (যেমন `Info`) যোগ করতে `SemanticTone` enum-এ মান বাড়িয়ে `AppStyles.axaml`-এ `.tone-info` স্টাইল ও `ApplyToneClass`-এ ১ লাইন যোগ করো।
- **Practical Example:** `<components:SummaryCard Title="Total Credits" Value="18" Caption="5 courses" IconKey="IconCourses" Tone="Primary" />`

---

### 9. `CampusMate/Views/Components/PageContainer.cs` & `FormField.cs`
- **What & Why:** Arbitrary child XAML (`<StackPanel>`, `<TextBox>`, `<ComboBox>`) wrap করার জন্য `ContentControl` subclass; এদের `<ControlTemplate>` `AppStyles.axaml`-এ লেখা আছে (`{TemplateBinding Content}`)।
- **How to modify:** সব পেজের padding বা max-width একসাথে বদলাতে চাইলে `AppStyles.axaml`-এর `components|PageContainer` স্টাইলে `Padding` বা `MaxWidth` বদলে দিলেই সব পেজ একসাথে আপডেট হয়!

---

### 10. `CampusMate/Views/Dashboard/DashboardView.axaml` & `ViewModels/DashboardViewModel.cs`
- **What & Why:** ৬-অংশের Dashboard preview (Welcome Banner + Date, 4 KPI cards via `<UniformGrid Columns="4" ColumnSpacing="14" />`, Today's Schedule, Upcoming Tasks, Attendance Overview `ProgressBar`, Recent Activity) যা `IDashboardPreviewService`-এর নমুনা ডাটা ব্যবহার করে।
- **How to modify:** Phase 04-এ SQLite ডাটা দেখাতে `DashboardViewModel`-এর constructor-এ `IDashboardPreviewService`-এর বদলে database-backed `IDashboardService` inject করলেই `DashboardView.axaml`-এর বাইন্ডিং আগের মতোই কাজ করবে।

---

### 11. `CampusMate/Views/Settings/SettingsView.axaml` & `ViewModels/SettingsViewModel.cs`
- **What & Why:** Live Obsidian `ThemeSwitcher` (`Light | Dark | Auto` bound cleanly to `CurrentThemeMode`, `SetLightThemeCommand`, `SetDarkThemeCommand`, `SetSystemThemeCommand`), `IAppInfoService` System Table (`cm-mono` SQLite path সহ), এবং ভবিষ্যতের CRUD মডিউলের জন্য `FormField`, `ComboBox`, validation error, `cm-banner-success`/`cm-banner-error`, `EmptyState` ও `LoadingState` pattern preview দেখায়।
- **How to modify:** ভবিষ্যতে নতুন preference যোগ করতে হলে `AppPreferencesService`-এ প্রোপার্টি যুক্ত করে `campusmate.db.prefs.json`-এ সেভ করা যাবে।

---

## Part C: C# & Avalonia Concepts Summary

| Component | Key C# / Avalonia Concepts | Why Used Here |
|---|---|---|
| `Tokens.axaml` & `Icons.axaml` | `ResourceDictionary`, `ThemeDictionaries`, `StreamGeometry` | Centralized theme-reactive tokens & crisp vector icons |
| `ThemeService` | `interface`, `event Action<AppThemeMode>`, optional callback | Live theme switching & isolated unit testing |
| `SummaryCard` / `StatusBadge` | `StyledProperty<T>`, `AvaloniaProperty.Register`, `Classes.Set` | Reusable declarative XAML controls |
| `PageContainer` / `FormField` | `ContentControl` inheritance, `ControlTemplate`, `{TemplateBinding}` | Arbitrary child XAML wrapping without slot conflicts |
| `IconResourceConverter` | `IValueConverter`, `TryGetResource` | Keeps `Avalonia.Media` out of ViewModels |
| `DashboardPreviewModels` | `sealed record`, computed `bool IsWarning` | Immutable preview rows & clean progress tone binding |

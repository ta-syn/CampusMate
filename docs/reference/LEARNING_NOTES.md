# Learning Notes — C#, Avalonia, Architecture & UI/UX (Phases 01–03)

স্বাগতম **CampusMate** শেখার সম্পূর্ণ নোটে! এখানে **Phase 01–03**-এর সব মূল ধারণা, XAML layout ও styling, Resource Dictionaries, Theme Switching, Reusable Components, Accessibility, Desktop UI Design Principles, **১৫টি Q&A**, **১০টি UI অনুশীলনী**, সাধারণ ভুল, এবং **১২টি University Viva প্রশ্ন (English Answer + সহজ বাংলা ব্যাখ্যা)** রাখা হয়েছে।

---

## Part 1: Architecture & MVVM Recap (Phases 01–02)

- **C# & .NET 10 LTS:** Strongly-typed compile-time safety (`<Nullable>enable</Nullable>`), native macOS `osx-arm64` runtime (`10.0.15`)।
- **MVVM (`Model`–`View`–`ViewModel`) & Separation of Concerns:** `Views/` শুধু UI আঁকে, `ViewModels/` state (`INotifyPropertyChanged` / `SetProperty`) ও কমান্ড (`ICommand` / `RelayCommand`) রাখে, `Services/` shared লজিক দেয়, `Models/` ডাটা কাঠামো দেয়।
- **Dependency Injection & Composition Root:** `App.axaml.cs` একবার `ServiceRegistration.ConfigureServices` চালিয়ে Singleton সার্ভিস ও Transient page ViewModels তৈরি করে constructor injection দিয়ে সরবরাহ করে।
- **Navigation & ViewLocator:** `INavigationService.NavigateTo(AppSection)` -> `CurrentPageChanged` -> `MainViewModel.CurrentPage` -> `ViewLocator` matching View দেখায়।

---

## Part 2: Phase 03 UI/UX, XAML & Design System Lessons

### 1. XAML Layouts (`Grid`, `StackPanel`, `UniformGrid`, `ScrollViewer`, `Border`)
- **`Grid`:** Row ও Column ভাগ করে responsive ড্যাশবোর্ড/shell তৈরি করে (`252,*`)।
- **`StackPanel`:** `Spacing="16"` দিয়ে vertical বা horizontal আইটেম সাজায়।
- **`UniformGrid`:** ৪টি `SummaryCard` সমান প্রস্থে পাশাপাশি বসাতে `<UniformGrid Columns="4" ColumnSpacing="14" />` ব্যবহৃত হয়েছে।
- **`Border`:** Padding, rounded corners (`CornerRadius`), এবং `1px` border দেয়।

### 2. Resource Dictionaries (`Tokens.axaml` & `Icons.axaml`)
সব রঙ (`PrimaryBrush`, `SurfaceBrush`), spacing (`Spacing16`), এবং vector icon (`StreamGeometry`) কেন্দ্রীয় ডিকশনারিতে রেখে `App.axaml`-এ merge করা হয় — কোনো View-তে রঙ হার্ডকোড করতে হয় না।

### 3. Styling & Reusable Components (`UserControl` vs `ContentControl`)
- **Composite controls** (`SummaryCard`, `SectionHeader`, `StatusBadge`, `SearchField`, `EmptyState`, `LoadingState`, `AppHeader`) → `UserControl` + `StyledProperty` ব্যবহার করে।
- **Wrapper/Slot containers** (`PageContainer`, `FormField`) → `ContentControl` + `ControlTemplate` (`{TemplateBinding Content}`) ব্যবহার করে যাতে ভেতরে যেকোনো child XAML বসাতে পারে!

### 4. Live Theme Switching (`DynamicResource` + `ThemeDictionaries`)
`ThemeService` `Application.Current.RequestedThemeVariant` বদলালেই `{DynamicResource ...}`-এ বাঁধা প্রতিটি রঙ সাথে সাথে Dark ↔ Light হয়ে যায়।

### 5. Accessibility & Desktop UI Principles
- পর্যাপ্ত contrast (`PrimaryButtonTextBrush` প্রতি থিমে আলাদা), dot+text status (`StatusBadge`), visible focus border (`:focus-visible`), `AutomationProperties.Name`, পরিমিত spacing (৪px স্কেল), ও অতিরিক্ত shadow/animation এড়ানো।

---

## Part 3: 15 Beginner Questions & Answers (১৫টি প্রশ্ন ও উত্তর)

1. **কেন View-তে সরাসরি `#111113` রঙ হার্ডকোড করা উচিত নয়?**  
   হার্ডকোড করলে Dark ↔ Light থিম বদলানো যায় না এবং রঙ বদলাতে চাইলে ৫০ জায়গায় খুঁজতে হয়।
2. **`StaticResource` ও `DynamicResource`-এর পার্থক্য কী?**  
   `StaticResource` স্টার্টআপে একবারই লোড হয় (যেমন icon path, font size); `DynamicResource` থিম বদলালে সাথে সাথে আপডেট হয় (যেমন colors)।
3. **কেন `UserControl`-এর বদলে `PageContainer` ও `FormField`-কে `ContentControl` বানানো হলো?**  
   `UserControl`-এর নিজস্ব `Content` প্রোপার্টি থাকে; child XAML slot নেওয়ার জন্য `ContentControl` + `ControlTemplate` ব্যবহার করাই Avalonia-র সঠিক নিয়ম।
4. **Sidebar-এ Emoji-র বদলে `StreamGeometry` + `PathIcon` ব্যবহার করা কেন ভালো?**  
   OS ভেদে Emoji-র আকার/রঙ বদলে যায়; `PathIcon` vector হওয়ায় Retina macOS-এ নিখুঁত থাকে এবং থিমের `Foreground` রঙ অনুসরণ করে।
5. **`PrimaryButtonTextBrush` Dark থিমে গাঢ় (`#09090B`) কিন্তু Light থিমে সাদা (`#FFFFFF`) কেন?**  
   Obsidian Dark-এ মূল বোতাম উজ্জ্বল সিলভার (`#E4E4E7`), তাই তার ওপর গাঢ় কালো (`#09090B`) লেখা পরিষ্কার দেখায়; আবার Obsidian Light-এ মূল বোতাম গাঢ় কালো (`#18181B`), তাই তার ওপর সাদা (`#FFFFFF`) লেখা সর্বোচ্চ AA+ contrast দেয়!
6. **`MainViewModel`-এ `NavigationGroups` ও `NavigationItems` দুটোই রাখা হলো কেন?**  
   `NavigationGroups` sidebar-এ `MAIN`, `ACADEMICS`, `PRODUCTIVITY`, `SYSTEM` হেডিং দেখায়, আর `NavigationItems` সহজ loop ও Phase 02 টেস্টের সাথে সামঞ্জস্য রাখে।
7. **Header-এর Search বক্স প্রথমে `"Planned"` থাকলেও v1.0.0-এ কীভাবে সম্পূর্ণ চালু হলো?**  
   ডাটাবেস ছাড়া ভুয়া search না দেখিয়ে Phase 03-এ সৎভাবে `"Planned"` রাখা হয়েছিল; পরে Phase 10-এ `GlobalSearchService`, `AppHeader` ও `MainWindow`-এর floating overlay দিয়ে সব `7`টি SQLite মডিউলে আসল debounced সার্চ ও ১-ক্লিক নেভিগেশন চালু করা হয়েছে।
8. **`DashboardPreviewService` আলাদা সার্ভিস হিসেবে রাখার সুবিধা কী?**  
   Phase 04-এ SQLite এলে শুধু নতুন সার্ভিস DI-তে দিলেই হবে, `DashboardView.axaml`-এ বড় কোনো বদল লাগবে না।
9. **`StatusBadge`-এ রঙের সাথে `Ellipse` ডট ও টেক্সট রাখা হলো কেন?**  
   Color-blind ইউজার বা কম আলোতে শুধু রঙ দেখে status বোঝা কঠিন — ডট ও টেক্সট একসাথে থাকলে সবাই সহজে বোঝে।
10. **Avalonia-তে `Watermark` ব্যবহার করলে warning দিচ্ছিল কেন?**  
    Avalonia 12-তে `TextBox.Watermark` deprecated হয়ে `PlaceholderText` হয়েছে — আমরা সব জায়গায় `PlaceholderText` ব্যবহার করেছি।
11. **`Button.nav-item` থেকে `BrushTransition` কেন সরানো হলো?**  
    দ্রুত পেজ বা থিম বদলালে `Transparent` ↔ কালার transition মাঝপথে ধূসর ছায়া তৈরি করছিল; সরিয়ে ফেলায় ক্লিকগুলো instant ও পরিষ্কার হয়েছে।
12. **`Avalonia.Headless.XUnit` শুধু `CampusMate.Tests`-এ রাখা হলো কেন?**  
    মূল `CampusMate` অ্যাপ যেন অপ্রয়োজনীয় test dependency ছাড়া হালকা থাকে।
13. **`ThemeService` কীভাবে unit test-এ `Application.Current` ছাড়াই চলে?**  
    Optional `_applyThemeOverride` callback থাকায় plain xUnit test-এও cleanly পরীক্ষা করা যায়।
14. **`UniformGrid Columns="4" ColumnSpacing="14"` কেন ভালো?**  
    চতুর্থ কার্ডের ডানপাশে বাড়তি margin না রেখে ঠিক ৪টি সমান কার্ড align করে।
15. **কীভাবে নতুন একটা reusable component যেকোনো View-তে ব্যবহার করবেন?**  
    `xmlns:components="using:CampusMate.Views.Components"` যোগ করে `<components:SummaryCard ... />` লিখলেই হয়ে যাবে।

---

## Part 4: 10 Practical UI Exercises (১০টি হাতে-কলমে UI অনুশীলনী)

1. `Tokens.axaml`-এ `PrimaryBrush` (Light ও Dark)-এর রঙ সাময়িক বদলে অ্যাপ চালিয়ে দেখো একসাথে Sidebar, Buttons ও Badges বদলায় কি না।
2. `DashboardPreviewService.cs`-এ একটি ৪র্থ ক্লাস যোগ করে `Today's Schedule` কার্ডের স্ক্রল ও alignment দেখো।
3. `CoursesView.axaml`-এ সাময়িক ২টি `<components:SummaryCard />` বসিয়ে component reuse অনুশীলন করো।
4. `SettingsView.axaml`-এর `FormField`-এ `ErrorMessage=""` করে দেখো error আইকন ও লেখা কীভাবে লুকিয়ে যায়।
5. `MainWindow`-কে `920 × 600` সাইজে টেনে ছোট করে দেখো কোনোকিছু কেটে যাচ্ছে কি না।
6. `Icons.axaml`-এ একটি নতুন `StreamGeometry` যোগ করে কোনো একটি কার্ডে ব্যবহার করো।
7. `SectionHeader`-এ `BadgeText="{x:Null}"` দিয়ে দেখো ব্যাজ কীভাবে অদৃশ্য হয় (`StringConverters.IsNotNullOrEmpty`)।
8. `EmptyState` কম্পোনেন্টটি ব্যবহার করে `NotesView`-তে কাস্টম title/description দেখাও।
9. `StatusBadge`-এ `ShowDot="False"` বসিয়ে পরিবর্তন দেখো।
10. `dotnet test CampusMate.sln` চালিয়ে `docs/screenshots/`-এ নতুন PNG তৈরি হওয়া যাচাই করো।

---

## Part 5: Common Avalonia / XAML Mistakes & Solutions

1. **Custom `UserControl`-এ `[Content]` attribute দিয়ে wrapper বানানো:** → `UserControl.Content` ও custom property-র সংঘর্ষে `NullReferenceException` বা ফাঁকা স্ক্রিন হয়। *সমাধান:* `ContentControl` + `ControlTemplate` ব্যবহার করো (`PageContainer`, `FormField`)।
2. **রঙে `{StaticResource}` ব্যবহার করা:** → থিম বদলালে রঙ আপডেট হয় না। *সমাধান:* সব রঙ `{DynamicResource ...}` রাখো।
3. **`PathIcon`-এ stroke-only `StreamGeometry` দেওয়া:** → `PathIcon` path fill করে, stroke আঁকে না, তাই 0-width লাইন অদৃশ্য থাকে। *সমাধান:* Closed filled path ব্যবহার করো (`IconSun`)।
4. **ডিজাইন ডিকশনারির এক থিমে key যোগ করে অন্যটিতে ভুলে যাওয়া:** → অন্য থিমে সুইচ করলে resource পাওয়া যায় না। *সমাধান:* `Dark` ও `Light` উভয় ডিকশনারি সবসময় match রাখো।
5. **TextBox-এ পুরোনো `Watermark` ব্যবহার করা:** → Avalonia 12-তে `AVLN5001` warning আসে। *সমাধান:* `PlaceholderText` ব্যবহার করো।

---

## Part 6: 12 University Viva Questions & Answers (English Answer + সহজ বাংলা ব্যাখ্যা)

1. **Why do we use centralized design tokens instead of hardcoding colors in XAML?**
   - *English:* Design tokens centralize colors, typography, spacing, and corner radii in one `ResourceDictionary` (`Tokens.axaml`), ensuring visual consistency across all Views and enabling instant Dark/Light theme switching without touching individual pages.
   - *বাংলা ব্যাখ্যা:* এক জায়গায় সব রঙ-ফন্ট-স্পেসিং রাখলে পুরো অ্যাপ একরকম সুন্দর দেখায় এবং ১ ক্লিকেই থিম বদলানো যায়।

2. **What is the difference between `StaticResource` and `DynamicResource` in Avalonia?**
   - *English:* `StaticResource` resolves once when XAML loads (ideal for icons and font sizes), whereas `DynamicResource` listens for resource changes at runtime and updates the UI immediately when the theme changes.
   - *বাংলা ব্যাখ্যা:* `StaticResource` একবারই পড়ে নেয়, কিন্তু `DynamicResource` থিম বদলালে সাথে সাথে রঙ বদলে দেয়।

3. **How does CampusMate switch between Obsidian Light, Dark, and System themes without restarting?**
   - *English:* `ThemeService` maps `AppThemeMode` (`Light`, `Dark`, `System`) onto `Application.Current.RequestedThemeVariant` (`ThemeVariant.Light`, `ThemeVariant.Dark`, `ThemeVariant.Default`) and listens live to OS color-scheme events (`ActualThemeVariantChanged` / `PlatformSettings.ColorValuesChanged`). Because every View binds colors via `{DynamicResource}`, Avalonia reloads `ObsidianLight.axaml` or `ObsidianDark.axaml` live with zero restart or startup flash.
   - *বাংলা ব্যাখ্যা:* `ThemeService` অ্যাপের `RequestedThemeVariant` বদলে দেয় ও `System (Auto)` মোডে macOS-এর থিম বদল সাথে সাথে ধরে ফেলে, আর `{DynamicResource}` থাকায় সব কার্ড ও টেক্সট সাথে সাথে অবসিডিয়ান লাইট/ডার্ক থিমে চলে আসে।

4. **How do `UserControl` and `ContentControl` differ when building reusable components?**
   - *English:* A `UserControl` defines a fixed composite layout (like `SummaryCard`), while a `ContentControl` with a `ControlTemplate` (like `PageContainer` and `FormField`) wraps arbitrary child XAML content passed inside its tags via `{TemplateBinding Content}`.
   - *বাংলা ব্যাখ্যা:* ফিক্সড ডিজাইনের কার্ড বানাতে `UserControl`, আর ভেতরে অন্য XAML ঢোকানোর wrapper বানাতে `ContentControl` + `ControlTemplate` ব্যবহার হয়।

5. **How did you style reusable controls cleanly across both themes?**
   - *English:* Components like `StatusBadge` and `SummaryCard` toggle semantic CSS-like `Classes` (`tone-success`, `tone-warning`) instead of hardcoding brushes in C#, letting `AppStyles.axaml` apply theme-reactive `{DynamicResource}` colors.
   - *বাংলা ব্যাখ্যা:* C#-এ ফিক্সড রঙ না বসিয়ে শুধু ক্লাসের নাম (`tone-success`) বদলে দেওয়া হয়, ফলে `AppStyles.axaml` থিম অনুযায়ী সঠিক রঙ দেয়।

6. **Why did CampusMate replace emoji icons with `StreamGeometry` and `PathIcon`?**
   - *English:* Emojis render inconsistently across platforms and ignore theme colors. Vector `StreamGeometry` paths in `Icons.axaml` scale sharply on Retina macOS screens and inherit `Foreground` automatically.
   - *বাংলা ব্যাখ্যা:* Emoji দেখতে আলাদা OS-এ আলাদা হয়, কিন্তু `PathIcon` vector হওয়ায় সবসময় ধারালো দেখায় এবং থিমের রঙ মেনে চলে।

7. **How is the grouped sidebar connected to `MainViewModel`?**
   - *English:* `MainViewModel` exposes `NavigationGroups` (`MAIN`, `ACADEMICS`, `PRODUCTIVITY`, `SYSTEM`) containing `NavigationItemViewModel` objects. Buttons bind to `NavigateCommand` and highlight via `Classes.active="{Binding IsSelected}"`.
   - *বাংলা ব্যাখ্যা:* `MainViewModel` আইটেমগুলোকে ৪ গ্রুপে দেয়, বাটনের ক্লিকে `NavigateCommand` চলে এবং `IsSelected` বদলে active রঙ জ্বলে ওঠে।

8. **Why does Dashboard clearly label its data as "Sample Preview Data"?**
   - *English:* Because Phase 03 focuses on UI/UX before SQLite integration in Phase 04. Separating demo data into `IDashboardPreviewService` keeps the architecture honest and makes swapping in SQLite seamless later.
   - *বাংলা ব্যাখ্যা:* ডাটাবেস পরের Phase-এ আসবে, তাই নকল ডাটাকে আসল না দেখিয়ে আলাদা preview service থেকে স্পষ্ট `"Sample"` ব্যাজে দেখানো হয়েছে।

9. **What accessibility measures were implemented in Phase 03?**
   - *English:* High contrast pairs (including separate `PrimaryButtonTextBrush` per theme), dot + text status indicators (`StatusBadge`), visible keyboard focus borders, `AutomationProperties.Name`, and minimum window dimensions (`920 × 600`).
   - *বাংলা ব্যাখ্যা:* ভালো contrast, রঙের সাথে ডট ও লেখা, keyboard focus ring, ও screen-reader নাম যোগ করা হয়েছে।

10. **What does `TemplateBinding` do inside a `ControlTemplate`?**
    - *English:* `TemplateBinding` binds an element inside a control's visual template directly to a `StyledProperty` on that templated control (e.g., `Text="{TemplateBinding Label}"` inside `FormField`).
    - *বাংলা ব্যাখ্যা:* `ControlTemplate`-এর ভেতরের control-কে মূল component-এর property (`Label`, `Content`) থেকে মান এনে দেয়।

11. **How did you visually verify both Dark and Light themes automatically?**
    - *English:* Using `Avalonia.Headless.XUnit` (`12.2.0`) with the Skia renderer (`UseHeadlessDrawing = false`) inside `CampusMate.Tests`, rendering `MainWindow`, toggling themes live, resizing to `920 × 600`, and capturing PNG frames with `CaptureRenderedFrame()`.
    - *বাংলা ব্যাখ্যা:* `Avalonia.Headless.XUnit` + Skia দিয়ে কোডের মাধ্যমেই Light, Dark, Courses ও Settings-এর আসল PNG স্ক্রিনশট তুলে pixel-by-pixel যাচাই করা হয়েছে।

12. **How will Phase 04 (SQLite + EF Core) connect to this UI?**
    - *English:* Phases 04–10 brought every layer to life cleanly: `CampusMateDbContext` & migrations (`04`), Profile & Courses (`05`), Routine & Weighted Attendance (`06`), Assignments & Exams (`07`), Notes & Study Planner (`08`), QA/Regression/Security/E2E tests (`09`), and self-contained `v1.0.0` macOS packaging & submission docs (`10`).
    - *বাংলা ব্যাখ্যা:* Phase 04–10 সব সম্পন্ন হয়ে `CampusMate v1.0.0` রিলিজ প্রস্তুত! প্রতিটি অধ্যায়ের শেখার নোট দেখুন [`04_LEARNING_NOTES.md`](../phase-04/04_LEARNING_NOTES.md)–[`09_LEARNING_NOTES.md`](../phase-09/09_LEARNING_NOTES.md), সম্পূর্ণ ২০-বিষয় সারসংক্ষেপ [`10_PROJECT_LEARNING_SUMMARY.md`](../phase-10/10_PROJECT_LEARNING_SUMMARY.md), এবং ২২০টি ভাইভা প্রশ্ন [`10_VIVA_PREPARATION.md`](../phase-10/10_VIVA_PREPARATION.md)-এ।

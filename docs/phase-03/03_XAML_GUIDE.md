# 03 — Avalonia XAML Guide (CampusMate)

এই গাইডে **XAML কী**, Avalonia কীভাবে XAML পড়ে UI তৈরি করে, মূল layout panels (`Grid`, `StackPanel`, `Border`, `TextBlock`), Data Binding, Styles এবং Resource Dictionaries বাস্তব **CampusMate** উদাহরণসহ **English + বাংলা**-তে শেখানো হয়েছে।

---

## 1. What Is XAML & How Does Avalonia Use It?

**XAML (Extensible Application Markup Language, `.axaml`)** হলো XML-ভিত্তিক একটি declarative UI ভাষা। এখানে *"UI-টা কেমন দেখাবে"* তা লেখা হয়, আর *"UI-তে কী ডাটা ও লজিক থাকবে"* তা C# ViewModel-এ থাকে। Build-এর সময় Avalonia XAML compiler `.axaml` ফাইলকে C# ক্লাসে রূপান্তর করে (`InitializeComponent()`), ফলে রানটাইমে দ্রুত ও type-safe ভাবে UI তৈরি হয়।

---

## 2. Core Layout Panels & Controls Used in CampusMate

### A. `Grid` (Row ও Column ভিত্তিক নিখুঁত বিন্যাস)
`MainWindow.axaml`-এ বামের `252px` sidebar এবং ডানের পরিবর্তনশীল (`*`) workspace বানাতে `Grid` ব্যবহার করা হয়েছে:
```xml
<Grid ColumnDefinitions="252,*">
    <Border Grid.Column="0" Classes="sidebar-panel">...</Border>
    <Grid Grid.Column="1" RowDefinitions="Auto,*">
        <components:AppHeader Grid.Row="0" />
        <ContentControl Grid.Row="1" Content="{Binding CurrentPage}" />
    </Grid>
</Grid>
```
- `Auto`: ভেতরের কনটেন্ট যতটুকু জায়গা নেয় ঠিক ততটুকু নেবে।
- `*` (Star): বাকি পুরো জায়গা দখল করবে — window বড়-ছোট করলেও responsive থাকে!

### B. `StackPanel` (উপর-নিচ বা পাশাপাশি সাজানো)
একটার পর একটা আইটেম নির্দিষ্ট গ্যাপ (`Spacing`) দিয়ে সাজাতে:
```xml
<StackPanel Spacing="20">
    <Border Classes="cm-card">...</Border>
    <ItemsControl ... />
</StackPanel>
```
`Orientation="Horizontal"` দিলে পাশাপাশি (যেমন header-এর `Dark` ও `Profile` বাটন) বসে।

### C. `Border` (কার্ড, ব্যাকগ্রাউন্ড, বর্ডার ও গোল কোণা)
Avalonia-তে `CornerRadius`, `Padding`, `BorderThickness` এবং `Background` দেওয়ার জন্য `Border` সবচেয়ে বেশি ব্যবহৃত হয়:
```xml
<Border Classes="cm-card" Padding="20">
    ...
</Border>
```

### D. `TextBlock` (লেখা প্রদর্শন)
Read-only লেখা দেখাতে ব্যবহৃত হয় (`TextWrapping="Wrap"` দিলে ছোট উইন্ডোতে লেখা কেটে না গিয়ে নিচের লাইনে নামে)।

---

## 3. Data Binding (ডাটা বাইন্ডিং উদাহরণ)

1. **Simple Property Binding:**
   `<TextBlock Classes="page-title" Text="{Binding GreetingHeading}" />`
2. **Compiled Binding (`x:DataType`):**
   `x:DataType="vm:DashboardViewModel"` দিলে compile-এ property-র নাম যাচাই হয়।
3. **Conditional Class Binding:**
   `<Button Classes="nav-item" Classes.active="{Binding IsSelected}" ... />`
   — `IsSelected` বদলালে `.active` স্টাইল স্বয়ংক্রিয়ভাবে চালু/বন্ধ হয়!
4. **Converter Binding (`IconResourceConverter`):**
   `<PathIcon Data="{Binding IconKey, Converter={StaticResource IconConverter}}" />`
   — ViewModel-এ রাখা string (`"IconDashboard"`) দেখে `Icons.axaml` থেকে vector `StreamGeometry` নিয়ে আসে!

---

## 4. Styles & Resource Dictionaries (`Tokens.axaml` + `AppStyles.axaml`)

- **Resource Dictionary (`Tokens.axaml`, `ObsidianLight.axaml`, `ObsidianDark.axaml`, `Icons.axaml`):** এখানে মান (Colors, Font sizes, Spacing, Icons) key-value আকারে রাখা হয় — যেমন Light-এ `<Color x:Key="PrimaryColor">#18181B</Color>` ও Dark-এ `<Color x:Key="PrimaryColor">#E4E4E7</Color>` থেকে `<SolidColorBrush x:Key="PrimaryBrush" ... />`।
- **`StaticResource` vs `DynamicResource`:**
  - `StaticResource`: অ্যাপ শুরুর সময় একবারই পড়ে (যেমন `FontSizePageTitle`, `IconSearch` — যা থিম বদলালেও বদলায় না)।
  - `DynamicResource`: থিম বদলালে সাথে সাথে আপডেট হয় (যেমন `SurfaceBrush`, `PrimaryTextBrush`)!
- **Styles (`AppStyles.axaml`):** CSS-এর ক্লাসের মতো কাজ করে:
  ```xml
  <Style Selector="Button.primary-btn">
      <Setter Property="Background" Value="{DynamicResource PrimaryBrush}" />
      <Setter Property="CornerRadius" Value="{StaticResource ButtonCornerRadius}" />
  </Style>
  ```
  এর ফলে প্রতিটি বাটনে ১০টি attribute না লিখে শুধু `Classes="primary-btn"` লিখলেই পুরো স্টাইল পেয়ে যায়!

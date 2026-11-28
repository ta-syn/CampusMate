# Theme System Guide — CampusMate

এই গাইডে **CampusMate**-এর live **Dark & Light Theme** সিস্টেম কীভাবে কাজ করে, ResourceDictionary কীভাবে সাজানো, `ThemeService` কীভাবে রিস্টার্ট ছাড়াই থিম বদলায়, এবং নতুন color token কীভাবে যোগ করতে হয় তা **English + বাংলা**-তে বোঝানো হয়েছে।

---

## 1. Theme Architecture Overview

CampusMate-এর থিম সিস্টেম ৩টি অংশে বিভক্ত:
1. **`Styles/Tokens.axaml`:** `ResourceDictionary.ThemeDictionaries`-এর ভেতর `Dark` এবং `Light` নামে দুটি ডিকশনারি রাখে। দুটোতেই **একই key নাম** (`AppBackgroundBrush`, `SurfaceBrush`, `PrimaryTextBrush` ইত্যাদি) দেওয়া আছে, শুধু hex রঙ আলাদা।
2. **`App.axaml`:** `<Application.Resources>`-এ `Tokens.axaml` সবার আগে merge করে এবং ডিফল্ট `RequestedThemeVariant="Light"` দেয়, যা রানটাইমে `ThemeService` সংরক্ষিত প্রেফারেন্স অনুযায়ী তাৎক্ষণিকভাবে আপডেট করে।
3. **`Services/ThemeService.cs` & `AppPreferencesService.cs` (`IThemeService`):** স্টার্টআপে `campusmate.db.prefs.json` থেকে শেষ ব্যবহৃত থিম লোড করে এবং `SetTheme(AppThemeMode)` / `ToggleTheme()` কল করলেই `Application.Current.RequestedThemeVariant` বদলে JSON ফাইলে স্থায়ীভাবে সেভ রাখে (`ThemeVariant.Dark` ↔ `ThemeVariant.Light`)।

---

## 2. How Theme Switching Works Without Restarting (রিস্টার্ট ছাড়াই কীভাবে রঙ বদলায়?)

1. ইউজার Header-এর **Dark / Light** বাটন অথবা Settings-এর থিম বাটনে ক্লিক করে।
2. `MainViewModel.ToggleThemeCommand` (বা `SettingsViewModel.SetDarkThemeCommand`) `_themeService.ToggleTheme()` কল করে।
3. `ThemeService` `Application.Current.RequestedThemeVariant = ThemeVariant.Dark` সেট করে এবং `ThemeChanged` ইভেন্ট ছোড়ে।
4. যেহেতু XAML-এ সব রঙ **`{DynamicResource ...}`** দিয়ে বাঁধা আছে, Avalonia সাথে সাথে `Dark` dictionary থেকে `#10131C`, `#191E2B`, `#8B7CFF` রঙগুলো টেনে এনে পুরো window লাইভ রিফ্রেশ করে!
5. `StatusBadge` ও `SummaryCard`-এর রঙও `Classes.Set("tone-...", ...)` + `{DynamicResource ...}` ব্যবহার করায় সেগুলোও সাথে সাথে Dark palette-এ রূপান্তরিত হয়।

---

## 3. How to Add a New Design Token (নতুন রঙ বা টোকেন যোগ করার নিয়ম)

ধরো ভবিষ্যতে তুমি `InfoBrush` নামে নতুন একটা টোকেন যোগ করতে চাও:
1. `CampusMate/Styles/Tokens.axaml`-এর `<ResourceDictionary x:Key="Dark">` এবং `<ResourceDictionary x:Key="Light">` — **উভয় জায়গায়** একই key নামে add করো:
   ```xml
   <!-- Dark-এ -->
   <SolidColorBrush x:Key="InfoBrush" Color="#60A5FA" />
   <!-- Light-এ -->
   <SolidColorBrush x:Key="InfoBrush" Color="#2563EB" />
   ```
2. যেকোনো XAML বা `AppStyles.axaml`-এ ব্যবহার করো:
   `Foreground="{DynamicResource InfoBrush}"`।

---

## 4. Common Theme Problems & Solutions (সাধারণ সমস্যা ও সমাধান)

1. **থিম বদলানোর পরও কোনো টেক্সট বা ব্যাকগ্রাউন্ডের রঙ বদলায় না:**  
   *কারণ:* `{DynamicResource ...}`-এর বদলে `{StaticResource ...}` বা hardcoded hex (`#FFFFFF`) লেখা হয়েছে।  
   *সমাধান:* রঙের জন্য সবসময় `{DynamicResource ...}` ব্যবহার করো।
2. **এক থিমে রঙ পায়, অন্য থিমে crash বা অদৃশ্য টেক্সট হয়:**  
   *কারণ:* `Dark` dictionary-তে key যোগ করা হয়েছে কিন্তু `Light`-এ যোগ করা হয়নি।  
   *সমাধান:* `Dark` ও `Light` উভয় dictionary-তে হুবহু একই key নাম রাখো।
3. **বাটনের টেক্সট Dark Mode-এ অস্পষ্ট দেখায়:**  
   *কারণ:* উজ্জ্বল `#8B7CFF` primary রঙের ওপর সাদা `#FFFFFF` লেখা দিলে contrast কমে যায়।  
   *সমাধান:* এজন্যই আমাদের টোকেনে `PrimaryButtonTextBrush` আলাদা রাখা হয়েছে (`#0F131E` Dark-এ, `#FFFFFF` Light-এ)।

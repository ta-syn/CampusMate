# 03 — UI/UX Design System (CampusMate)

এই ডকুমেন্টে **CampusMate Phase 03**-এর ডিজাইন দর্শন (Design Vision), centralized color palette, typography scale, spacing system, corner radius, surface hierarchy এবং Dark/Light ডিজাইন সিদ্ধান্তগুলো **English + বাংলা**-তে তুলে ধরা হয়েছে।

---

## 1. Design Vision (ডিজাইন দর্শন)

বিশ্ববিদ্যালয়ের শিক্ষার্থীরা যেন দীর্ঘ সময় ধরে কোনো চোখের ক্লান্তি বা বিভ্রান্তি ছাড়াই নিজেদের কোর্স, রুটিন, অ্যাটেনডেন্স ও অ্যাসাইনমেন্ট দেখতে পারে — সেজন্য CampusMate-এর UI করা হয়েছে:
- **Minimal & Focused:** অতিরিক্ত gradient, ঝলমলে animation বা অপ্রয়োজনীয় রঙ বর্জন করা হয়েছে।
- **Desktop-Native:** বামে fixed grouped sidebar (`252px`), ওপরে পরিষ্কার header (`AppHeader`), আর ডানে max-width constrained scrollable content (`PageContainer`)।
- **Accessible:** শুধু রঙের ওপর নির্ভর না করে প্রতিটি status-এ dot indicator ও পরিষ্কার টেক্সট লেবেল রাখা হয়েছে।

---

## 2. Centralized Color Tokens (`Tokens.axaml`, `ObsidianLight.axaml` & `ObsidianDark.axaml`)

কোনো View-এর XAML-এ সরাসরি hex রঙ হার্ডকোড করা হয়নি। `v1.0.0`-এ প্রোটোটাইপ ভায়োলেট প্যালেট থেকে সম্পূর্ণ **Obsidian Minimalist (Black, Graphite & Silver)** সিস্টেমে আপগ্রেড করা হয়েছে — সব রঙ [ObsidianDark.axaml](../../CampusMate/Styles/Themes/ObsidianDark.axaml) ও [ObsidianLight.axaml](../../CampusMate/Styles/Themes/ObsidianLight.axaml)-এ `ThemeDictionaries`-এর মাধ্যমে নির্ধারিত:

| Token Name | Obsidian Dark | Obsidian Light | Role (কাজ) |
|---|---|---|---|
| `AppBackgroundBrush` | `#09090B` | `#F7F7F8` | মূল অ্যাপ উইন্ডো ব্যাকগ্রাউন্ড |
| `SurfaceBrush` | `#111113` | `#FFFFFF` | Sidebar, Header ও মূল কার্ড সারফেস |
| `ElevatedSurfaceBrush` | `#1A1A1D` | `#F4F4F5` | ডায়ালগ, মেনু, সার্চ ওভারলে ও ভেতরের সাব-কার্ড |
| `PrimaryBrush` | `#E4E4E7` | `#18181B` | Active state, primary CTA buttons ও মূল হাইলাইট |
| `FocusRingBrush` | `#D4D4D8` | `#3F3F46` | ২px কীবোর্ড ফোকাস আউটলাইন |
| `PrimaryTextBrush` | `#F4F4F5` | `#18181B` | মূল শিরোনাম ও বডি টেক্সট |
| `SecondaryTextBrush` | `#A1A1AA` | `#52525B` | Supporting text, captions, meta labels |
| `SuccessBrush` | `#34D399` | `#0F9D68` | Safe attendance, completed & active status |
| `WarningBrush` | `#FBBF24` | `#B45309` | Due soon deadlines & watch attendance |
| `DangerBrush` | `#F87171` | `#DC2626` | Required `*`, validation errors, error banners |

*(Accessibility নোট: `PrimaryButtonTextBrush` Dark-এ `#09090B` ও Light-এ `#FFFFFF` রাখা হয়েছে, যাতে Dark-এ `#E4E4E7` সিলভার ও Light-এ `#18181B` কালো বাটনের ওপর টেক্সটের contrast ratio সর্বোচ্চ থাকে।)*

---

## 3. Typography Scale (`Styles/Tokens.axaml` & `Styles/AppStyles.axaml`)

MacOS-এ crisp readability নিশ্চিত করতে bundled **Inter** ফন্টের সাথে নিচের স্কেল ব্যবহৃত হয়েছে:

| Class Name | Size | Weight | Role |
|---|---|---|---|
| `page-title` | `24` | Bold | পেজের মূল শিরোনাম (`Welcome to CampusMate`) |
| `section-title` | `16` | SemiBold | সেকশন হেডিং (`Today's Schedule`, `Upcoming Tasks`) |
| `card-title` | `15` | SemiBold | কার্ডের ভেতরের টাইটেল |
| `body-text` | `14` | Regular | সাধারণ বিবরণ ও টেবিল ভ্যালু (`LineHeight: 21`) |
| `supporting-text` | `13` | Regular | সাব-টাইটেল ও হেল্পিং টেক্সট (`SecondaryTextBrush`) |
| `field-label` | `12.5` | SemiBold | Form label, table header ও কোড লেবেল |
| `meta-text` | `11.5` | Regular | তারিখ, timestamp ও ছোট ক্যাপশন |
| `group-label` | `10.5` | Bold | Sidebar group headers (`MAIN`, `ACADEMICS`, `PRODUCTIVITY`, `SYSTEM`) |

---

## 4. Spacing System (৪px Grid Scale)

সর্বত্র `4`-এর গুণিতক spacing tokens সংজ্ঞায়িত রয়েছে যাতে পুরো অ্যাপে ছন্দ (visual rhythm) বজায় থাকে:
- `4` (`Spacing4`) — টাইট আইটেম ও label-`*` গ্যাপ
- `8` (`Spacing8`) — বাটন icon+text গ্যাপ ও inner list spacing
- `12` (`Spacing12`) — Sidebar group margins ও compact cards
- `16` (`Spacing16`) — দুই কলামের Grid গ্যাপ (`ColumnSpacing="16"`) ও header spacing
- `20` (`Spacing20`) — পেজের প্রধান কার্ডগুলোর vertical spacing (`StackPanel Spacing="20"`) ও card padding (`Padding="20"`)
- `24` (`Spacing24`) — Top/Bottom page container padding
- `32` (`Spacing32`) — Bottom scroll breathing room

---

## 5. Shape & Surface Hierarchy

- **Surface Hierarchy (৩ স্তর):**
  1. **Canvas (`AppBackgroundBrush`):** মূল ব্যাকগ্রাউন্ড (`#F7F7F8` Light / `#09090B` Dark)।
  2. **Primary Surface (`SurfaceBrush`):** Sidebar, Top Header এবং প্রধান `cm-card` (`CornerRadius: 12`, `BorderThickness: 1`)।
  3. **Elevated Surface (`ElevatedSurfaceBrush`):** কার্ডের ভেতরের schedule items, database notice box, search field ও footer (`CornerRadius: 8–12`)।
- **Corner Radius Tokens:** Cards `12`, Nav items `9`, Buttons & Inputs `8`, Status badges `999` (pill)।
- **Borders over heavy shadows:** Excess drop-shadow এড়িয়ে `BorderSubtleBrush` (`1px`) ব্যবহার করা হয়েছে — এতে Light ও Dark উভয় থিমেই ইন্টারফেস আধুনিক ও ঝকঝকে থাকে।

---

## 6. Evolution to the 10-Theme ShareBox Palette & Glassmorphism System (`ThemeCatalog` + `GlassBackdropRenderer`)

- `ObsidianLight.axaml` ও `ObsidianDark.axaml` ডিফল্ট **Obsidian (`22.6`)** বেসলাইন হিসেবে সংরক্ষিত রেখে, পরবর্তীতে [ThemeCatalog.cs](../../CampusMate/Services/ThemeCatalog.cs) এবং [ThemeResourceDictionaryBuilder.cs](../../CampusMate/Infrastructure/ThemeResourceDictionaryBuilder.cs)-এর মাধ্যমে **ShareBox Series `22.1`–`22.10`**-এর মোট **১০টি পূর্ণাঙ্গ থিম** (`Royal Indigo`, `Emerald Luxe`, `Ocean Blue`, `Rose Quartz`, `Midnight Purple`, `Obsidian`, `Sunset Glow`, `Arctic Teal`, `Champagne`, `Midnight Ocean`) যুক্ত করা হয়েছে।
- এর পাশাপাশি **Glassmorphism Studio** ([GlassThemeModels.cs](../../CampusMate/Models/GlassThemeModels.cs), [GlassBackdropRenderer.cs](../../CampusMate/Infrastructure/GlassBackdropRenderer.cs), [GlassBackdropView.cs](../../CampusMate/Views/Components/GlassBackdropView.cs)) প্রতিটি কার্ড, সাইডবার (`SidebarSurfaceBrush`), হেডার (`HeaderSurfaceBrush`), ও মডাল (`ModalSurfaceBrush` readability shield)-কে স্বচ্ছ গ্লাস লেয়ারে রূপান্তর করে — **৮টি ব্যাকড্রপ** (সহ **`Custom Photo`** ও **`OS Desktop Clear / Frost`**), `Blur / Transparency / Clarity` স্লাইডার, **`Fill Screen ↔ Restore Size`** ওয়ার্কস্পেস টগল এবং হেডারে লাইভ `StudentAvatar` Profile বাটনসহ।
- হেডারের `<components:ColorThemePicker />`, Prism `Glass` টগল, Settings-এর ১০টি ভিজ্যুয়াল থিম কার্ড এবং `Cmd+K` / `>` Command Palette থেকে তাৎক্ষণিকভাবে যেকোনো থিম, Glass প্রিসেট ও Light/Dark/System মোড পরিবর্তন করা যায় — যা কাস্টম Skia চার্ট ও Markdown নোটসসহ সমগ্র অ্যাপে সাথে সাথে প্রতিফলিত হয়। বিস্তারিত গাইড দেখুন [THEME_SYSTEM.md](../reference/THEME_SYSTEM.md)।

# Accessibility & Usability Guide — CampusMate

এই গাইডে **CampusMate Phase 03**-এ কী কী accessibility ও usability নিয়ম প্রয়োগ করা হয়েছে এবং বর্তমান সীমাবদ্ধতা কোথায় তা **English + বাংলা**-তে বর্ণনা করা হয়েছে।

---

## 1. Implemented Accessibility Practices

1. **Sufficient Text & Button Contrast (উচ্চ কনট্রাস্ট):**
   - **Obsidian Dark Mode:** `#F4F4F5` primary text ও `#A1A1AA` muted text `#09090B` / `#111113` সারফেসের ওপর পড়া সহজ।
   - **Obsidian Light Mode:** `#18181B` primary text ও `#52525B` muted text `#FFFFFF` / `#F7F7F8` সারফেসের ওপর স্পষ্ট দেখায়।
   - **Inverted Primary CTA Contrast:** Dark Mode-এ `#E4E4E7` বাটনের ওপর `#09090B` কালো টেক্সট (`PrimaryButtonTextBrush`) এবং Light Mode-এ `#18181B` বাটনের ওপর সাদা `#FFFFFF` টেক্সট রাখা হয়েছে।
2. **Avoid Color-Only Status Communication (শুধু রঙে নির্ভরতা নয়):**
   - `StatusBadge` রঙের পাশাপাশি `ShowDot="True"` dot indicator এবং স্পষ্ট টেক্সট (`Due Soon`, `Safe`, `Watch`, `Active`) প্রদর্শন করে।
   - `FormField` ও Error/Success banner-এ `IconAlertCircle` ও `IconCheckCircle` ভেক্টর আইকনের সাথে লেখা থাকে।
3. **Keyboard Focus Visibility & Screen Reader Labels:**
   - `Button.nav-item:focus-visible`, `Button.primary-btn:focus-visible`, `Button.secondary-btn:focus-visible`, `Button.cm-seg-btn:focus-visible`, `ComboBox.cm-select:focus`, এবং `TextBox.cm-input:focus` সর্বত্র স্পষ্ট `2px FocusRingBrush` (`#3F3F46` Light / `#D4D4D8` Dark) focus outline দেখায়।
   - `MainWindow.axaml` (sidebar, Sign Out, Global Search overlay Clear/Close/Result buttons), `ThemeSwitcher.axaml` (`Light`, `Dark`, `System Sync`), `AuthView.axaml` (Sign In, Registration, Set Password), `AppHeader.axaml` (`Profile`), `SearchField.axaml` (Search input & Clear button), এবং `SettingsView.axaml`-এ `AutomationProperties.Name` যুক্ত করা হয়েছে।
4. **Readable Typography & Hit Targets:**
   - বডি টেক্সট `14px`, সাপোর্টিং টেক্সট `13px`, ওয়্যারলেস `LineHeight: 21`, আর Sidebar/Header বাটনগুলোতে পর্যাপ্ত padding (`10,8` ও `12,8`) রাখা হয়েছে।
5. **Logical Navigation Order & Wrapping:**
   - Sidebar-কে ৪টি যৌক্তিক গ্রুপে (`MAIN`, `ACADEMICS`, `PRODUCTIVITY`, `SYSTEM`) সাজানো হয়েছে এবং ছোট উইন্ডোতে (`920 × 600`) লেখা ভেঙে যাওয়া ঠেকাতে `TextWrapping="Wrap"` ও `ScrollViewer` দেওয়া হয়েছে।

---

## 2. Known Accessibility Limitations

- **VoiceOver manual check:** macOS VoiceOver দিয়ে প্রতিটি স্ক্রিন এখনো হাতে-কলমে পড়ে দেখা হয়নি (`AutomationProperties.Name` এবং standard Avalonia controls ব্যবহার করা হয়েছে, কিন্তু live VoiceOver QA ভবিষ্যতে করতে হবে)।
- **Dynamic font scaling:** User-configurable font zoom slider এখনো নেই (ভবিষ্যতে Settings-এ যোগ করা যেতে পারে)।
- **Keyboard shortcuts:** `Cmd+K` (macOS) / `Ctrl+K` (Windows/Linux) গ্লোবাল সার্চ ও `>` Command Palette খোলে, `Esc`/backdrop মোডাল বন্ধ করে, `TryLeavePage` unsaved edits হারাতে দেয় না, এবং `StudyPlannerView`-এর সাপ্তাহিক স্ট্রিপে `Left`/`Right`/`Home`/`End` অ্যারো-কি কাজ করে (`Tab` নেভিগেশনসহ)।

> **Phases IX–XII Accessibility Audit Sync (`1105976`):** চূড়ান্ত অডিটের পর **`54`টি `.axaml` ফাইল** জুড়ে **`220 / 220` `<Button>` এলিমেন্ট** accessible (`Command`/`Click`/`Name` / `AutomationProperties.Name` / স্পষ্ট টেক্সট) হিসেবে যাচাই হয়েছে। বিস্তারিত অডিট ও অযাচাইকৃত VoiceOver/Narrator সীমাবদ্ধতা দেখুন [`09_ACCESSIBILITY_REVIEW.md`](../phase-09/09_ACCESSIBILITY_REVIEW.md) ও [`10_FINAL_TEST_REPORT.md`](../phase-10/10_FINAL_TEST_REPORT.md)-এ।

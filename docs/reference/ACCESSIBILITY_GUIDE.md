# Accessibility & Usability Guide — CampusMate

এই গাইডে **CampusMate Phase 03**-এ কী কী accessibility ও usability নিয়ম প্রয়োগ করা হয়েছে এবং বর্তমান সীমাবদ্ধতা কোথায় তা **English + বাংলা**-তে বর্ণনা করা হয়েছে।

---

## 1. Implemented Accessibility Practices

1. **Sufficient Text & Button Contrast (উচ্চ কনট্রাস্ট):**
   - **Dark Theme:** `#F4F5FA` primary text ও `#A1A8B8` secondary text গাঢ় `#10131C` / `#191E2B` সারফেসের ওপর পড়া খুব সহজ।
   - **Light Theme:** `#202438` primary text ও `#747B90` secondary text সাদা `#FFFFFF` / `#F6F7FB` সারফেসের ওপর স্পষ্ট দেখায়।
   - **Primary Button Contrast Fix:** Dark theme-এ উজ্জ্বল `#8B7CFF` বাটনের ওপর সাদা টেক্সটের বদলে `PrimaryButtonTextBrush` (`#0F131E`) ব্যবহার করা হয়েছে, আর Light theme-এ `#6557E8`-এর ওপর `#FFFFFF` রাখা হয়েছে।
2. **Avoid Color-Only Status Communication (শুধু রঙে নির্ভরতা নয়):**
   - `StatusBadge` রঙের পাশাপাশি `ShowDot="True"` dot indicator এবং স্পষ্ট টেক্সট (`Due Soon`, `Safe`, `Watch`, `Active`) প্রদর্শন করে।
   - `FormField` ও Error/Success banner-এ `IconAlertCircle` ও `IconCheckCircle` ভেক্টর আইকনের সাথে লেখা থাকে।
3. **Keyboard Focus Visibility & Screen Reader Labels:**
   - `Button.nav-item:focus-visible`, `Button.primary-btn:focus-visible`, `Button.secondary-btn:focus-visible`, এবং `TextBox.cm-input:focus` স্পষ্ট রঙিন border focus ring দেখায়।
   - `MainWindow.axaml` (sidebar, Sign Out, Global Search overlay Clear/Close/Result buttons), `AuthView.axaml` (Theme toggle, Sign In, Registration, Set Password), `AppHeader.axaml` (Theme & Profile buttons), `SearchField.axaml` (Search input & Clear button), এবং `SettingsView.axaml`-এ `AutomationProperties.Name` যুক্ত করা হয়েছে।
4. **Readable Typography & Hit Targets:**
   - বডি টেক্সট `14px`, সাপোর্টিং টেক্সট `13px`, ওয়্যারলেস `LineHeight: 21`, আর Sidebar/Header বাটনগুলোতে পর্যাপ্ত padding (`10,8` ও `12,8`) রাখা হয়েছে।
5. **Logical Navigation Order & Wrapping:**
   - Sidebar-কে ৪টি যৌক্তিক গ্রুপে (`MAIN`, `ACADEMICS`, `PRODUCTIVITY`, `SYSTEM`) সাজানো হয়েছে এবং ছোট উইন্ডোতে (`920 × 600`) লেখা ভেঙে যাওয়া ঠেকাতে `TextWrapping="Wrap"` ও `ScrollViewer` দেওয়া হয়েছে।

---

## 2. Known Accessibility Limitations

- **VoiceOver manual check:** macOS VoiceOver দিয়ে প্রতিটি স্ক্রিন এখনো হাতে-কলমে পড়ে দেখা হয়নি (`AutomationProperties.Name` এবং standard Avalonia controls ব্যবহার করা হয়েছে, কিন্তু live VoiceOver QA ভবিষ্যতে করতে হবে)।
- **Dynamic font scaling:** User-configurable font zoom slider এখনো নেই (ভবিষ্যতে Settings-এ যোগ করা যেতে পারে)।
- **Keyboard shortcuts:** `Cmd+1..9` বা `Cmd+K`-এর মতো গ্লোবাল shortcut এখনো যোগ করা হয়নি (Tab navigation কাজ করে)।

> **Phase 09–10 Accessibility Audit Sync:** চূড়ান্ত অডিট পাসে **`42`টি `.axaml` ফাইল** জুড়ে **`119 / 119` `<Button>` এলিমেন্ট** accessible (`AutomationProperties.Name` / স্পষ্ট টেক্সট) হিসেবে যাচাই হয়েছে। বিস্তারিত অডিট ও অযাচাইকৃত VoiceOver সীমাবদ্ধতা দেখুন [`09_ACCESSIBILITY_REVIEW.md`](../phase-09/09_ACCESSIBILITY_REVIEW.md) ও [`10_FINAL_TEST_REPORT.md`](../phase-10/10_FINAL_TEST_REPORT.md)-এ।

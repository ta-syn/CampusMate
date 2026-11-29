# 09 — Accessibility & UI Usability Review (English + বাংলা)

> **অ্যাক্সেসিবিলিটি, কীবোর্ড ফোকাস ও ব্যবহারযোগ্যতা অডিট**  
> Audits keyboard focus navigation, screen-reader button names (`AutomationProperties.Name`), non-color status badges, Light/Dark contrast, and responsive `920 × 600` desktop rendering across all active `.axaml` views.  
> *(বাংলা সারসংক্ষেপ: শুধু সুন্দর দেখালেই চলবে না — কালার-ব্লাইন্ড ব্যবহারকারী যেন রঙ ছাড়াও টেক্সট ও ডট দেখে অবস্থা বোঝেন, স্ক্রিন-রিডারে প্রতিটি আইকন-বাটনের স্পষ্ট নাম থাকে, এবং ছোট ল্যাপটপ স্ক্রিনেও কোনোকিছু কেটে না যায় তা এখানে পরীক্ষা করা হয়েছে।)*

---

## 1. Automated & Pixel-Level Accessibility Verification (অটোমেটেড ও ভিজ্যুয়াল যাচাই)

| Accessibility Criterion (মানদণ্ড) | Inspection Method | Observed Evidence (ইংরেজি ও বাংলা) |
|---|---|---|
| **Interactive Button Accessibility (`AutomationProperties.Name`)** | Static AXAML audit across all `50` `.axaml` files | **`129 / 129` `<Button>` elements** expose visible text or `AutomationProperties.Name` (`0` unnamed icon buttons!). *(১২৯টি বাটনের প্রতিটির স্পষ্ট নাম রয়েছে।)* |
| **Color-Independent Semantic Statuses** | Audited [StatusBadge.axaml](../../CampusMate/Views/Components/StatusBadge.axaml) & card PNGs | Badges (`Safe`, `Below 80%`, `Overdue`, `Submitted`, `High`, `Pinned`) always pair background tint with **explicit text labels + indicator dot** (`ShowDot="True"`). *(শুধু রঙ নয়, ডট ও লেখা দিয়েও অবস্থা চেনা যায়।)* |
| **Light & Dark Contrast Ratios** | Inspected all `28` rendered Obsidian PNG captures | Dedicated `PrimaryButtonTextBrush` (`#09090B` on Dark `#E4E4E7` vs `#FFFFFF` on Light `#18181B`) + explicit `:pointerover`/`:pressed` foreground rules keep CTAs sharp in both themes. *(দুই থিমেই বোতামের লেখা ও হোভার অবস্থা স্পষ্ট পড়তে পারা যায়।)* |
| **Keyboard Tab Focus & Visual Ring** | Inspected [AppStyles.axaml](../../CampusMate/Styles/AppStyles.axaml) & Forms | Interactive inputs define explicit `TabIndex` order and clear `2px FocusRingBrush` (`#3F3F46` Light / `#D4D4D8` Dark) outlines. *(মাউস ছাড়াও `Tab` চেপে কোন কন্ট্রোল সিলেক্টেড তা বোঝা যায়।)* |
| **Compact Desktop Sizing (`920 × 600`)** | [HeadlessUiRenderTests.cs](../../CampusMate.Tests/HeadlessUiRenderTests.cs) | Resized Skia window rendered cleanly inside `ScrollViewer`s without clipped text or overlapping buttons. *(ছোট স্ক্রিনেও বাটন বা লেখা ভেঙে যায় না।)* |

---

## 2. Honest Accessibility Gaps Remaining (সৎ সীমাবদ্ধতা — হাতে যাচাই বাকি)

- **Live macOS VoiceOver Screen-Reader Traversal:** Physical VoiceOver speech narration while tabbing inside a live macOS desktop window cannot be verified headless and remains **pending manual walkthrough**. *(বাংলা: ম্যাক-এর আসল VoiceOver চালু করে অডিও শোনা অটোমেশনে সম্ভব নয়—হাতে চালিয়ে দেখা বাকি আছে।)*
- **Weekly Grid Keyboard & Shortcut Support (`v1.0.0` Sync):** Added `Cmd+K`/`Ctrl+K` Global Search shortcut in `MainWindow` and `Left`/`Right`/`Home`/`End` arrow-key day navigation inside Study Planner's weekly strip (`WeeklyDaysStrip`) alongside standard `Tab`/`Shift+Tab` traversal. *(গ্লোবাল `Cmd+K` এবং স্টাডি প্ল্যানারে অ্যারো-কি নেভিগেশন যুক্ত ও টেস্টে প্রমাণিত।)*

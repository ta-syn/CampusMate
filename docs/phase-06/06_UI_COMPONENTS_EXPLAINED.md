# 06 — UI Components & Visual Fixes Explained (CampusMate)

এই ডকুমেন্টে **Phase 06**-এ নির্মিত নতুন Reusable UI কম্পোনেন্টগুলো, ফর্ম ও বাটনের থিম স্টাইলিং এবং হেডলেস ভিজ্যুয়াল ইনস্পেকশনে ধরা পড়া লেআউট ফিক্স **English + বাংলা**-তে বর্ণনা করা হয়েছে।

---

## 1. Phase 06 Components (`CampusMate/Views/Components/`)

| Component | Pattern | Purpose & Key Properties |
|---|---|---|
| [ScheduleCard.axaml](../../CampusMate/Views/Components/ScheduleCard.axaml) | `StyledProperty` | কোর্স কোড, নাম (wrapping-safe Grid), রুম, সময়সীমা, স্ট্যাটাস ব্যাজ ও Edit/Delete |
| [ScheduleForm.axaml](../../CampusMate/Views/Components/ScheduleForm.axaml) | `x:DataType` Form | `ComboBox` (Course, Weekday), `TimePicker` (Start/End), `Room` ও live overlap warning banner |
| [AttendanceSummaryCard.axaml](../../CampusMate/Views/Components/AttendanceSummaryCard.axaml) | `StyledProperty` | কোর্স-ভিত্তিক শতকরা ব্যাজ, থিম-সংবেদী `ProgressBar` (`Safe`/`Below 80%`) ও Present/Absent/Late গণনা |
| [AttendanceForm.axaml](../../CampusMate/Views/Components/AttendanceForm.axaml) | `x:DataType` Form | Course, `CalendarDatePicker`, 3টি `cm-choice-btn` (`Present`/`Absent`/`Late`), Remarks ও auto-update warning |

*পাশাপাশি Phase 03 ও 05-এর `PageContainer`, `SectionHeader`, `SummaryCard`, `StatusBadge`, `FormField`, `SearchField`, `EmptyState`, `LoadingState`, `FeedbackBanner`, এবং `ConfirmationDialog` সরাসরি পুনর্ব্যবহার করা হয়েছে।*

---

## 2. Custom Theme Styles Added ([AppStyles.axaml](../../CampusMate/Styles/AppStyles.axaml))

- **`Button.cm-choice-btn` (`active-success`, `active-warning`, `active-danger`):**
  Attendance status ও ফর্ম সিলেক্টর বাটনগুলো উভয় থিমেই সক্রিয় অবস্থায় উচ্চ-কনট্রাস্ট সলিড অ্যাকসেন্ট (`ChoiceSuccessActiveBgBrush`, `ChoiceWarningActiveBgBrush`, `ChoiceDangerActiveBgBrush`) ও hover হাইলাইট দেখায় (`Present` সবুজ, `Absent` লাল, `Late` হলুদ)।
- **`TimePicker.cm-time` ও `CalendarDatePicker.cm-date`:** পূর্ণ প্রস্থ (`HorizontalAlignment="Stretch"`) রেখে ডেক্সটপ ফর্ম গ্রিডে সারিবদ্ধ থাকে।

---

## 3. Horizontal Course Name Wrapping Bug Caught via Visual Inspection

- **সমস্যা:** প্রথমবার `dashboard-light.png` এবং `dashboard-dark.png` রেন্ডার করে দেখা যায়, Dashboard-এর অর্ধেক প্রস্থের কলামে `<StackPanel Orientation="Horizontal">` ব্যবহার করার কারণে `"Database Management Systems"` ডান পাশের সময় (`11:00 AM – 12:30 PM`) ও শতকরা ব্যাজের (`50%`) ওপর চড়ে যাচ্ছে!
- **সমাধান:** `ScheduleCard.axaml`, `AttendanceSummaryCard.axaml`, এবং `DashboardView.axaml`-এ কোর্স কোড ও নামের কন্টেইনার `<StackPanel Orientation="Horizontal">` থেকে **`<Grid ColumnDefinitions="Auto,*" ColumnSpacing="8">`** করা হয়েছে ও নামের `TextBlock`-এ `TextWrapping="Wrap"` দেওয়া হয়েছে — ফলে উভয় থিমেই কোনো টেক্সট ওভারল্যাপ হয় না।
- **Obsolescence Cleanliness:** `CalendarDatePicker`-এ Avalonia 12 warning (`Watermark` obsolete -> `PlaceholderText="Filter date"`) ঠিক করে build আবার `0 Warning(s)` করা হয়েছে।

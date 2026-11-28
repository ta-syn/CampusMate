# 05 — Reusable UI Components Explained (CampusMate)

Phase 03-এর ডিজাইন সিস্টেম এবং `EmptyState`, `LoadingState`, `FormField`, `SearchField`, `SectionHeader`, `StatusBadge`, `PageContainer` অক্ষত রেখে Phase 05-এ **৬টি নতুন মডুলার কম্পোনেন্ট** যুক্ত করা হয়েছে।

---

## 1. Components Inventory (`CampusMate/Views/Components/`)

| Component | Pattern | Purpose & Key Properties |
|---|---|---|
| [FeedbackBanner.axaml](../../CampusMate/Views/Components/FeedbackBanner.axaml) | `StyledProperty` | Success/Error/Warning ব্যানার (`Message`, `Tone`, `DismissCommand`) |
| [ConfirmationDialog.axaml](../../CampusMate/Views/Components/ConfirmationDialog.axaml) | `StyledProperty` | Delete-এর আগে নিরাপদ মডাল (`IsOpen`, `IsBusy`, `Title`, `Message`, `WarningNote`, `ConfirmCommand`, `CancelCommand`) |
| [StudentProfileCard.axaml](../../CampusMate/Views/Components/StudentProfileCard.axaml) | `StyledProperty` | Active স্টুডেন্টের কার্ড, initials badge, মেটাডাটা টেবিল, Edit/Delete অ্যাকশন |
| [StudentProfileForm.axaml](../../CampusMate/Views/Components/StudentProfileForm.axaml) | `x:DataType` Form | Create/Edit স্টুডেন্ট ফর্ম — ৬টি `<components:FormField>` ও `TabIndex` |
| [CourseCard.axaml](../../CampusMate/Views/Components/CourseCard.axaml) | `StyledProperty` | প্রতি কোর্সের কোড, ক্রেডিট, ইনস্ট্রাক্টর, বিবরণ, Timestamps ও Edit/Delete |
| [CourseForm.axaml](../../CampusMate/Views/Components/CourseForm.axaml) | `x:DataType` Form | Create/Edit কোর্স ফর্ম — Required `*`, `CreditHours`, multiline `Description` |

---

## 2. Two Component Styles & Why Both Are Used

1. **`StyledProperty` Display Components (`FeedbackBanner`, `ConfirmationDialog`, `StudentProfileCard`, `CourseCard`):**
   একটি `UserControl`-এর বাইরে থেকে যেকোনো প্রপার্টি বা কমান্ড পাস করা যায়, তাই একই কার্ড বা কনফার্মেশন মডাল একাধিক View-তে পুনর্ব্যবহার করা সহজ।
2. **Typed Form Partials (`StudentProfileForm`, `CourseForm`):**
   ফর্মগুলোতে অনেক `Mode=TwoWay` টেক্সট বক্স ও ফিল্ড-নির্দিষ্ট `ErrorMessage` বাইন্ডিং থাকে। এখানে `x:DataType="vm:ProfileViewModel"` বা `x:DataType="vm:CoursesViewModel"` ব্যবহার করায় `View.axaml` থেকে সরাসরি ফর্ম অংশটুকু পরিষ্কারভাবে আলাদা রাখা যায় এবং Avalonia compiled bindings `0 Warning`-এ পাস হয়।

---

## 3. Important Avalonia Pitfall Fixed During Visual Inspection

শুরুতে `ConfirmationDialog.axaml`-এ `<UserControl IsVisible="{Binding IsOpen, RelativeSource={RelativeSource AncestorType=local:ConfirmationDialog}}">` লেখা হয়েছিল — এতে `RelativeSource AncestorType` নিজের ওপর নয় বরং প্যারেন্টের দিকে খোঁজে বলে ডায়ালগটি সবসময় দৃশ্যমান (`true`) থেকে যাচ্ছিল।
**সমাধান:**
- [ConfirmationDialog.axaml](../../CampusMate/Views/Components/ConfirmationDialog.axaml)-এ inner `<Border x:Name="BackdropRoot">` এর ওপর `IsVisible` বাইন্ড করা হয়েছে এবং [ConfirmationDialog.axaml.cs](../../CampusMate/Views/Components/ConfirmationDialog.axaml.cs)-এ `OnPropertyChanged` থেকে `IsVisible = IsOpen; IsHitTestVisible = IsOpen;` আপডেট করা হয়েছে — যাতে বন্ধ অবস্থায় মডালটি কোনো ক্লিকও ব্লক না করে।

---

## 4. Theme & Accessibility Compliance

- সব রঙ আসে `Tokens.axaml` (`SurfaceBrush`, `PrimaryBrush`, `DangerSoftBrush`, `WarningSoftBrush`) থেকে এবং নতুন আইকন (`IconPlus`, `IconEdit`, `IconTrash`, `IconClose`, `IconWarning`, `IconRefresh`) Pure `StreamGeometry` vector হিসেবে [Icons.axaml](../../CampusMate/Styles/Icons.axaml)-এ যোগ হয়েছে।
- নতুন `Button.danger-btn` ও `Button.ghost-btn` ([AppStyles.axaml](../../CampusMate/Styles/AppStyles.axaml)) Light ও Dark উভয় থিমে `:pointerover` এবং `:focus-visible` বর্ডার দেখায়, আর প্রতিটি বাটন ও ইনপুটে `AutomationProperties.Name` যুক্ত আছে।

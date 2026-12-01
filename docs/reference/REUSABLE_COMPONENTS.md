# Reusable UI Components Guide — CampusMate

এই গাইডে **CampusMate Phase 03**-এ তৈরি প্রতিটি reusable UI component ও style-এর দায়িত্ব, অবস্থান, properties, ব্যবহারের উদাহরণ এবং কীভাবে অন্য পেজে পুনঃব্যবহার (reuse) করতে হয় তা **English + বাংলা**-তে দেওয়া হলো।

---

## Components Inventory (`CampusMate/Views/Components/` & `Styles/AppStyles.axaml`)

### 1. `SummaryCard`
- **File Location:** `CampusMate/Views/Components/SummaryCard.axaml` (+ `.cs`)
- **Purpose:** Dashboard ও ভবিষ্যতের summary হেডারে KPI মেট্রিক (যেমন `Total Courses: 5`) দেখানো।
- **Properties:** `Title`, `Value`, `Caption`, `IconKey` (`"IconCourses"`), `Tone` (`SemanticTone`)।
- **Styling:** `Border.cm-card` + semantic `metric-icon-box` (`tone-primary`, `tone-success`, `tone-warning`, `tone-accent`, `tone-danger`) যা `{DynamicResource}` ব্যবহার করে।
- **Reuse Example (যেমন ভবিষ্যতের Courses পেজে):**
  ```xml
  <components:SummaryCard Title="Total Credits"
                          Value="18.0"
                          Caption="5 active courses"
                          IconKey="IconCourses"
                          Tone="Primary" />
  ```

### 2. `SectionHeader`
- **File Location:** `CampusMate/Views/Components/SectionHeader.axaml` (+ `.cs`)
- **Purpose:** প্রতিটি কার্ড বা সেকশনের ওপরে uniform title, optional subtitle, এবং optional ডানপাশের `StatusBadge` দেখানো।
- **Properties:** `Title`, `Subtitle`, `BadgeText`, `BadgeTone`।
- **Reuse Example:**
  ```xml
  <components:SectionHeader Title="Enrolled Courses"
                            Subtitle="Fall 2026 Semester"
                            BadgeText="5 Active"
                            BadgeTone="Success" />
  ```

### 3. `StatusBadge`
- **File Location:** `CampusMate/Views/Components/StatusBadge.axaml` (+ `.cs`)
- **Purpose:** Task, Attendance বা Planned অবস্থা বোঝানোর pill badge।
- **Accessibility:** `ShowDot="True"` দিলে রঙের পাশাপাশি একটি dot indicator দেখায় যাতে শুধু রঙের ওপর নির্ভর না করতে হয়।
- **Properties:** `Text`, `Tone` (`Neutral`, `Primary`, `Accent`, `Success`, `Warning`, `Danger`), `ShowDot`।
- **Reuse Example:** `<components:StatusBadge Text="Due Soon" Tone="Warning" />`

### 4. `AppHeader`, `ThemeSwitcher` & `ColorThemePicker`
- **File Location:** `CampusMate/Views/Components/AppHeader.axaml` (+ `.cs`), `ThemeSwitcher.axaml` (+ `.cs`), এবং `ColorThemePicker.axaml` (+ `.cs`)
- **Purpose:** মূল shell-এর reusable top header — Active Page Title, Subtitle, live Cross-Module **Global search** (`GlobalSearchText` -> floating `MainWindow` overlay), shared 3-way segmented **`ThemeSwitcher` (`Light` | `Dark` | `Auto`)**, ১০-থিম ভিজ্যুয়াল সোয়াচ ফ্লাইআউট **`ColorThemePicker`**, Notification Bell ইনবক্স, Update ব্যাজ এবং Profile shortcut রাখে।
- **DataContext / Properties:** `AppHeader` ব্যবহার করে `MainViewModel` (`CurrentThemeMode`, `ColorThemeOptions`, `ActiveColorThemeName`, `ActiveColorThemeSeriesCode`, `ActivePrimarySwatchBrush`, `SelectColorThemeCommand`, `SetLightThemeCommand`, `SetDarkThemeCommand`, `SetSystemThemeCommand`); আর `ThemeSwitcher` ও `ColorThemePicker` উভয়ই `AuthView` এবং `AppHeader`-এ ব্যবহৃত হয় (এবং Settings-এ `ThemeSwitcher` + ১০টি `.cm-theme-card` কার্ড)।

### 5. `SearchField`
- **File Location:** `CampusMate/Views/Components/SearchField.axaml` (+ `.cs`)
- **Purpose:** Reusable search box (`IconSearch` + `TextBox` + accessible Clear `×` button + optional `PlannedBadge`)।
- **Properties:** `Placeholder`, `Text` (TwoWay), `IsSearchEnabled` (default `true`), `PlannedBadge`।
- **Live Usage (`v1.0.0`):** মূল Header (`AppHeader.axaml`) এবং সব মডিউল (`Courses`, `Attendance`, `Assignments`, `Exams`, `Notes`, `StudyPlanner`)-এ এখন সরাসরি SQLite `LIKE` ফিল্টারিং ও এক-ক্লিক Clear বাটন চালু আছে!

### 6. `EmptyState`
- **File Location:** `CampusMate/Views/Components/EmptyState.axaml` (+ `.cs`)
- **Purpose:** কোনো মডিউল এখনো তৈরি না হলে বা কোনো লিস্ট খালি থাকলে সুন্দর বার্তা দেখানো।
- **Properties:** `Title`, `Description`, `IconKey`, `BadgeText`।
- **Reuse:** `DashboardView.axaml`, `CoursesView.axaml`, `NotesView.axaml`, `StudyPlannerView.axaml` ও `SettingsView.axaml`-সহ সব মডিউলে ব্যবহৃত।

### 7. `LoadingState`
- **File Location:** `CampusMate/Views/Components/LoadingState.axaml` (+ `.cs`)
- **Purpose:** ভবিষ্যতে SQLite থেকে async ডাটা লোড হওয়ার সময় indeterminate progress bar দেখানো।
- **Properties:** `Title`, `Subtitle`।

### 8. `PageContainer`
- **File Location:** `CampusMate/Views/Components/PageContainer.cs` (ControlTemplate in `Styles/AppStyles.axaml`)
- **Purpose:** `ContentControl` ভিত্তিক wrapper যা প্রতিটি পেজে সমান `Padding="28,24,28,32"`, `MaxWidth="1040"` এবং vertical scrolling নিশ্চিত করে।
- **Reuse:** `<components:PageContainer> ...পেজের কন্টেন্ট... </components:PageContainer>`

### 9. `FormField`
- **File Location:** `CampusMate/Views/Components/FormField.cs` (ControlTemplate in `Styles/AppStyles.axaml`)
- **Purpose:** ভবিষ্যতের CRUD ফর্মের জন্য consistent `Label`, `*` required marker, input slot (`Content`), `HelperText` এবং লাল validation `ErrorMessage` দেখায়।
- **Reuse Example:**
  ```xml
  <components:FormField Label="Course Name" IsRequired="True" ErrorMessage="{Binding NameError}">
      <TextBox Classes="cm-input" Text="{Binding CourseName}" />
  </components:FormField>
  ```

### 10. `PrimaryButton`, `SecondaryButton` & `DangerButton` Styles (`Styles/AppStyles.axaml`)
- **Purpose:** আলাদা UserControl wrapper বানিয়ে অপ্রয়োজনীয় জটিলতা না বাড়িয়ে `Button.primary-btn`, `Button.secondary-btn`, `Button.danger-btn` ও `Button.ghost-btn` CSS-style ক্লাস দেওয়া হয়েছে — যাতে `<Button Classes="primary-btn" Command="..." Content="Save" />` লিখলেই কাজ করে!

---

## Phase 05–10 Profile & Module Components (`FeedbackBanner`, `StudentAvatar`, `Student` & `Courses`)
Phase 05–10-এ `FeedbackBanner` (`2s` পর সাকসেস নোটিফিকেশন স্বয়ংক্রিয়ভাবে মিলিয়ে যায়, কিন্তু এরর/সতর্কবার্তা পড়া ও সমাধানের জন্য থেকে যায়), `ConfirmationDialog`, `StudentAvatar` (ডিভাইস থেকে প্রোফাইল ছবি প্রদর্শন ও bitmap ডিস্পোজাল), `StudentProfileCard`, `StudentProfileForm`, `CourseCard` ও `CourseForm` যুক্ত হয়েছে — বিস্তারিত গাইড দেখুন [`05_UI_COMPONENTS_EXPLAINED.md`](../phase-05/05_UI_COMPONENTS_EXPLAINED.md)।

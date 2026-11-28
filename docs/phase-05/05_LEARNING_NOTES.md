# 05 — Beginner Learning Notes: MVVM + SQLite CRUD (CampusMate)

এই নোটে **Master Prompt 05 (Section 13)**-এ উল্লেখিত ১৮টি মূল সফটওয়্যার ইঞ্জিনিয়ারিং ধারণা CampusMate-এর প্রকৃত কোডের উদাহরণসহ **English + বাংলা**-তে বোঝানো হয়েছে।

---

### 1. What Is CRUD?
- **Create, Read, Update, Delete:** ডাটাবেসে নতুন তথ্য রাখা (`CreateCourseAsync`), খুঁজে বের করে দেখানো (`GetCoursesAsync`), পরিবর্তন করা (`UpdateCourseAsync`), এবং মুছে ফেলা (`DeleteCourseAsync`)।

### 2. What Is a ViewModel?
- View (`ProfileView.axaml`, `CoursesView.axaml`) ও Service-এর মাঝখানের C# ক্লাস (`ProfileViewModel`, `CoursesViewModel`), যা UI state (`IsLoading`, `IsFormOpen`), ইনপুট প্রপার্টি, ভ্যালিডেশন ও কমান্ড পরিচালনা করে।

### 3. What Is Data Binding?
- XAML ও ViewModel-এর প্রপার্টিকে সরাসরি জুড়ে দেওয়া। যেমন `Text="{Binding CourseCodeInput, Mode=TwoWay}"` লিখলে ইউজার টেক্সটবক্সে টাইপ করার সাথে ViewModel আপডেট হয় এবং ViewModel বদলালে UI সাথে সাথে আপডেট হয়।

### 4. What Is `ICommand`?
- UI বাটনে ক্লিক করার সাথে সরাসরি code-behind `Click` ইভেন্ট না লিখে ViewModel-এর কোনো মেথড যুক্ত করার স্ট্যান্ডার্ড .NET ইন্টারফেস (`Execute` ও `CanExecute`)।

### 5. What Is `RelayCommand` (`RelayCommand` & `AsyncRelayCommand`)?
- `CommunityToolkit.Mvvm`-এর তৈরি `ICommand` ইমপ্লিমেন্টেশন। আমাদের কোডে সিঙ্ক্রোনাস UI পরিবর্তনে `RelayCommand` (`BeginAddCourseCommand`) এবং অ্যাসিঙ্ক SQLite কাজে `AsyncRelayCommand` (`SaveCourseCommand`) ব্যবহার করা হয়েছে।

### 6. What Is `ObservableCollection<T>`?
- এমন একটি তালিকা যা আইটেম যোগ (`Add`) বা পরিষ্কার (`Clear`) করার সাথে সাথে UI-কে (`ItemsControl`) অটোমেটিক জানিয়ে দেয় — যেমন `CoursesViewModel.FilteredCourses` আপডেট করলেই নতুন `CourseCard` পর্দায় ভেসে ওঠে।

### 7. What Is `INotifyPropertyChanged`?
- ViewModel যখন কোনো প্রপার্টির মান বদলায় (`IsFormOpen = true`), তখন `BaseViewModel` (`ObservableObject`)-এর `SetProperty(...)` একটি ইভেন্ট পাঠায় যাতে Avalonia শুধু সেই নির্দিষ্ট UI অংশটুকু নতুন করে আঁকে।

### 8. What Is Dependency Injection?
- প্রতিটি ক্লাস নিজে `new CourseService(...)` তৈরি না করে কনস্ট্রাক্টরে `ICourseService` চায়; আর [ServiceRegistration.cs](../../CampusMate/Infrastructure/ServiceRegistration.cs) স্বয়ংক্রিয়ভাবে তা ইনজেক্ট করে দেয় — এতে টেস্টে আলাদা টেম্পোরারি ডাটাবেস পাস করা সহজ হয়।

### 9. What Is a Service Layer?
- বিজনেস নিয়ম ও SQLite অ্যাক্সেসের আলাদা স্তর (`StudentService`, `CourseService`)। ViewModel যেন ডাটাবেস বা `CampusMateDbContext` সম্পর্কে সরাসরি না জানে, সেজন্য সার্ভিস লেয়ার রাখা হয়।

### 10. What Is Form Validation?
- ভুল ডাটা ডাটাবেসে ঢোকার আগেই তা ধরা (যেমন খালি `CourseCode`, ভুল `Email`, বা `CreditHours = 0`) এবং ইউজারের লেখা ডাটা না মুছে প্রতিটি ফিল্ডের নিচে পরিষ্কার লাল এরর দেখানো ([AcademicValidators.CoursesAndSchedule.cs](../../CampusMate/Services/AcademicValidators.CoursesAndSchedule.cs) ও `AcademicValidators.*.cs`)।

### 11. What Is Asynchronous Programming (`async / await`)?
- SQLite পড়া বা লেখার সময় (`await _courseService.CreateCourseAsync(...)`) UI থ্রেডকে আটকে না রাখা — যাতে অ্যাপ সবসময় মসৃণভাবে ক্লিক ও স্ক্রল গ্রহণ করে।

### 12. What Is `SaveChangesAsync()`?
- EF Core-এর চূড়ান্ত সেভ মেথড। এটি ChangeTracker-এ জমে থাকা `Added`, `Modified`, বা `Deleted` পরিবর্তনগুলোকে আসল SQL (`INSERT`, `UPDATE`, `DELETE`) হিসেবে SQLite-এ সেভ করে।

### 13. What Is Entity Tracking?
- `FirstOrDefaultAsync(...)` (`AsNoTracking` ছাড়া) কোনো `Course` লোড করলে EF Core সেটি নজরদারিতে রাখে। ফলে আপনি `existing.CourseName = "New Name"` করে `SaveChangesAsync()` দিলেই কেবল ওই কলামটি আপডেট হয়। আর শুধু পড়ার তালিকা দেখানোর সময় আমরা দ্রুততার জন্য `.AsNoTracking()` দিই।

### 14. What Is a Foreign-Key Constraint?
- দুই টেবিলের সংযোগ রক্ষার নিয়ম (`Assignments.CourseId -> Courses.Id`)। কোনো কোর্সে অ্যাসাইনমেন্ট থাকলে `DeleteBehavior.Restrict` সেই কোর্স ডিলিট করা আটকে দিয়ে একাডেমিক রেকর্ড রক্ষা করে।

### 15. What Is a Unique Constraint?
- একই `StudentId`, `Email` বা `CourseCode` যেন দুবার তৈরি না হয় তা নিশ্চিত করা — `StudentService` ও `CourseService`-এ case-insensitive চেক এবং SQLite-এ `UNIQUE` ইনডেক্স উভয় স্তরেই এটি চালু আছে।

### 16. What Is a Confirmation Dialog?
- Delete-এর মতো অপরিবর্তনীয় কাজের আগে `<components:ConfirmationDialog />` দেখিয়ে `"Cancel"` / `"Delete Course"` নিশ্চিত করে নেওয়া, যাতে ভুল ক্লিকে প্রোফাইল বা কোর্স মুছে না যায়।

### 17. What Is Search and Filtering?
- `EF.Functions.Like` দিয়ে একাধিক কলামে আংশিক ম্যাচ খোঁজা (`SearchText`) এবং `Where` + `OrderBy` দিয়ে `CreditHours` ফিল্টার ও ৪ ধরনের সর্টিং চালানো।

### 18. Difference Between Create and Update
- **Create:** `_editingCourseId` `null` থাকে; `context.Courses.Add(...)` দিয়ে নতুন সারি যোগ হয় এবং নতুন `Id`, `CreatedAt`, `UpdatedAt` পায়।
- **Update:** বিদ্যমান `_editingCourseId` ধরে DB থেকে row এনে প্রপার্টি বদলানো হয়, `CreatedAt` অপরিবর্তিত থাকে, এবং শুধু `UpdatedAt` বদলে `UPDATE` SQL চলে।

---

## Step-by-Step Execution Flow: User Clicks "Add Course"

1. ইউজার `CoursesView`-এ **Add Course** চাপলে `BeginAddCourseCommand` ফর্ম খালি করে ওপেন করে (`IsFormOpen = true`)।
2. ইউজার কোড (`CSE 3101`), নাম, ক্রেডিট (`3.0`), ইনস্ট্রাক্টর ও বিবরণ টাইপ করেন -> `TwoWay` বাইন্ডিং ViewModel আপডেট করে।
3. **Add Course** সাবমিট বাটনে চাপলে `SaveCourseCommand` (`SaveCourseAsync`) চলে।
4. `CoursesViewModel` প্রথমে `AcademicValidators.ValidateCourseForm(...)` চালায়; ভুল পেলে ইনপুট অক্ষত রেখে inline error দেখায়।
5. সঠিক হলে `IsSaving = true` করে `_courseService.CreateCourseAsync(input)` কল করে।
6. `CourseService` পুনরায় validate + case-insensitive unique check করে `context.Courses.Add(course)` এবং `await context.SaveChangesAsync()` চালায়।
7. SQLite-এ ডাটা সেভ হলে ViewModel `RefreshCourseCollectionAsync()` দিয়ে লিস্ট ও মোট ক্রেডিট আপডেট করে, ফর্ম বন্ধ করে, এবং সবুজ সাফল্য ব্যানার (`FeedbackBanner`) দেখায়।

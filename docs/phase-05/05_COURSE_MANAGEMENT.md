# 05 — Course Management (CampusMate)

এই ডকুমেন্টে **Phase 05 Course Management** মডিউলের সম্পূর্ণ ডিজাইন, CRUD প্রবাহ, Search/Filter/Sort ফিচার এবং অন্যান্য একাডেমিক টেবিলের (`ClassSchedules`, `Attendances`, `Assignments`, `Exams`, `Notes`) সাথে সম্পর্ক সুরক্ষার কৌশল **English + বাংলা**-তে বোঝানো হয়েছে।

---

## 1. Module Files & Responsibilities

| Component | Exact Path | Role (কাজ) |
|---|---|---|
| Input & Enum Models | [AcademicInputs.cs](../../CampusMate/Models/AcademicInputs.cs) | `CourseInput`, `CourseCreditFilter`, `CourseSortOption` |
| UI Projection Model | [CourseListItem.cs](../../CampusMate/Models/CourseListItem.cs) | `Course` wrapper (`"3 Credits"`, instructor fallback, timestamps) ও `SelectionOption<T>` |
| Service Contract | [ICourseService.cs](../../CampusMate/Services/ICourseService.cs) | CRUD, count, restricted-record count ও query মেথডসমূহ |
| SQLite Service | [CourseService.cs](../../CampusMate/Services/CourseService.cs) | `Course` CRUD, case-insensitive `CourseCode` চেক ও FK সুরক্ষা |
| ViewModel | [CoursesViewModel.cs](../../CampusMate/ViewModels/CoursesViewModel.cs) | ফর্ম স্টেট, search/filter/sort, counts, validation ও confirmation |
| Page View | [CoursesView.axaml](../../CampusMate/Views/Courses/CoursesView.axaml) | Header badges, Toolbar, Form, Empty/No-Result states, List ও Confirmation |
| Card Component | [CourseCard.axaml](../../CampusMate/Views/Components/CourseCard.axaml) | প্রতি কোর্সের কোড, ক্রেডিট, ইনস্ট্রাক্টর, বিবরণ এবং Edit/Delete অ্যাকশন |
| Form Component | [CourseForm.axaml](../../CampusMate/Views/Components/CourseForm.axaml) | Add / Edit ফর্ম (`CourseCode`, `CourseName`, `CreditHours`, `InstructorName`, `Description`) |

---

## 2. CRUD & Integrity Rules Implemented

1. **Create (`Add Course`):**
   - `CourseCode` (`3–24`, ন্যূনতম ২টি অক্ষর ও ৩টি অক্ষর/সংখ্যা), `CourseName` (`3–140`), `CreditHours` (`0.5` থেকে `10.0` — `MinCreditHours = 0.5`), optional `InstructorName` & `Description` ভ্যালিডেট করে।
   - `"cse 3101"` এবং `"CSE 3101"` — দুই ক্ষেত্রেই **case-insensitive** ডুপ্লিকেট কোড আটকায়।
2. **Read (`LoadCoursesAsync` / `GetCoursesAsync`):**
   - SQLite থেকে `AsNoTracking()`-এ সব কোর্স আনে, মোট কোর্সের সংখ্যা (`CourseCountBadgeText`) এবং মোট ক্রেডিট (`TotalCreditsSummary`) হিসাব করে।
3. **Update (`Edit Course`):**
   - নির্বাচিত `CourseListItem` থেকে ফর্ম prefill করে (`_editingCourseId = item.Id`), `UpdatedAt = DateTime.UtcNow` করে এবং `CreatedAt` অক্ষত রাখে।
4. **Delete (`RequestDeleteCourseAsync` -> `ConfirmDeleteAsync`):**
   - প্রথমেই `GetRestrictedRelatedRecordCountAsync` চেক করে ডায়ালগে সতর্কবার্তা দেখায়।
   - কোর্সের সাথে `ClassSchedule`, `Attendance`, `Assignment`, বা `Exam` যুক্ত থাকলে **`DeleteBehavior.Restrict`** অনুযায়ী ডিলিট আটকে দিয়ে বিস্তারিত কারণ (`"Cannot delete 'CSE 3101' because it has 1 assignment(s)..."`) দেখায়।
   - কেবল `Note` যুক্ত থাকলে (`DeleteBehavior.SetNull`) কোর্স ডিলিট করে নোটটি `CourseId = null` রেখে বাঁচিয়ে দেয়।

---

## 3. Visual Previews (Light & Dark Themes)

### Light Theme — Courses List
![Courses Light Theme](../screenshots/courses-light.png)

### Dark Theme — Courses List
![Courses Dark Theme](../screenshots/courses-dark.png)

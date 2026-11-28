# 05 — Testing & Verification Report (Student & Course Management — English + বাংলা)

> **Phase 05 টেস্টিং, বিচ্ছিন্ন ডাটাবেস ও স্কিয়া UI ভেরিফিকেশন রিপোর্ট**  
> Documents the automated test suite (`45 / 45` passing at the Phase 05 milestone), isolated temporary SQLite testing strategy, Skia PNG screenshot checks, and manual checklist boundary in English + বাংলা।  
> *(বাংলা সারসংক্ষেপ: Phase 05-এ প্রোফাইল ও কোর্স মডিউলের ৪৫টি অটোমেটেড টেস্ট পাস, `ConfirmationDialog` ও `FormField` ক্লিক/র‍্যাপিং ফিক্স এবং মূল ডাটাবেসে `০` রো অক্ষত থাকার পূর্ণ প্রমাণ এখানে রয়েছে।)*

---

## 1. Automated Verification Summary (`45 / 45` Passing at Phase 05 Milestone)

- **Automated Test Execution (`dotnet test CampusMate.sln`):** **`45 Passing, 0 Failed, 0 Skipped`**:
  - **8 New Phase 05 Integration Tests:** [StudentProfileManagementTests.cs](../../CampusMate.Tests/StudentProfileManagementTests.cs) (`4`) & [CourseManagementTests.cs](../../CampusMate.Tests/CourseManagementTests.cs) (`4`).
  - **31 Existing UI / Navigation / DI Tests (Phases 01–03):** Updated to pass isolated temp SQLite files inside `Path.GetTempPath()/CampusMateTests/` so real AppData `~/Library/Application Support/CampusMate/campusmate.db` stays completely safe.
  - **6 Existing SQLite Foundation Tests (Phase 04):** [DatabaseTests.cs](../../CampusMate.Tests/DatabaseTests.cs).
- **Build Health:** `0 Warning(s), 0 Error(s)` in Debug & Release.
- **Headless Skia Visual Audit:** `HeadlessUiRenderTests` generated real Light/Dark frames ([profile-light.png](../screenshots/profile-light.png), [profile-form-light.png](../screenshots/profile-form-light.png), [courses-light.png](../screenshots/courses-light.png), [courses-dark.png](../screenshots/courses-dark.png), [course-form-dark.png](../screenshots/course-form-dark.png)) + `920 × 600` resize — catching & fixing 3 visual defects (`ConfirmationDialog` click blocking, Sort dropdown truncation, & `FormField` horizontal error wrapping)! *(বাংলা: স্ক্রিনশট দেখে ডায়ালগ ও লাল এরর টেক্সটের ৩টি UI ত্রুটি সাথে সাথেই সমাধান করা হয়েছে।)*

---

## 2. Test Coverage Matrix (টেস্টের বিস্তারিত বিবরণ)

### Student Profile Tests ([StudentProfileManagementTests.cs](../../CampusMate.Tests/StudentProfileManagementTests.cs))
- `StudentService_CreateRetrieveUpdateDelete_PersistsInSqlite`: Create -> reopen `DbContext` -> Update -> Delete -> empty verification. *(তৈরি, আপডেট ও রিস্টার্ট যাচাই।)*
- `StudentService_PreventsDuplicateActiveProfiles_AndValidatesInputs`: Checks whitespace names, short IDs, bad emails, blank Department/Semester, and second-profile blocking. *(একক প্রোফাইল ও ইনপুট যাচাই।)*
- `StudentService_UpdateRejectsConflictingStudentIdOrEmail`: Enforces case-insensitive uniqueness via `InputValidationException`. *(ডুপ্লিকেট আইডি/ইমেইল রোধ।)*
- `ProfileViewModel_ManagesStatesValidationAndConfirmationFlow`: Verifies empty state, validation preserving typed drafts, Cancel retaining profile, and Confirm Delete cleanup. *(ক্যান্সেল ও ডিলিট প্রবাহ।)*

### Course Management Tests ([CourseManagementTests.cs](../../CampusMate.Tests/CourseManagementTests.cs))
- `CourseService_CrudAndDuplicateCodeValidation_WorksEndToEnd`: Duplicate `"cse 3101"` block, `0` credit block, `CreatedAt` preservation & fresh `DbContext` reload. *(কোর্স কোড ও ক্রেডিট যাচাই।)*
- `CourseService_SearchFilterAndSort_ReturnExpectedResults`: Partial search across Code/Name/Instructor, `FourOrMore` filter & sorts. *(সার্চ, ফিল্টার ও সর্টিং।)*
- `CourseService_DeleteRestrictsCoursesWithRelatedAcademicRecords_AndPreservesNotes`: Verifies `Restrict` (`DatabaseErrorKind.ForeignKeyConstraint`) vs `SetNull` note survival! *(`Restrict` বনাম `SetNull` প্রমাণ।)*
- `CoursesViewModel_EndToEndStatesValidationSearchAndDeletion_WorkCleanly`: Full ViewModel CRUD + `ClearFilters` + delete confirmation flow. *(সম্পূর্ণ ViewModel পরীক্ষা।)*

---

## 3. Verification Distinction Table (যা স্বয়ংক্রিয় বনাম যা হাতে বাকি)

| Workflow Item (পরীক্ষার বিষয়) | Service / VM Verified | Skia PNG Rendered | Live Interactive Mouse Click |
|---|---|---|---|
| Student Profile: Empty, Create, Persist, Edit, Validate, Delete | Yes | Yes (`profile-light.png`) | Pending user manual click-through |
| Courses: Add, Duplicate Code, Invalid Credit, Search/Filter/Sort & FK Protect | Yes | Yes (`courses-light.png`, `courses-dark.png`) | Pending user manual click-through |
| Desktop Binary Startup (`campusmate.db` WAL Init) | — | — | Verified clean launch (`0` stderr bytes) |

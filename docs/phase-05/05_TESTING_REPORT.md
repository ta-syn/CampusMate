# 05 — Testing & Verification Report (CampusMate)

এই ডকুমেন্টে **Phase 05 Student & Course Management**-এর অটোমেটেড টেস্ট স্যুট, বিচ্ছিন্ন টেস্ট ডাটাবেস কৌশল, হেডলেস UI ভেরিফিকেশন এবং সেকশন ১৭ ম্যানুয়াল টেস্ট চেকলিস্ট **English + বাংলা**-তে সংকলিত হয়েছে।

---

## 1. Automated Verification Summary

- **Total Automated Tests:** **45 Passing, 0 Failed, 0 Skipped** (`dotnet test CampusMate.sln`).
  - **8 New Phase 05 Tests** across [StudentProfileManagementTests.cs](../CampusMate.Tests/StudentProfileManagementTests.cs) (`4`) ও [CourseManagementTests.cs](../CampusMate.Tests/CourseManagementTests.cs) (`4`)
  - **31 Existing Phase 01–03 UI/MVVM/Navigation/DI Tests** (including `Theory` cases; updated to isolate temp DB paths into `Path.GetTempPath()/CampusMateTests/` so real user data at `~/Library/Application Support/CampusMate/campusmate.db` is never touched)
  - **6 Existing Phase 04 SQLite Foundation Tests** ([DatabaseTests.cs](../CampusMate.Tests/DatabaseTests.cs))
- **Build Cleanliness:** `0 Warning(s), 0 Error(s)` in both Debug and Release configurations.
- **Headless Visual UI Check:** `HeadlessUiRenderTests` rendered active Student Profile, Edit Profile Form, Courses lists, and Course Form validation error states across Light & Dark themes ([profile-light.png](./screenshots/profile-light.png), [profile-form-light.png](./screenshots/profile-form-light.png), [courses-light.png](./screenshots/courses-light.png), [courses-dark.png](./screenshots/courses-dark.png), [course-form-dark.png](./screenshots/course-form-dark.png)), plus `920×600` MacBook minimum resize. Visual inspection caught & fixed three UI bugs (`ConfirmationDialog` initial backdrop visibility, Sort ComboBox width truncation, and `FormField` error-text horizontal `StackPanel` wrapping).

---

## 2. Test Coverage Matrix

### Student Profile Tests ([StudentProfileManagementTests.cs](../CampusMate.Tests/StudentProfileManagementTests.cs))
- `StudentService_CreateRetrieveUpdateDelete_PersistsInSqlite`: Create -> reopen `DbContext` persistence check -> Update -> Delete -> empty check.
- `StudentService_PreventsDuplicateActiveProfiles_AndValidatesInputs`: Whitespace name, short Student ID, invalid email, blank Department/Semester validation errors + blocking second concurrent profile.
- `StudentService_UpdateRejectsConflictingStudentIdOrEmail`: Verifies case-insensitive unique `StudentId` & `Email` conflict rejection (`InputValidationException` field errors) during updates.
- `ProfileViewModel_ManagesStatesValidationAndConfirmationFlow`: Empty state -> create -> validation error preserving entered inputs -> save -> confirmation dialog cancel preserves profile -> confirmed delete restores empty state.

### Course Management Tests ([CourseManagementTests.cs](../CampusMate.Tests/CourseManagementTests.cs))
- `CourseService_CrudAndDuplicateCodeValidation_WorksEndToEnd`: Create, Read All, Read by ID, case-insensitive duplicate `CourseCode` blocking (`"cse 3101"`), invalid `CreditHours` (`0`), Update preserving `CreatedAt` & persistence across fresh `DbContext`, Delete.
- `CourseService_SearchFilterAndSort_ReturnExpectedResults`: Partial case-insensitive search by code, name, instructor; empty search results; `CreditHours` filter (`FourOrMore`); sorting (`CourseName`, `CreditHours`, `RecentlyAdded`).
- `CourseService_DeleteRestrictsCoursesWithRelatedAcademicRecords_AndPreservesNotes`: Blocks deleting course linked to `Assignment` with `DatabaseErrorKind.ForeignKeyConstraint`; cleanly deletes course with linked `Note` while preserving the `Note` (`CourseId = null`).
- `CoursesViewModel_EndToEndStatesValidationSearchAndDeletion_WorkCleanly`: Empty state -> invalid `CreditHours` preserving form text -> valid create -> search no-match -> `ClearFilters` -> edit mode update -> confirmation dialog delete.

---

## 3. Manual Testing Checklist (Section 17 Scope Status)

অটোমেটেড হেডলেস UI ও সার্ভিস টেস্টের মাধ্যমে নিচের ফ্লোগুলো কোড ও রেন্ডার পর্যায়ে যাচাই করা হয়েছে, আর আসল macOS ডেস্কটপ উইন্ডোতে মাউস-ক্লিক ইন্টারঅ্যাকশন ইউজারের চূড়ান্ত ম্যানুয়াল চেকের জন্য প্রস্তুত:

| Workflow Item | Automated Service/VM Verified | Automated Headless UI Verified | Live Interactive Click Verified |
|---|---|---|---|
| Student Profile: Empty state, Create, Persistence, Edit, Validation, Delete confirmation | Yes | Rendered Light (`profile-light.png`) | Pending user manual click-through |
| Courses: Empty state, Add, Duplicate code, Invalid credit, Search, Filter, Sort, Edit, Delete & FK protect | Yes | Rendered Light & Dark (`courses-light.png`, `courses-dark.png`) | Pending user manual click-through |
| Live desktop binary startup (`~/Library/Application Support/CampusMate/campusmate.db` WAL init) | N/A | N/A | Verified clean launch & exit (`0` stderr bytes) |

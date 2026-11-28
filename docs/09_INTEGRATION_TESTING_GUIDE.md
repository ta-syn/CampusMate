# 09 — Integration Testing Guide (ViewModel -> Service -> EF Core -> SQLite)

CampusMate integration tests verify all layers working together against genuine local SQLite files configured via `ServiceRegistration.ConfigureServices(services, tempDbPath)`.

---

## 1. Cross-Layer Scope Covered

| Integration Suite | Layers Verified | Relationships Checked |
|---|---|---|
| [StudentProfileManagementTests.cs](../CampusMate.Tests/StudentProfileManagementTests.cs) | `ProfileViewModel` -> `StudentService` -> SQLite `Students` | Single active profile rule, duplicate email/ID rejection |
| [CourseManagementTests.cs](../CampusMate.Tests/CourseManagementTests.cs) | `CoursesViewModel` -> `CourseService` -> SQLite `Courses` | Case-insensitive `CourseCode` uniqueness, FK delete checks |
| [ClassRoutineTests.cs](../CampusMate.Tests/ClassRoutineTests.cs) | `RoutineViewModel` -> `ClassRoutineService` -> SQLite | `Course -> ClassSchedules` (`Restrict`), edit-self conflict exclusion |
| [AttendanceManagementTests.cs](../CampusMate.Tests/AttendanceManagementTests.cs) | `AttendanceViewModel` -> `AttendanceService` -> SQLite | `(CourseId, ClassDate)` unique index, auto-update lookup |
| [AssignmentManagementTests.cs](../CampusMate.Tests/AssignmentManagementTests.cs) | `AssignmentsViewModel` -> `AssignmentService` -> SQLite | `Course -> Assignments` (`Restrict`), quick submit, detail card |
| [ExamManagementTests.cs](../CampusMate.Tests/ExamManagementTests.cs) | `ExamsViewModel` -> `ExamService` -> SQLite | `Course -> Exams` (`Restrict`), upcoming vs historical dates |
| [NotesManagementTests.cs](../CampusMate.Tests/NotesManagementTests.cs) | `NotesViewModel` -> `NoteService` -> SQLite | Optional `CourseId` (`SetNull` keeps note on course delete), pinning, dirty guard |
| [StudyPlannerTests.cs](../CampusMate.Tests/StudyPlannerTests.cs) | `StudyPlannerViewModel` -> `StudyPlannerService` -> SQLite | Weekly Mon–Sun board, `TodayTasks`, completion toggling |
| [ThemeAndDashboardTests.cs](../CampusMate.Tests/ThemeAndDashboardTests.cs) | `DashboardViewModel` -> `DashboardService` -> all 8 services | All 8 KPI cards reflecting creates/completes/deletes |
| [QualityAssuranceTests.cs](../CampusMate.Tests/QualityAssuranceTests.cs) | Full multi-session container restart & regression cases | Session 1 -> SQLite -> brand-new `ServiceProvider` Session 2 |

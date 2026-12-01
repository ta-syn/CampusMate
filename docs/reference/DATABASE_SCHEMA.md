# Database Schema Blueprint — CampusMate (Phase 04)

এই ডকুমেন্টে **CampusMate**-এর SQLite ডাটাবেস স্কিমা (৮টি টেবিল, Primary Key, Foreign Key, Data Types, Nullability, Constraints, Unique Indexes এবং Delete Behavior) কোড লেখার আগে নকশা হিসেবে নির্ধারণ করা হয়েছে (**English + বাংলা**)।

---

## 1. Design Principles (ডিজাইনের মূল নীতি)
1. **No Calculated Columns Stored:** যেমন প্রতিটি কোর্সের Attendance Percentage বা Total Assignments ডাটাবেসে আলাদা কলামে সেভ করা হবে না — কারণ সেগুলো `Attendances` এবং `Assignments` টেবিল থেকে সরাসরি গণনা (`LINQ Count / Average`) করা যায়; এতে ডাটা অসামঞ্জস্য (stale data) হওয়ার ঝুঁকি থাকে না।
2. **Human-Readable Enums:** SQLite-এ enum মানগুলো (`Present`, `Midterm`, `High`, `Monday`) `TEXT` হিসেবে সংরক্ষণ করা হবে (`.HasConversion<string>()`) যাতে `sqlite3` দিয়ে দেখলে সহজে বোঝা যায়।
3. **UTC Timestamps:** `CreatedAt` এবং `UpdatedAt` সর্বদা `DateTime.UtcNow` (UTC) হিসেবে সংরক্ষিত হবে।
4. **Data Protection:** `Course` মুছে ফেলতে চাইলে linked academic records থাকলে `DeleteBehavior.Restrict` তা আটকে দেবে; কেবল ঐচ্ছিক `Note.CourseId` ক্ষেত্রে `DeleteBehavior.SetNull` দিয়ে নোট অক্ষত রাখা হবে।

---

## 2. Entity-Relationship Diagram (Mermaid)

```mermaid
erDiagram
    STUDENTS {
        int Id PK
        string FullName
        string StudentId UK
        string Email UK
        string Department
        string University
        string Semester
        string PasswordHash
        string PasswordSalt
        datetime CreatedAt
        datetime UpdatedAt
    }

    COURSES {
        int Id PK
        string CourseCode UK
        string CourseName
        double CreditHours
        string InstructorName
        string Description
        datetime CreatedAt
        datetime UpdatedAt
    }

    CLASS_SCHEDULES {
        int Id PK
        int CourseId FK
        string DayOfWeek
        time StartTime
        time EndTime
        string Room
        datetime CreatedAt
    }

    ATTENDANCES {
        int Id PK
        int CourseId FK
        date ClassDate
        string Status
        string Remarks
        datetime CreatedAt
    }

    ASSIGNMENTS {
        int Id PK
        int CourseId FK
        string Title
        string Description
        datetime DueDate
        string Status
        string Priority
        datetime CreatedAt
        datetime UpdatedAt
    }

    EXAMS {
        int Id PK
        int CourseId FK
        string Title
        datetime ExamDate
        string ExamType
        string Location
        string Notes
        datetime CreatedAt
    }

    NOTES {
        int Id PK
        int CourseId FK
        string Title
        string Content
        bool IsPinned
        datetime CreatedAt
        datetime UpdatedAt
    }

    STUDY_TASKS {
        int Id PK
        string Title
        string Description
        datetime DueDate
        string Priority
        bool IsCompleted
        datetime CreatedAt
        datetime UpdatedAt
    }

    COURSES ||--o{ CLASS_SCHEDULES : "has schedules (Restrict)"
    COURSES ||--o{ ATTENDANCES : "tracks attendance (Restrict)"
    COURSES ||--o{ ASSIGNMENTS : "has assignments (Restrict)"
    COURSES ||--o{ EXAMS : "schedules exams (Restrict)"
    COURSES |o--o{ NOTES : "optional course link (SetNull)"
```

---

## 3. Table-by-Table Schema Specification

### Table 1: `Students` (`Student` entity)
| Column | C# Type | SQLite Type | Constraints | Notes |
|---|---|---|---|---|
| `Id` | `int` | `INTEGER` | `PRIMARY KEY AUTOINCREMENT` | Unique row ID |
| `FullName` | `string` | `TEXT` | `NOT NULL`, MaxLength `120` | Student full name |
| `StudentId` | `string` | `TEXT` | `NOT NULL`, `UNIQUE`, MaxLength `40` | University roll/ID |
| `Email` | `string` | `TEXT` | `NOT NULL`, `UNIQUE`, MaxLength `160` | Academic email |
| `Department` | `string` | `TEXT` | `NOT NULL`, MaxLength `100` | e.g., CSE |
| `University` | `string` | `TEXT` | `NOT NULL`, MaxLength `150` | University name |
| `Semester` | `string` | `TEXT` | `NOT NULL`, MaxLength `60` | e.g., Fall 2026 |
| `PasswordHash` | `string?` | `TEXT` | Nullable, MaxLength `256` | Base64 PBKDF2-SHA256 hash (`AddStudentAuthentication`) |
| `PasswordSalt` | `string?` | `TEXT` | Nullable, MaxLength `128` | Base64 128-bit random salt (`AddStudentAuthentication`) |
| `AvatarData` | `byte[]?` | `BLOB` | Nullable (`<= 2 MB` normalized PNG) | Offline student profile picture (`AddStudentAvatar`) |
| `CreatedAt` | `DateTime` | `TEXT` | `NOT NULL` | UTC creation time |
| `UpdatedAt` | `DateTime` | `TEXT` | `NOT NULL` | UTC last update time |

### Table 2: `Courses` (`Course` entity)
| Column | C# Type | SQLite Type | Constraints | Notes |
|---|---|---|---|---|
| `Id` | `int` | `INTEGER` | `PRIMARY KEY AUTOINCREMENT` | Course key |
| `CourseCode` | `string` | `TEXT` | `NOT NULL`, `UNIQUE`, MaxLength `24` | e.g., `CSE 3101` |
| `CourseName` | `string` | `TEXT` | `NOT NULL`, MaxLength `140` | Course title |
| `CreditHours` | `double` | `REAL` | `NOT NULL`, `CHECK (CreditHours > 0 AND CreditHours <= 10)` | Maps cleanly to SQLite `REAL` |
| `InstructorName` | `string?` | `TEXT` | Nullable, MaxLength `120` | Optional instructor |
| `Description` | `string?` | `TEXT` | Nullable, MaxLength `1000` | Optional syllabus summary |
| `CreatedAt` | `DateTime` | `TEXT` | `NOT NULL` | UTC timestamp |
| `UpdatedAt` | `DateTime` | `TEXT` | `NOT NULL` | UTC timestamp |

### Table 3: `ClassSchedules` (`ClassSchedule` entity)
| Column | C# Type | SQLite Type | Constraints | Notes |
|---|---|---|---|---|
| `Id` | `int` | `INTEGER` | `PRIMARY KEY AUTOINCREMENT` | Schedule key |
| `CourseId` | `int` | `INTEGER` | `NOT NULL`, `FK -> Courses.Id (Restrict)` | Parent course |
| `DayOfWeek` | `DayOfWeek` | `TEXT` | `NOT NULL`, MaxLength `16` | Stored as enum name |
| `StartTime` | `TimeOnly` | `TEXT` | `NOT NULL` | Class start (`HH:MM:SS`) |
| `EndTime` | `TimeOnly` | `TEXT` | `NOT NULL`, `CHECK (EndTime > StartTime)` | Class end after start |
| `Room` | `string` | `TEXT` | `NOT NULL`, MaxLength `80` | Room or lab name |
| `CreatedAt` | `DateTime` | `TEXT` | `NOT NULL` | UTC timestamp |

### Table 4: `Attendances` (`Attendance` entity)
| Column | C# Type | SQLite Type | Constraints | Notes |
|---|---|---|---|---|
| `Id` | `int` | `INTEGER` | `PRIMARY KEY AUTOINCREMENT` | Record key |
| `CourseId` | `int` | `INTEGER` | `NOT NULL`, `FK -> Courses.Id (Restrict)` | Parent course |
| `ClassDate` | `DateOnly` | `TEXT` | `NOT NULL` | Calendar date (`YYYY-MM-DD`) |
| `Status` | `AttendanceStatus` | `TEXT` | `NOT NULL`, MaxLength `16` | `Present`/`Absent`/`Late`/`Excused` |
| `Remarks` | `string?` | `TEXT` | Nullable, MaxLength `300` | Optional note |
| `CreatedAt` | `DateTime` | `TEXT` | `NOT NULL` | UTC timestamp |
| *Unique Index* | `(CourseId, ClassDate)` | — | `UNIQUE` | Prevents duplicate daily attendance per course |

### Table 5: `Assignments` (`Assignment` entity)
| Column | C# Type | SQLite Type | Constraints | Notes |
|---|---|---|---|---|
| `Id` | `int` | `INTEGER` | `PRIMARY KEY AUTOINCREMENT` | Assignment key |
| `CourseId` | `int` | `INTEGER` | `NOT NULL`, `FK -> Courses.Id (Restrict)` | Parent course |
| `Title` | `string` | `TEXT` | `NOT NULL`, MaxLength `160` | Assignment title |
| `Description` | `string?` | `TEXT` | Nullable, MaxLength `2000` | Instructions |
| `DueDate` | `DateTime` | `TEXT` | `NOT NULL` | UTC deadline |
| `Status` | `AssignmentStatus` | `TEXT` | `NOT NULL`, MaxLength `20` | `Pending`/`InProgress`/`Submitted` (legacy `Completed`/`Overdue` supported) |
| `Priority` | `TaskPriority` | `TEXT` | `NOT NULL`, MaxLength `16` | `Low`/`Medium`/`High` |
| `CreatedAt` | `DateTime` | `TEXT` | `NOT NULL` | UTC timestamp |
| `UpdatedAt` | `DateTime` | `TEXT` | `NOT NULL` | UTC timestamp |

### Table 6: `Exams` (`Exam` entity)
| Column | C# Type | SQLite Type | Constraints | Notes |
|---|---|---|---|---|
| `Id` | `int` | `INTEGER` | `PRIMARY KEY AUTOINCREMENT` | Exam key |
| `CourseId` | `int` | `INTEGER` | `NOT NULL`, `FK -> Courses.Id (Restrict)` | Parent course |
| `Title` | `string` | `TEXT` | `NOT NULL`, MaxLength `160` | Exam name |
| `ExamDate` | `DateTime` | `TEXT` | `NOT NULL` | UTC exam date/time |
| `ExamType` | `ExamType` | `TEXT` | `NOT NULL`, MaxLength `24` | `Quiz`/`ClassTest`/`Midterm`/`Final`/`Practical`/`Presentation`/`Other` (legacy `LabTest` supported) |
| `Location` | `string?` | `TEXT` | Nullable, MaxLength `120` | Exam hall/room |
| `Notes` | `string?` | `TEXT` | Nullable, MaxLength `1500` | Syllabus notes |
| `CreatedAt` | `DateTime` | `TEXT` | `NOT NULL` | UTC timestamp |

### Table 7: `Notes` (`Note` entity)
| Column | C# Type | SQLite Type | Constraints | Notes |
|---|---|---|---|---|
| `Id` | `int` | `INTEGER` | `PRIMARY KEY AUTOINCREMENT` | Note key |
| `CourseId` | `int?` | `INTEGER` | Nullable, `FK -> Courses.Id (SetNull)` | Optional course link |
| `Title` | `string` | `TEXT` | `NOT NULL`, MaxLength `160` | Note title |
| `Content` | `string` | `TEXT` | `NOT NULL`, MaxLength `10000` | Note body |
| `IsPinned` | `bool` | `INTEGER` | `NOT NULL`, Default `0` | Added cleanly in Phase 08 (`AddNotePinning` migration) |
| `CreatedAt` | `DateTime` | `TEXT` | `NOT NULL` | UTC timestamp |
| `UpdatedAt` | `DateTime` | `TEXT` | `NOT NULL` | UTC timestamp |
| *Index* | `(IsPinned, UpdatedAt)` | — | Non-unique | Speeds up Pinned Showcase & Recently Updated queries |

### Table 8: `StudyTasks` (`StudyTask` entity)
| Column | C# Type | SQLite Type | Constraints | Notes |
|---|---|---|---|---|
| `Id` | `int` | `INTEGER` | `PRIMARY KEY AUTOINCREMENT` | Task key |
| `Title` | `string` | `TEXT` | `NOT NULL`, MaxLength `160` | Task description |
| `Description` | `string?` | `TEXT` | Nullable, MaxLength `1000` | Extra details |
| `DueDate` | `DateTime?` | `TEXT` | Nullable | Optional target date |
| `Priority` | `TaskPriority` | `TEXT` | `NOT NULL`, MaxLength `16` | `Low`/`Medium`/`High` |
| `IsCompleted` | `bool` | `INTEGER` | `NOT NULL`, Default `0` | Completion flag |
| `CreatedAt` | `DateTime` | `TEXT` | `NOT NULL` | UTC timestamp |
| `UpdatedAt` | `DateTime` | `TEXT` | `NOT NULL` | UTC timestamp |

---

## 4. Bangla Schema Summary (`Initial 8 -> Expanded 10 SQLCipher Tables`)

*(Phase 04-এ নিচের ৮টি মূল টেবিল তৈরি হয়েছিল; পরবর্তীতে Phases III–XII-এ **`Semesters`**, **`SyncTombstones`**, প্রতিটি synced entity-তে `Guid SyncId`, `12` DB `CHECK` constraint, `COLLATE NOCASE` ইনডেক্স, এবং **SQLCipher AES-256** লাইভ এনক্রিপশন যুক্ত হয়ে মোট **`10`টি এনটিটি টেবিল** ও **`9`টি additive migration**-এ উন্নীত হয়েছে।)*

1. **`Students` (শিক্ষার্থী প্রোফাইল):** প্রোফাইলের নাম, ইউনিক `StudentId` ও `Email`, ডিপার্টমেন্ট, সেমিস্টার, `AvatarData`, এবং OWASP `v2$` `600k`-iter `PBKDF2-SHA256` পাসওয়ার্ড/রিকাভারি মেটাডাটা রাখে।
2. **`Courses` (কোর্সসমূহ):** `SemesterId` লিংক, `COLLATE NOCASE` ইউনিক `CourseCode`, নাম, ও ক্রেডিট (`0` অথবা `0.5–10`) সহ মূল অভিভাবক টেবিল।
3. **`ClassSchedules` (ক্লাস রুটিন):** `CourseId` (`Restrict`), সপ্তাহের দিন, `StartTime`/`EndTime` (`CHECK EndTime > StartTime`) ও রুম নম্বর সংরক্ষণ করে।
4. **`Attendances` (উপস্থিতি):** `(CourseId, ClassDate, SessionType)` কম্পোজিট ইউনিক ইনডেক্সের কারণে একই দিনে Lecture ও Lab আলাদাভাবে রাখা যায়; `Present`, `Absent`, `Late`, **`Excused`** স্ট্যাটাস থাকে।
5. **`Assignments` (অ্যাসাইনমেন্ট):** `Pending`/`InProgress`/`Submitted` সেভ রাখে; `Overdue` রানটাইমে স্থানীয় ক্যালেন্ডার অনুযায়ী গণনা হয়।
6. **`Exams` (পরীক্ষার সময়সূচী):** `Quiz`/`Midterm`/`Final` ইত্যাদি ৭ ধরনের পরীক্ষার তারিখ, ভেন্যু ও সিলেবাস নোট রাখে।
7. **`Notes` (নোটস):** ঐচ্ছিক `CourseId?` (`DeleteBehavior.SetNull`), Markdown কনটেন্ট, `#tags`, ফ্ল্যাশকার্ড ও `IsPinned` সংরক্ষণ করে (`IX_Notes_CourseId_UpdatedAt`)।
8. **`StudyTasks` (স্টাডি প্ল্যানার):** `Course`/`Assignment`/`Exam` লিংক, `DueDate?`, `IsCompleted` ও Pomodoro লগ সাপোর্ট করে।
9. **`Semesters` (সেমিস্টার — Phase III):** সক্রিয়/আর্কাইভকৃত সেমিস্টার ও AIUB/UGC/US GPA/CGPA স্কোপিং আলাদা রাখে।
10. **`SyncTombstones` (ডিলিট/রিনেম ট্র্যাকার — Phase XII):** প্রতিটি entity-র `Guid SyncId`-এর পাশাপাশি ডিলিট হওয়া রেকর্ডের tombstone রাখে যাতে E2EE `.cmvault` **Merge Sync...** ডিভাইসের মধ্যে ডিলিট প্রোপাগেট করতে পারে (৯০ দিন পর `CompactAndOptimizeAsync` দ্বারা প্রুন হয়)।

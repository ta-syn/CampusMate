# 04 — Database Relationships & Integrity Rules (CampusMate)

এই ডকুমেন্টে CampusMate-এর ৮টি টেবিলের পারস্পরিক সম্পর্ক (**1-to-Many**, **Optional 1-to-Many**, **Standalone**), Foreign Keys, Delete Behaviors (`Restrict` বনাম `SetNull`), Unique Constraints ও Check Constraints **English + বাংলা**-তে ব্যাখ্যা করা হয়েছে।

---

## 1. Relationship Map (Mermaid Diagram)

```mermaid
erDiagram
    Courses ||--o{ ClassSchedules : "1 Course has many schedules (RESTRICT)"
    Courses ||--o{ Attendances : "1 Course has many attendance logs (RESTRICT)"
    Courses ||--o{ Assignments : "1 Course has many assignments (RESTRICT)"
    Courses ||--o{ Exams : "1 Course has many exams (RESTRICT)"
    Courses ||--o{ Notes : "1 Course has 0..many notes (SET NULL)"
    Students {
        int Id PK
        string StudentId UK
        string Email UK
    }
    StudyTasks {
        int Id PK
        string Title
    }
```

---

## 2. Detailed Foreign Key & Delete Behavior Matrix

| Child Table | FK Column | Parent Table | Nullable? | `OnDelete` Behavior | Business Reason (কেন এই নিয়ম?) |
|---|---|---|---|---|---|
| `ClassSchedules` | `CourseId` | `Courses.Id` | No (`int`) | `Restrict` | রুটিন থাকা অবস্থায় ভুল করে কোর্স ডিলিট করা আটকায় |
| `Attendances` | `CourseId` | `Courses.Id` | No (`int`) | `Restrict` | ক্লাসের হাজিরার ইতিহাস সুরক্ষিত রাখে |
| `Assignments` | `CourseId` | `Courses.Id` | No (`int`) | `Restrict` | অ্যাসাইনমেন্ট থাকা কোর্স হুট করে মুছতে দেয় না |
| `Exams` | `CourseId` | `Courses.Id` | No (`int`) | `Restrict` | পরীক্ষার রেকর্ড হারানো থেকে রক্ষা করে |
| `Notes` | `CourseId` | `Courses.Id` | **Yes (`int?`)** | **`SetNull`** | স্টাডি নোট কোর্স ছাড়াও (standalone) থাকতে পারে; কোর্স মুছলে নোট না মুছে শুধু `CourseId = NULL` হয় |
| `Students` | — | Standalone | — | — | শিক্ষার্থীর একক প্রোফাইল |
| `StudyTasks` | — | Standalone | — | — | ব্যক্তিগত স্টাডি টাস্ক (যেকোনো কোর্স-বহির্ভূত কাজের জন্য) |

### 💡 Why Not `Cascade` Everywhere? (সব জায়গায় কেন `Cascade` দেওয়া হয়নি?)
ধরুন একজন শিক্ষার্থী সেমিস্টারের মাঝখানে ভুল করে একটি `Course` ডিলিট বাটনে চাপ দিল। যদি `Cascade` থাকত, তাহলে মুহূর্তের মধ্যেই ঐ কোর্সের সব **Attendance, Assignment, Exam** একসাথে চিরতরে মুছে যেত!
`DeleteBehavior.Restrict` ব্যবহার করায় SQLite সরাসরি error দেয় এবং `DatabaseErrorTranslator` পরিষ্কার বার্তা দেখায়: *"This operation conflicts with a related record..."* — ফলে ডাটা সুরক্ষিত থাকে। কেবল `Notes`-এর জন্য `SetNull` রাখা হয়েছে যাতে কোর্স আর্কাইভ বা ডিলিট করলেও শিক্ষার্থীর নিজের লেখা নোট টিকে থাকে।

---

## 3. Navigation Properties: Two-Way Link in C#

`Course.cs` ও `Assignment.cs`-এর মধ্যে সম্পর্কটি দুই দিক থেকেই লেখা হয়েছে:
- **Principal (`Course`):** `public ICollection<Assignment> Assignments { get; set; } = [];`
- **Dependent (`Assignment`):** `public int CourseId { get; set; }` + `public Course Course { get; set; } = null!;`
- **Optional Relationship (`Note`):** `public int? CourseId { get; set; }` + `public Course? Course { get; set; }` — notice nullable `?` both on foreign key `int?` and navigation `Course?`!

---

## 4. Unique, Composite, Search Indexes & Check Constraints

| Table | Index / Constraint Name | Type | Target Column(s) | Purpose |
|---|---|---|---|---|
| `Students` | `IX_Students_StudentId` | Unique Index | `StudentId` | এক বিশ্ববিদ্যালয় আইডিতে ডুপ্লিকেট প্রোফাইল আটকায় |
| `Students` | `IX_Students_Email` | Unique Index | `Email` | ডুপ্লিকেট ইমেইল নিবন্ধন আটকায় |
| `Courses` | `IX_Courses_CourseCode` | Unique Index | `CourseCode` | একই কোর্স কোড (`CSE 3101`) দুবার তৈরি হতে দেয় না |
| `Courses` | `CK_Courses_CreditHours` | Check Constraint | `CreditHours` | `"CreditHours" > 0 AND "CreditHours" <= 10` নিশ্চিত করে |
| `ClassSchedules` | `CK_ClassSchedules_TimeOrder` | Check Constraint | `StartTime, EndTime` | `"EndTime" > "StartTime"` — ক্লাস শেষ হওয়ার সময় শুরুর আগে হতে পারবে না |
| `ClassSchedules` | `IX_ClassSchedules_CourseId_DayOfWeek_StartTime` | Non-Unique Index | `CourseId, DayOfWeek, StartTime` | সাপ্তাহিক রুটিন সাজানো ও খোঁজা দ্রুত করে |
| `Attendances` | `IX_Attendances_CourseId_ClassDate` | **Composite Unique Index** | `CourseId, ClassDate` | এক কোর্সে একই তারিখে দুবার অ্যাটেনডেন্স এন্ট্রি হতে দেয় না |
| `Assignments` | `IX_Assignments_CourseId_DueDate` | Non-Unique Index | `CourseId, DueDate` | কোর্স অনুযায়ী deadline sorting দ্রুত করে |
| `Exams` | `IX_Exams_CourseId_ExamDate` | Non-Unique Index | `CourseId, ExamDate` | আসন্ন পরীক্ষার তালিকা দ্রুত বের করে |
| `Notes` | `IX_Notes_CourseId` | Non-Unique Index | `CourseId` | কোর্স অনুযায়ী নোট ফিল্টার করা দ্রুত করে |
| `StudyTasks` | `IX_StudyTasks_IsCompleted_DueDate` | Non-Unique Index | `IsCompleted, DueDate` | অসম্পূর্ণ কাজের তালিকা ও deadline sorting দ্রুত করে |

# 09 — Data Integrity Audit Report (English + বাংলা)

> **ডাটা ইন্টিগ্রিটি ও সম্পর্ক সুরক্ষা রিপোর্ট**  
> Certifies how CampusMate protects relational consistency, prevents orphaned rows, avoids stale calculated DB columns, and enforces non-destructive migrations.

---

## 1. Foreign Key & Delete Rules Matrix (Foreign Key ও ডিলিট আচরণ)

| Child Table | FK Column | Parent Table | SQLite `OnDelete` | Practical Student Guarantee (বাস্তব সুরক্ষা) |
|---|---|---|---|---|
| `ClassSchedules` | `CourseId` (Required) | `Courses` | **`Restrict`** | রুটিন থাকা অবস্থায় ভুল করে কোর্স ডিলিট করা যাবে না |
| `Attendances` | `CourseId` (Required) | `Courses` | **`Restrict`** | ক্লাস অ্যাটেনডেন্স রেকর্ড থাকা কোর্স সুরক্ষিত থাকে |
| `Assignments` | `CourseId` (Required) | `Courses` | **`Restrict`** | অ্যাসাইনমেন্ট থাকা কোর্স ভুল করে মুছে ফেলা আটকায় |
| `Exams` | `CourseId` (Required) | `Courses` | **`Restrict`** | পরীক্ষার শিডিউল থাকা কোর্স ডিলিট ব্লক করে |
| `Notes` | `CourseId` (`int?` Nullable) | `Courses` | **`SetNull`** | খালি কোর্স ডিলিট হলেও নোটের `CourseId = null` হয়ে **Independent Note** হিসেবে টিকে থাকে! |
| `StudyTasks` | *None* | — | Independent | ব্যক্তিগত পড়ার টাস্ক কোর্স ছাড়াই স্বাধীনভাবে থাকে |

Remember: SQLite disables foreign-key checks unless explicitly enabled per connection! CampusMate forces **`ForeignKeys = true`** directly inside [DatabasePathProvider.cs](../../CampusMate/Data/DatabasePathProvider.cs) on every single connection string.

---

## 2. Dynamic Derived State Integrity (কোনো বাসি ফ্ল্যাগ সেভ না করা)

| Derived Property | Why Never Persisted in SQLite? | Computed Live From |
|---|---|---|
| Attendance `%` & Safety Badge | Adding/updating one class changes all ratios instantly | `Attendances` rows via `AttendanceCalculator` |
| Assignment `Overdue` Status | Midnight passage makes stored `"Overdue"` text stale without UI opens | `!IsSubmitted && dueDate < todayLocal` |
| Exam `Upcoming` vs `Completed` | Stored `"Upcoming"` expires cleanly when exam day passes | `examDate >= todayLocal` vs `< todayLocal` |
| StudyTask `Overdue` & Completion `%` | Flipping `IsCompleted` or midnight transition updates state cleanly | `!IsCompleted && dueDate < todayLocal` & `(Completed / Total) * 100` |

**বাংলা শিক্ষা:** যদি কোনো কিছু অন্য ডাটা বা আজকের তারিখের ওপর নির্ভর করে বদলায়, তবে সেটি ডাটাবেসে আলাদা কলামে না জমিয়ে পড়ার সময় হিসাব করলে ডাটা কখনো অসঙ্গতিপূর্ণ হয় না।

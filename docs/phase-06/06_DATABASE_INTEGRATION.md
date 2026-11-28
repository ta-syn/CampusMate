# 06 — Database Integration Guide (Routine, Attendance & Dashboard)

এই ডকুমেন্টে **Phase 06** কীভাবে কোনো অতিরিক্ত ডাটাবেস বা অপ্রয়োজনীয় মাইগ্রেশন ছাড়াই Phase 04-এর SQLite স্কিমা ও `CampusMateDbContext` ব্যবহার করেছে তা **English + বাংলা**-তে ব্যাখ্যা করা হয়েছে।

---

## 1. Foreign Keys & Relationships Reused

| Parent Table | Child Table | FK Column | `OnDelete` Behavior | Unique / Check Rules |
|---|---|---|---|---|
| `Courses` | `ClassSchedules` | `CourseId` (`int`) | `Restrict` | `CK_ClassSchedules_TimeOrder` (`"EndTime" > "StartTime"`), Index `(CourseId, DayOfWeek, StartTime)` |
| `Courses` | `Attendances` | `CourseId` (`int`) | `Restrict` | Composite Unique Index `IX_Attendances_CourseId_ClassDate` (`CourseId`, `ClassDate`) |

- **What `DeleteBehavior.Restrict` Means Here:** কোনো কোর্স ডিলিট করলে যদি তাতে রুটিন বা হাজিরা থাকে, ডাটাবেস তা আটকে দেয়। বিপরীতে একটি `ClassSchedule` বা `Attendance` ডিলিট করলে `Course` কখনোই মুছে যায় না।
- **Zero New Migrations Needed:** Phase 04-এর `20261128153532_InitialCreate` স্কিমায় এই সব কলাম, `TimeOnly`/`DateOnly` ম্যাপিং, enum `TEXT` conversion, check constraint ও unique index আগে থেকেই বিদ্যমান ছিল।

---

## 2. EF Core Async Methods & Tracking Strategy

| Method | Tracking Mode | Where & Why Used |
|---|---|---|
| `AsNoTracking().Include(cs => cs.Course).ToListAsync()` | Off (Read-only) | সাপ্তাহিক রুটিন ও Today's Schedule পড়ার সময় parent `CourseCode`/`CourseName` আনার জন্য (কোনো ডুপ্লিকেট টেক্সট সংরক্ষণ ছাড়া) |
| `AnyAsync(...)` | Off | `CourseId` আসলেই বিদ্যমান কিনা ও `(CourseId, ClassDate)` ডুপ্লিকেট আছে কিনা পরীক্ষা করতে |
| `FirstOrDefaultAsync(cs => cs.Id == id)` | **On (Tracked)** | `UpdateScheduleAsync` ও `UpdateAttendanceAsync`-এ বিদ্যমান row এনে পরিবর্তন করে `SaveChangesAsync()` চালাতে |
| `Remove(existing)` + `SaveChangesAsync()` | **On (Deleted)** | একক রুটিন বা হাজিরা নিরাপদে মুছতে |

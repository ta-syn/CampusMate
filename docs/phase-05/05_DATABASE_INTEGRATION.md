# 05 — SQLite & EF Core Database Integration Guide (CampusMate)

এই ডকুমেন্টে **Phase 05** কীভাবে Phase 04-এর তৈরি SQLite ডাটাবেস (`~/Library/Application Support/CampusMate/campusmate.db`) এবং `CampusMateDbContext` সরাসরি পুনর্ব্যবহার করেছে তা **English + বাংলা**-তে ব্যাখ্যা করা হয়েছে।

---

## 1. Zero Duplicate Databases or Schemas

- কোনো দ্বিতীয় `.db` ফাইল, দ্বিতীয় `DbContext` বা mock ইন-মেমরি তালিকা তৈরি করা হয়নি।
- Phase 04-এর [20261128153532_InitialCreate.cs](../../CampusMate/Data/Migrations/20261128153532_InitialCreate.cs) স্কিমাতেই ইতিমধ্যে `Students` এবং `Courses` টেবিলের সব কলাম, `UNIQUE` indexes এবং `CK_Courses_CreditHours` check constraint উপস্থিত থাকায় কোনো নতুন মাইগ্রেশন দরকার হয়নি।

---

## 2. Async EF Core Operations Used

| EF Core Method | Where Used | Purpose (কেন ব্যবহৃত?) |
|---|---|---|
| `CreateDbContextAsync` | `StudentService`, `CourseService` | `IDbContextFactory` থেকে সংক্ষিপ্ত আয়ুর নিরাপদ `DbContext` তৈরি |
| `AsNoTracking()` | `GetActiveProfileAsync`, `GetCoursesAsync`, `GetCourseByIdAsync` | শুধুমাত্র পড়ার জন্য ChangeTracker ওভারহেড বাদ দিয়ে দ্রুত Query |
| `FirstOrDefaultAsync` | Active profile বা নির্দিষ্ট `Id` খোঁজা | একক সারি বা না পেলে `null` রিটার্ন |
| `AnyAsync` | `CreateProfileAsync` | ইতিমধ্যে active profile আছে কিনা দ্রুত যাচাই (`EXISTS`) |
| `CountAsync` | `GetCourseCountAsync`, `GetRestrictedRelatedRecordCountAsync` | SQL `COUNT(*)` দিয়ে মোট কোর্স ও linked রেকর্ড গোনা |
| `EF.Functions.Like` | `GetCoursesAsync` search | SQLite `LIKE` দিয়ে case-insensitive আংশিক টেক্সট খোঁজা |
| `SaveChangesAsync` | Create / Update / Delete | সব পরিবর্তন ট্রানজেকশনসহ SQLite-এ স্থায়ীভাবে সেভ |

---

## 3. Why `SaveChangesAsync`, Tracking & `Add` vs `Update` Matter

1. **`Add` vs Tracking `Update`:** `context.Courses.Add(entity)` ChangeTracker-কে বলে "নতুন row INSERT করো", আর ট্র্যাক করা (`FirstOrDefaultAsync`) entity-র প্রপার্টি পরিবর্তন করে `SaveChangesAsync()` চালালে EF Core শুধু পরিবর্তিত কলামগুলোর ওপর `UPDATE` চালায়।
2. **Persistence Across Restart:** প্রতিটি `SaveChangesAsync()` সরাসরি SQLite ফাইল + WAL জার্নালে ফ্লাশ হয় এবং অ্যাপ স্টার্টআপের সময় `DatabaseInitializer` কখনোই `EnsureDeleted()` চালায় না — তাই অ্যাপ বা ম্যাকবুক রিস্টার্ট করার পরও প্রোফাইল ও কোর্স হুবহু টিকে থাকে।
3. **Referential Integrity Protection:** `CourseService.DeleteCourseAsync` যুক্ত থাকা `ClassSchedules`, `Attendances`, `Assignments`, ও `Exams` থাকলে `DeleteBehavior.Restrict` মেনে `DatabaseOperationException(DatabaseErrorKind.ForeignKeyConstraint)` দেয়, আর `Notes` থাকলে `DeleteBehavior.SetNull` নোটগুলোকে `CourseId = null` রেখে বাঁচিয়ে দেয়।

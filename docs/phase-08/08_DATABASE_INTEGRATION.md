# 08 — Database Integration & Migration Guide (`AddNotePinning` — English + বাংলা)

> **Phase 08 ডাটাবেস ও নন-ডেসট্রাক্টিভ মাইগ্রেশন গাইড**  
> Explains how CampusMate evolved SQLite safely in Phase 08 to store `Notes.IsPinned` permanently without deleting existing Phase 04–07 user data.

**বাংলা মূল ধারণা:**  
আগের টেবিলে নতুন কলাম যোগ করতে কখনোই ডাটাবেস ডিলিট করে নতুন করে বানানো উচিত নয় — এতে পুরোনো ডাটা হারিয়ে যায়। তাই **Additive EF Core Migration (`AddNotePinning`)** ব্যবহার করা হয়েছে।

---

## 1. Entity Relationship Diagram (`Notes` & `StudyTasks`)

```mermaid
erDiagram
    Courses {
        int Id PK
        string CourseCode "UNIQUE, max 24"
        string CourseName "max 140"
        double CreditHours
        string InstructorName "nullable"
        string Description "nullable"
    }
    Notes {
        int Id PK
        int CourseId FK "nullable (SetNull)"
        string Title "required, max 160"
        string Content "required, max 10000"
        bool IsPinned "required, default false"
        datetime CreatedAt
        datetime UpdatedAt
    }
    StudyTasks {
        int Id PK
        string Title "required, max 160"
        string Description "nullable, max 1000"
        datetime DueDate "nullable"
        string Priority "Low | Medium | High"
        bool IsCompleted "required, default false"
        datetime CreatedAt
        datetime UpdatedAt
    }
    Courses ||--o{ Notes : "optional CourseId (SetNull)"
```

---

## 2. Additive Migration: `20261128164359_AddNotePinning`

- **`Up`:** Additively inserts `IsPinned` (`INTEGER NOT NULL DEFAULT 0`) into `Notes` and creates composite index `IX_Notes_IsPinned_UpdatedAt`.
- **`Down`:** Cleanly drops index & column if reverting migration.
- **Startup Safety:** `DatabaseInitializer` runs `await context.Database.MigrateAsync()` automatically, upgrading any prior database safely to **`2 migration(s)`** with zero data loss!

---

## 3. Foreign Key & Index Choices

| Table | Constraint / Index | Purpose (কার্যকারিতা) |
|---|---|---|
| `Notes` | FK `CourseId` -> `Courses(Id)` (`SetNull`) | খালি কোর্স ডিলিট হলে নোট ডিলিট না করে `CourseId = NULL` রাখে |
| `Notes` | `(IsPinned, UpdatedAt)` | Pinned Showcase ও সাম্প্রতিক নোট খোঁজা দ্রুত করে |
| `Notes` | `(CourseId, UpdatedAt)` | কোর্স-ভিত্তিক নোট ফিল্টার ও ড্যাশবোর্ড দ্রুত করে |
| `StudyTasks` | `(IsCompleted, DueDate)` | দৈনিক, সাপ্তাহিক ও Overdue কুয়েরি দ্রুত করে |

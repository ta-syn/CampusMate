# 05 — CRUD Operations Explained (CampusMate)

**CRUD** মানে হলো ডাটাবেস-ভিত্তিক সফটওয়্যারের ৪টি মৌলিক কাজ: **C**reate, **R**ead, **U**pdate এবং **D**elete। নিচে CampusMate-এর আসল SQLite + Entity Framework Core কোডের মাধ্যমে প্রতিটি ধাপ **English + বাংলা**-তে বোঝানো হলো।

---

## 1. Create (`Add` + `SaveChangesAsync`)

নতুন রেকর্ড তৈরি করতে নতুন `Student` বা `Course` অবজেক্ট বানিয়ে `DbSet.Add(...)` কল করতে হয়:
```csharp
// CampusMate/Services/CourseService.cs
var now = DateTime.UtcNow;
var course = new Course
{
    CourseCode = normalized.CourseCode,
    CourseName = normalized.CourseName,
    CreditHours = normalized.CreditHours,
    InstructorName = normalized.InstructorName,
    Description = normalized.Description,
    CreatedAt = now,
    UpdatedAt = now
};

context.Courses.Add(course);
await context.SaveChangesAsync(cancellationToken); // SQLite: INSERT INTO Courses (...)
```
**কী ঘটে?** `Add` করলে EF Core-এর ChangeTracker এটির state রাখে `EntityState.Added`। এরপর `SaveChangesAsync()` SQLite-এ `INSERT` চালায় এবং স্বয়ংক্রিয়ভাবে জেনারেট হওয়া `Id` (`AUTOINCREMENT`) অবজেক্টে বসিয়ে দেয়।

---

## 2. Read (`AsNoTracking` + `ToListAsync` / `FirstOrDefaultAsync`)

শুধু পর্দায় দেখানোর জন্য ডাটা পড়লে পরিবর্তন ট্র্যাক করার দরকার নেই — তাই `AsNoTracking()` দ্রুত চলে:
```csharp
// একক active student পড়া
return await context.Students
    .AsNoTracking()
    .OrderBy(s => s.Id)
    .FirstOrDefaultAsync(cancellationToken);

// নির্দিষ্ট আইডি দিয়ে কোর্স পড়া
return await context.Courses
    .AsNoTracking()
    .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
```

---

## 3. Update (Tracking + Property Mutation + `SaveChangesAsync`)

Create এবং Update-এর মূল পার্থক্য এখানে: **Update কখনো নতুন সারি (row) বানায় না**; বরং বিদ্যমান row-কে `Id` দিয়ে লোড করে প্রপার্টি বদলায়:
```csharp
var existing = await context.Courses.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
// এখানে AsNoTracking() নেই, তাই ChangeTracker পুরোনো মান মনে রেখেছে!

existing.CourseCode = normalized.CourseCode;
existing.CourseName = normalized.CourseName;
existing.CreditHours = normalized.CreditHours;
existing.UpdatedAt = DateTime.UtcNow; // CreatedAt অপরিবর্তিত থাকে

await context.SaveChangesAsync(cancellationToken); // SQLite: UPDATE Courses SET ... WHERE Id = @p0
```

---

## 4. Delete (`Remove` + Foreign Key Protection)

```csharp
var existing = await context.Courses.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
context.Courses.Remove(existing);
await context.SaveChangesAsync(cancellationToken); // SQLite: DELETE FROM Courses WHERE Id = @p0
```
**নিরাপত্তা নীতি:**
- ViewModel-এ কখনোই সরাসরি `Delete` বাটনেই ডিলিট চালানো হয় না — প্রথমে `<components:ConfirmationDialog>` দেখিয়ে ব্যবহারকারীর নিশ্চিত সম্মতি নেওয়া হয়।
- `CourseService.DeleteCourseAsync` আগে চেক করে এবং SQLite `DeleteBehavior.Restrict` চালু থাকায় কোনো কোর্সে `Assignment`, `Exam`, `Attendance`, বা `ClassSchedule` থাকলে ভুল করে ডাটা মুছে যায় না।

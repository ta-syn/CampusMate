# 08 — Notes Organization, Pinning, Search & Sorting (English + বাংলা)

> **নোটস সাজানো, পিন করা, সার্চ ও ৫-মোড সর্টিং গাইড**  
> Explains how CampusMate organizes student lecture notes across course-linked and independent modes, persists `IsPinned` safely in SQLite, searches 4 text fields cleanly with `BUG-04` wildcard escaping, and sorts titles case-insensitively.  
> *(বাংলা সারসংক্ষেপ: কোর্স-ভিত্তিক বা স্বাধীন নোট আলাদা করা, জরুরি নোট উপরে পিন করা, ৪টি ফিল্ডে একসাথে নিরাপদ সার্চ চালানো এবং বড়-ছোট অক্ষর নির্বিশেষে নিখুঁত A–Z সর্টিং কীভাবে কাজ করে তা এখানে দেওয়া আছে।)*

---

## 1. Three-Mode Course Filtering (`int? courseFilter`)

| `courseFilter` | Meaning (বাংলা ও ইংরেজি) | LINQ Translation |
|---|---|---|
| `null` | **All Notes** (সকল নোট একসাথে) | No `CourseId` predicate applied |
| `0` | **Independent Notes** (কোর্সবিহীন ব্যক্তিগত নোট) | `n.CourseId == null` |
| `> 0` | **Specific Course** (নির্দিষ্ট একটি কোর্সের নোট) | `n.CourseId == courseFilter.Value` |

**Why sentinel `0` never collides with real Courses:**  
SQLite auto-increment primary keys begin cleanly at `1` and `AcademicValidators` rejects `CourseId <= 0`. Therefore zero real `Course` can ever hold `Id == 0`! *(বাংলা: ডাটাবেসে কোনো কোর্সের আইডি শূন্য হতে পারে না, তাই `0` দিয়ে নিশ্চিন্তে কোর্সছাড়া নোট ফিল্টার করা যায়।)*

---

## 2. SQLite-Persisted Pinning (`NotePinFilter`)

Toggling a note's pin invokes `INoteService.SetNotePinnedAsync`, saving `Notes.IsPinned` (`IX_Notes_IsPinned_UpdatedAt` index) directly in SQLite:
- Pinned notes surface inside the **Pinned Study Notes** highlight card whenever `PinnedNotes.Count > 0`.
- Filter segments switch cleanly among `All` (`All Notes`), `PinnedOnly` (`Pinned Only`), and `UnpinnedOnly` (`Unpinned`).
- *(বাংলা: নোট পিন করলে ডাটাবেসের ইনডেক্সড কলামে সেভ হয়, ফলে অ্যাপ বন্ধ করে পুনরায় খুললেও পিন করা নোট সবার ওপরে দৃশ্যমান থাকে।)*

---

## 3. Escaped SQLite `LIKE` Search Across 4 Fields (`BUG-04`)

`NoteService.GetNotesAsync` searches SQLite cleanly across **`Title`**, **`Content`**, **`Course.CourseCode`**, and **`Course.CourseName`** using parameterized `EF.Functions.Like(col, pattern, AcademicValidators.LikeEscapeCharacter)` so searching `"100%"`, `"CSE_3101"`, or `"নরমালাইজেশন"` matches exact literal strings without wildcard surprises! *(বাংলা: শিরোনাম, নোটের ভেতরকার লেখা, কোর্স কোড ও কোর্সের নাম—এই চার জায়গাতেই `%`/`_` ওয়াইল্ডকার্ড ঝামেলা ছাড়া সঠিক সার্চ চলে।)*

---

## 4. Five Deterministic `NoteSortOption` Modes

| Option | Primary Sort | Secondary Tie-Breaker | Executed Where |
|---|---|---|---|
| `RecentlyUpdated` (default) | `UpdatedAt DESC` | `Id DESC` | SQLite (`ORDER BY`) |
| `RecentlyCreated` | `CreatedAt DESC` | `Id DESC` | SQLite (`ORDER BY`) |
| `OldestFirst` | `CreatedAt ASC` | `Id ASC` | SQLite (`ORDER BY`) |
| `TitleAsc` | `Title ASC` (`OrdinalIgnoreCase`) | `UpdatedAt DESC` | Client projected sort |
| `TitleDesc` | `Title DESC` (`OrdinalIgnoreCase`) | `UpdatedAt DESC` | Client projected sort |

**Why client `OrdinalIgnoreCase` for A–Z sorts?** SQLite's binary collation orders `'Z'` ahead of `'a'`. Running `StringComparer.OrdinalIgnoreCase` in .NET guarantees natural dictionary ordering! *(বাংলা: SQLite বড় হাতের অক্ষর ছোট হাতের আগে ফেলে, তাই প্রদর্শনের সময় `.NET OrdinalIgnoreCase` দিয়ে সঠিক বর্ণানুক্রম রাখা হয়।)*

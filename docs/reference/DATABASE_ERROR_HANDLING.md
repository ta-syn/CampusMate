# 04 — Database Error Handling Guide (CampusMate)

এই ডকুমেন্টে CampusMate কীভাবে SQLite, EF Core ও ফাইল-সিস্টেমের লো-লেভেল error ধরে নিরাপদ ও বোধগম্য বার্তায় রূপান্তর করে (**DatabaseErrorTranslator** + **DatabaseOperationException**), তা **English + বাংলা**-তে বোঝানো হয়েছে।

---

## 1. Why Error Translation Matters (কেন সরাসরি Raw Exception দেখানো উচিত নয়?)

যদি সরাসরি `SqliteException` বা `DbUpdateException` UI-তে চলে আসে:
- ব্যবহারকারী দেখবে `"SQLite Error 19: 'UNIQUE constraint failed: Courses.CourseCode'."` বা বিশাল stack trace — যা সাধারণ শিক্ষার্থীর কাছে বিভ্রান্তিকর এবং অভ্যন্তরীণ টেবিলের নাম প্রকাশ করে।
- আবার developer-এর ডিবাগ করার জন্য আসল `sqliteEx.Message` ও stack trace দরকার।

তাই CampusMate দুই স্তরের বার্তা আলাদা করে রেখেছে ([DatabaseException.cs](../../CampusMate/Data/DatabaseException.cs)):

```csharp
public sealed class DatabaseOperationException : Exception
{
    public DatabaseErrorKind ErrorKind { get; }
    public string UserMessage { get; }       // UI-তে দেখানোর মতো নিরাপদ বার্তা
    public string TechnicalDetails { get; }  // Trace/লগে ডিবাগ করার বিস্তারিত তথ্য
}
```

---

## 2. Error Categories (`DatabaseErrorKind`)

| Enum Value | Real Cause (কখন ঘটে?) | User-Friendly Message Summary |
|---|---|---|
| `InvalidPath` | খালি/অবৈধ পাথ (`ArgumentException`, `PathTooLongException`) | *"The configured database file path is invalid."* |
| `FileUnavailable` | ফোল্ডারে লেখার অনুমতি নেই বা SQLite ফাইল খোলা যায়নি (`UnauthorizedAccessException`, SQLite `14`) | *"CampusMate could not access the local SQLite database file or folder."* |
| `DatabaseLocked` | SQLite ব্যস্ত বা লকড (`SqliteErrorCode` `5` = BUSY, `6` = LOCKED) | *"The database is currently busy or locked by another operation..."* |
| `DuplicateRecord` | ইউনিক কলামে ডুপ্লিকেট মান (`CourseCode`, `StudentId`, `Email`, `CourseId + ClassDate`) | *"A record with the same unique value already exists in the database."* |
| `ForeignKeyConstraint` | সম্পর্কিত রেকর্ড আছে এমন কোর্স ডিলিট বা অকার্যকর `CourseId` (`FOREIGN KEY`) | *"This operation conflicts with a related record..."* |
| `ConstraintViolation` | `CHECK` constraint (`CreditHours <= 0`, `EndTime <= StartTime`) বা `NOT NULL` লঙ্ঘন | *"A required value or database validation constraint was not satisfied."* |
| `MigrationFailed` | স্টার্টআপের সময় unexpected migration ত্রুটি | *"Failed to initialize or migrate the local CampusMate database."* |
| `UnexpectedError` | অপ্রত্যাশিত অন্য যেকোনো runtime error | *"An unexpected database error occurred while completing the operation."* |

---

## 3. How `DatabaseErrorTranslator` Works ([DatabaseErrorTranslator.cs](../../CampusMate/Data/DatabaseErrorTranslator.cs))

1. **Shared Async Execution Helper (`ExecuteAsync`):** প্রায় সব সার্ভিস মেথড পুনরাবৃত্ত `try/catch` কপি না করে `DatabaseErrorTranslator.ExecuteAsync(...)` ব্যবহার করে, যা `OperationCanceledException` ও `InputValidationException` অপরিবর্তিত রেখে বাকি ত্রুটিগুলো অনুবাদ করে।
2. **Trace Logging:** প্রথমেই `Trace.TraceError(...)` দিয়ে operation context, exception type ও আসল message ডিবাগ আউটপুটে লগ করে (কখনোই পাসওয়ার্ড বা ব্যক্তিগত টেক্সট লগ করে না)।
3. **Pass-through Safety:** ইতিমধ্যে `DatabaseOperationException` হলে দ্বিতীয়বার wrap করে না।
4. **File & Path Exceptions:** `ArgumentException` / `NotSupportedException` / `PathTooLongException` -> `InvalidPath`, এবং `UnauthorizedAccessException` / `DirectoryNotFoundException` / `IOException` -> `FileUnavailable`।
5. **Unwrapping Inner `SqliteException`:** EF Core অনেক সময় আসল `SqliteException`-কে `DbUpdateException`-এর `InnerException`-এর ভেতর মোড়ায়। `FindSqliteException` মেথড ভেতরের শৃঙ্খল ঘুরে `SqliteException` খুঁজে বের করে।
6. **Dual Inspection (Extended Error Code + Message):**
   - `SqliteErrorCode is 5 or 6` -> `DatabaseLocked`
   - `SqliteErrorCode == 14` -> `FileUnavailable`
   - `SqliteErrorCode == 19` (CONSTRAINT):
     - `SqliteExtendedErrorCode is 2067 or 1555` **অথবা** `Message`-এ `"UNIQUE"` / `"PRIMARY KEY"` থাকলে -> `DuplicateRecord`
     - `SqliteExtendedErrorCode == 787` **অথবা** `Message`-এ `"FOREIGN KEY"` থাকলে -> `ForeignKeyConstraint`
     - নাহলে -> `ConstraintViolation` (যেমন ১২টি DB `CHECK` constraint বা `NOT NULL`)

*(টিপ: `SqliteExtendedErrorCode` কোনো ক্ষেত্রে driver-ভেদে সাধারণ `19` থেকে যেতে পারে; তাই extended code-এর পাশাপাশি case-insensitive `Message` চেক রাখায় `DuplicateRecord` এবং `ForeignKeyConstraint` শতভাগ নির্ভুলভাবে ধরা পড়ে।)*

---

## 4. Safe Startup Recovery (`App.axaml.cs` + `SettingsViewModel.cs`)

অ্যাপ চালুর সময় [App.axaml.cs](../../CampusMate/App.axaml.cs#L50-L63)-এ `InitializeDatabaseSafely` কল হয়:
- যদি ডিস্কে কোনো সমস্যা বা অনুমতির বাধা থাকে, `DatabaseInitializer` নিজের `LastErrorMessage` সেট করে `DatabaseOperationException` ছোঁড়ে।
- `App.axaml.cs` সেটি ধরে `Trace.TraceError` লগ করে যাতে পুরো অ্যাপলিকেশন ক্র্যাশ না করে।
- এরপর ব্যবহারকারী **Settings** পেজে গেলে [SettingsViewModel](../../CampusMate/ViewModels/SettingsViewModel.cs#L53-L67) স্বয়ংক্রিয়ভাবে `Danger` টোনে সেই safe error message প্রদর্শন করে।

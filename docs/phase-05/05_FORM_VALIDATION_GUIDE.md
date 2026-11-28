# 05 — Form Validation Guide (CampusMate)

এই ডকুমেন্টে Student Profile এবং Course ফর্মের জন্য দুই স্তরের ভ্যালিডেশন (**ViewModel ইনলাইন ফিডব্যাক** + **Service-লেভেল এনফোর্সমেন্ট** + **SQLite Constraints**) কীভাবে কাজ করে তা **English + বাংলা**-তে বোঝানো হয়েছে।

---

## 1. Where Validation Belongs in MVVM (MVVM-এ ভ্যালিডেশনের সঠিক স্থান)

শুধু UI বা View-তে ভ্যালিডেশন রাখলে তা সহজে এড়িয়ে যাওয়া যায় (যেমন অন্য সার্ভিস বা টেস্ট সরাসরি `CourseService` কল করলে)। আবার শুধু ডাটাবেস exception-এর ওপর নির্ভর করলে ইউজার কোন ফিল্ডে ভুল করেছে তা তাৎক্ষণিক বুঝতে পারে না।
তাই CampusMate [AcademicValidators.cs](../../CampusMate/Services/AcademicValidators.cs)-এ একটিমাত্র কেন্দ্রীয় validator ব্যবহার করে:
1. **ViewModel Layer:** `SaveProfileAsync` / `SaveCourseAsync` কল হলে সাথে সাথে ফিল্ড অনুযায়ী এরর (`FullNameError`, `EmailError`, `CreditHoursError`) সেট করে `<components:FormField ErrorMessage="{Binding ...}" />`-এ লাল সতর্কবার্তা দেখায় — এবং ইউজারের টাইপ করা কোনো ডাটা মুছে দেয় না!
2. **Service Layer:** `StudentService` ও `CourseService` সেভ করার আগে **পুনরায়** `AcademicValidators` চালায় এবং ডুপ্লিকেট `StudentId`/`Email`/`CourseCode` (case-insensitive) চেক করে `InputValidationException` ছোঁড়ে।
3. **Database Layer (SQLite):** `NOT NULL`, `HasMaxLength`, `UNIQUE` indexes এবং `CK_Courses_CreditHours` শেষ প্রতিরক্ষা স্তর হিসেবে কাজ করে; ব্যর্থ হলে `DatabaseErrorTranslator` সেটিকে নিরাপদ বার্তায় রূপান্তর করে।

---

## 2. Student Profile Validation Rules

| Field | Required? | Rules Checked (`AcademicValidators.ValidateStudent`) |
|---|---|---|
| `FullName` | Yes | Not empty/whitespace, `>= 2` and `<= 120` chars |
| `StudentId` | Yes | Not empty, `3–40` chars, only letters/digits/`-`/`_`/`.`/`/` + unique (case-insensitive) |
| `Email` | Yes | Not empty, `<= 160` chars, no spaces, valid `MailAddress` with domain `.` + unique |
| `Department` | Yes | Not empty/whitespace, `<= 100` chars |
| `University` | Yes | Not empty/whitespace, `<= 150` chars |
| `Semester` | Yes | Not empty/whitespace, `<= 60` chars |

---

## 3. Course Validation Rules

| Field | Required? | Rules Checked (`AcademicValidators.ValidateCourseForm` / `ValidateCourse`) |
|---|---|---|
| `CourseCode` | Yes | Not empty/whitespace, `<= 24` chars, case-insensitive unique |
| `CourseName` | Yes | Not empty/whitespace, `<= 140` chars |
| `CreditHours` | Yes | Numeric text parsing (`3`, `3.0`, `1.5`), finite, strictly `> 0` and `<= 10.0` |
| `InstructorName` | Optional | Trimmed; `null` if blank; `<= 120` chars if provided |
| `Description` | Optional | Trimmed; `null` if blank; `<= 1000` chars if provided |

---

## 4. Preserving Form Data on Failure (ভুলের পর ডাটা অক্ষত রাখা)

- কোনো ফিল্ডে ভুল হলে বা ডুপ্লিকেট কোর্স কোড দিলে `SaveCourseAsync()` বা `SaveProfileAsync()` **শুধু `IsFormOpen = true` রেখে দেয়**, কখনোই `CourseCodeInput` বা `EmailInput` খালি (`""`) করে না।
- ফলে ইউজারকে পুরো ফর্ম আবার নতুন করে লিখতে হয় না — শুধু ভুল ফিল্ডটি ঠিক করে আবার Save চাপলেই চলে; আর ইউজার নিজে ফিল্ডে টাইপ করা মাত্র সংশ্লিষ্ট `Error` প্রপার্টি `null` হয়ে যায়।

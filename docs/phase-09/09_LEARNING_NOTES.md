# 09 — Learning Notes: Software Testing & QA (All 25 Topics — English + বাংলা)

> **সফটওয়্যার টেস্টিং ও QA শেখার সম্পূর্ণ নোটস (Section 17-এর ২৫টি বিষয়)**  
> Every fundamental testing & QA concept explained clearly in **English + সহজ বাংলা** alongside why it matters and real examples straight from **CampusMate**.

---

## 1. What is Software Testing? (সফটওয়্যার টেস্টিং কী?)
- **English:** Intentionally executing software to check whether actual behavior matches expected requirements and uncover hidden defects.
- **বাংলা:** কোড আসল ব্যবহারকারীর চাহিদা অনুযায়ী কাজ করছে কি না ও কোনো লুকানো বাগ আছে কি না তা ইচ্ছাকৃতভাবে চালিয়ে পরীক্ষা করা।
- **CampusMate Example:** Running `dotnet test CampusMate.sln` (`68` automated tests verifying formulas, SQLite constraints, and Skia UI renders).

## 2. What is Quality Assurance (QA)? (QA কী?)
- **English:** Proactive engineering discipline spanning architecture, coding standards, validation, formatting checks, and clean tests that *prevents* bugs from occurring.
- **বাংলা:** কেবল বাগ খোঁজা নয় — পরিষ্কার MVVM আর্কিটেকচার, কেন্দ্রীয় ভ্যালিডেশন ও কোড ফরম্যাটিং নিয়ম মেনে শুরু থেকেই যেন বাগ না জন্মায় সেই ব্যবস্থা নিশ্চিত করা।
- **CampusMate Example:** Centralizing `AcademicValidators`, enforcing `ForeignKeys=True`, and verifying `dotnet format --verify-no-changes`.

## 3. What is the difference between QA and QC? (QA বনাম QC পার্থক্য)
- **English:** **QA (Quality Assurance)** is process-oriented (*preventing* bugs via design rules & hygiene), whereas **QC (Quality Control)** is product-oriented (*detecting* bugs via test runs, pixel checks & reviews).
- **বাংলা:** QA হলো *বাগ হতে না দেওয়ার প্রক্রিয়া* (প্রতিরোধমূলক), আর QC হলো *তৈরি অ্যাপ চালিয়ে বাগ খুঁজে বের করা* (শনাক্তকরণ)।

## 4. What is Unit Testing? (ইউনিট টেস্টিং কী?)
- **English:** Testing one small isolated method or calculator in milliseconds without databases, disk files, or UI threads.
- **বাংলা:** ডাটাবেস বা UI ছাড়াই কোডের একটি ছোট ফাংশন (যেমন গড় বা শতাংশ হিসাব) আলাদাভাবে পরীক্ষা করা।
- **CampusMate Example:** `ProductivityCalculator.CalculateCompletionPercentage(7, 10) == 70.0` in [StudyPlannerTests.cs](../../CampusMate.Tests/StudyPlannerTests.cs).

## 5. What is Integration Testing? (ইন্টিগ্রেশন টেস্টিং কী?)
- **English:** Verifying multiple modules collaborating across layer boundaries (`ViewModel -> Service -> EF Core -> Real Temp SQLite`).
- **বাংলা:** একাধিক স্তর (ViewModel, Service ও আসল SQLite ডাটাবেস) একসাথে জোড়া দিয়ে ঠিকমতো ডাটা সেভ ও রিড হচ্ছে কি না তা পরীক্ষা করা।
- **CampusMate Example:** Saving course notes via `NotesViewModel` -> `NoteService` -> reading via a new `DbContext` in [NotesManagementTests.cs](../../CampusMate.Tests/NotesManagementTests.cs).

## 6. What is UI Testing? (UI টেস্টিং কী?)
- **English:** Verifying views, `DataContext` bindings, buttons, dialogs, themes, and responsive window sizes visually and structurally.
- **বাংলা:** স্ক্রিনের বাটন, ফর্ম, ডার্ক/লাইট থিম, লেআউট এবং ডেটা বাইন্ডিং ভেঙে যাচ্ছে কি না তা পরীক্ষা করা।
- **CampusMate Example:** [HeadlessUiRenderTests.cs](../../CampusMate.Tests/HeadlessUiRenderTests.cs) capturing Skia PNG renders across `920 × 600` minimum bounds.

## 7. What is End-to-End (E2E) Testing? (এন্ড-টু-এন্ড টেস্টিং কী?)
- **English:** Testing a realistic full student workflow from launch -> creation across all modules -> shutdown -> relaunch persistence check.
- **বাংলা:** ইউজার অ্যাপ চালু করে প্রোফাইল-কোর্স-নোটস তৈরি করে অ্যাপ বন্ধ করে আবার খুললেও সব ডাটা ফিরে আসে কি না — এই পুরো যাত্রা পরীক্ষা করা।
- **CampusMate Example:** `EndToEndStudentSemesterWorkflow_SurvivesFullContainerRestartWithoutDataLoss` across Session 1 -> SQLite -> Session 2 `ServiceProvider` ([QualityAssuranceTests.cs](../../CampusMate.Tests/QualityAssuranceTests.cs)).

## 8. What is Regression Testing? (রিগ্রেশন টেস্টিং কী?)
- **English:** Re-running the entire test suite after any edit or fix to ensure working features didn't accidentally break.
- **বাংলা:** নতুন ফিচার যোগ বা বাগ ফিক্স করার পর পুরোনো সব টেস্ট আবার চালিয়ে প্রমাণ করা যে আগের কাজ করা কিছু নষ্ট হয়নি।

## 9. What is a Test Case? (টেস্ট কেস কী?)
- **English:** A concrete executable check specifying exact inputs, steps, and expected assertion output (`CalculateCompletionPercentage(0, 0) == null`).
- **বাংলা:** নির্দিষ্ট ইনপুট, ধাপ এবং প্রত্যাশিত ফলাফল লেখা একটি একক পরীক্ষার ক্ষেত্র।

## 10. What is a Test Scenario? (টেস্ট সিনারিও কী?)
- **English:** A high-level condition or user story summarizing *what* to validate (e.g., *"Verify deleting an empty course keeps linked Notes intact"*).
- **বাংলা:** ইউজার কীভাবে কোন ফিচারটি ব্যবহার করবে তার বড় একটি দৃশ্যপট বা গল্প।

## 11. What is an Assertion? (অ্যাসারশন কী?)
- **English:** A programmatic true/false verification statement (`Assert.Equal`, `Assert.ThrowsAsync`, `Assert.False`) failing immediately when actual output differs from expected.
- **বাংলা:** কোডের মাধ্যমে যাচাই করার লাইন যা আসল ও প্রত্যাশিত মান না মিললে টেস্ট ফেল করায়।

## 12. What is a Mock? (মক কী?)
- **English:** A lightweight stand-in replacing an external dependency cleanly (`new ThemeService(mode => applied = mode)` callback) while avoiding fake `InMemory` DB mocks where real SQL behavior matters.
- **বাংলা:** আসল ডিপেনডেন্সির বদলে টেস্টের সুবিধার্থে তৈরি নকল অবজেক্ট বা কলব্যাক (তবে SQLite-এর ক্ষেত্রে নকল মক না করে আসল টেম্পোরারি SQLite ব্যবহারই সঠিক)।

## 13. What is a Test Fixture? (টেস্ট ফিক্সচার কী?)
- **English:** Repeatable setup & teardown scaffolding (like `IDisposable` constructors creating unique GUID temp `.db` paths and deleting `.db*` files in `Dispose()`).
- **বাংলা:** প্রতিটি টেস্টের আগে পরিষ্কার পরিবেশ তৈরি করা এবং শেষে টেম্পোরারি ফাইল পরিষ্কার করার কাঠামো।

## 14. What is Test Isolation? (টেস্ট আইসোলেশন কী?)
- **English:** Guaranteeing tests never share mutable DB files or leak global state across runs, using per-test GUID SQLite paths & `[Collection("AvaloniaUiState")]`.
- **বাংলা:** একটি টেস্ট আরেকটি টেস্টের ডাটায় যেন হাত না দেয় তা নিশ্চিত করা — যাতে যেকোনো ক্রমেই সব টেস্ট পাস করে।

## 15. What is a Test Database? (টেস্ট ডাটাবেস কী?)
- **English:** An isolated temporary `.db` inside `Path.GetTempPath()/CampusMateTests/` so `~/Library/Application Support/CampusMate/campusmate.db` stays strictly clean (`0` test rows).
- **বাংলা:** ব্যবহারকারীর আসল ডাটাবেসের বদলে কেবল টেস্টের জন্য তৈরি অস্থায়ী ডাটাবেস ফাইল।

## 16. What is Edge Case Testing? (এজ-কেস টেস্টিং কী?)
- **English:** Testing unusual, extreme, or non-ASCII inputs (`"100%"` search, `"নিশান রহমান"` Bengali text, `"---..."` divider content, or concurrent deletes).
- **বাংলা:** সাধারণ মানের বদলে অস্বাভাবিক ইনপুট (যেমন বাংলা লেখা বা `%`/`_` চিহ্ন) দিয়ে সিস্টেম ভেঙে যায় কি না দেখা।

## 17. What is Boundary Value Analysis (BVA)? (বাউন্ডারি ভ্যালু বিশ্লেষণ কী?)
- **English:** Testing exact edges where valid turns invalid (`Course.CreditHours` `0` vs `0.5` vs `10` vs `10.1`; `Note.Title` `160` vs `161` chars; week crossing `Dec 28 .. Jan 3`).
- **বাংলা:** সীমার ঠিক ওপরে এবং ১ ধাপ বাইরে মান দিয়ে চেক করা (যেমন `160` অক্ষর সেভ হওয়া বনাম `161` অক্ষরে এরর দেওয়া)।

## 18. What is Negative Testing? (নেগেটিভ টেস্টিং কী?)
- **English:** Deliberately supplying invalid inputs (blank strings, `EndTime <= StartTime`, invalid ID `999`, `"bad-email"`) proving graceful rejection instead of crashes.
- **বাংলা:** ইচ্ছাকৃতভাবে ভুল ইনপুট দিয়ে দেখা যে অ্যাপ ক্র্যাশ না হয়ে সুন্দর সতর্কবার্তা দেখায় কি না।

## 19. What is a Bug Report? (বাগ রিপোর্ট কী?)
- **English:** A structured defect log capturing Bug ID, Severity, Affected File(s), Root Cause, Minimal Safe Fix, and Verification Proof ([09_BUG_FIX_LOG.md](./09_BUG_FIX_LOG.md)).
- **বাংলা:** কোনো ত্রুটির আইডি, গুরুত্ব, কোন ফাইলে সমস্যা, আসল কারণ ও সমাধানের প্রমাণের সুশৃঙ্খল নথি।

## 20. What is Root Cause Analysis (RCA)? (মূল কারণ বিশ্লেষণ কী?)
- **English:** Tracing past surface symptoms down to why code actually failed — e.g. catching `BUG-08` (Microsoft root DI keeping `IDisposable` Transient VMs pinned in memory!).
- **বাংলা:** কেবল উপসর্গ ঢেকে না দিয়ে কোডের একদম গোড়ার কারণ খুঁজে বের করে স্থায়ীভাবে সমাধান করা।

## 21. What is Code Coverage? (কোড কাভারেজ কী?)
- **English:** Measuring how many methods and conditional branches automated tests execute (`coverlet.collector` in `CampusMate.Tests.csproj`), meaningful only paired with strong assertions.
- **বাংলা:** অটোমেটেড টেস্ট স্যুট কোডের কত শতাংশ লাইন ও শাখা স্পর্শ করে তা পরিমাপ করা।

## 22. What does a Failed Test Mean? (টেস্ট ফেল করলে কী বোঝায়?)
- **English:** Either a genuine production bug (`BUG-08` caught by `WeakReference`) OR stale binary/test assumptions — always investigate honestly, never delete assertions to force green builds.
- **বাংলা:** হয় আসল কোডে কোনো বাগ ধরা পড়েছে, নয়তো টেস্টের ডেটা/সেটআপে ভুল আছে — কখনোই টেস্ট পাস দেখানোর জন্য আসল `Assert` মুছে দেওয়া উচিত নয়।

## 23. Why can a Successful Build Still Contain Bugs? (বিল্ড সফল হলেও বাগ কেন থাকতে পারে?)
- **English:** Compilers verify syntax and types only, NOT integer division `2 / 8 == 0`, memory leaks (`BUG-08`), `LIKE` wildcards (`BUG-04`), or truncated UI labels!
- **বাংলা:** কম্পাইলার কেবল ব্যাকরণ দেখে — যুক্তির ভুল, মেমোরি লিক বা UI কেটে যাওয়া বিল্ড এরর দেয় না।

## 24. Why Test Real SQLite Instead of EF `InMemory`? (`InMemory`-এর বদলে আসল SQLite কেন?)
- **English:** `EF.InMemory` ignores SQLite `CHECK`, `UNIQUE`, `DeleteBehavior.Restrict`/`SetNull`, SQL `LIKE` escaping, and migrations. Real temporary SQLite catches real DB bugs!
- **বাংলা:** `InMemory` প্রোভাইডার আসল রিলেশনাল ডাটাবেসের Foreign Key বা Constraint মানে না; আসল SQLite-এ টেস্ট করলেই কেবল বাস্তব ডাটাবেস এরর ধরা যায়।

## 25. What is a Regression Test? (রিগ্রেশন টেস্ট কী?)
- **English:** An automated test written directly around a resolved defect (`BUG-01..08`) guaranteeing that bug can never silently return in future updates.
- **বাংলা:** একবার ঠিক করা বাগ ভবিষ্যতে অন্য কোড পরিবর্তনে যেন আর ফিরে না আসে সেজন্য লেখা স্থায়ী অটোমেটেড টেস্ট।

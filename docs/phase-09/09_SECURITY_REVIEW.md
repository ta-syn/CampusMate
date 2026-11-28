# 09 — Security & Privacy Review (Offline Desktop Audit — English + বাংলা)

> **সিকিউরিটি ও প্রাইভেসি অডিট রিপোর্ট**  
> Audits CampusMate against offline desktop best practices: parameterized SQL, NuGet CVEs, secrets hygiene, path safety, zero telemetry, and transparent threat-model boundaries.

**বাংলা মূল কথা:**  
ইন্টারনেট ছাড়া চলা লোকাল ডেস্কটপ অ্যাপেও SQL ইনজেকশন, দুর্বল থার্ড-পার্টি লাইব্রেরি, কিংবা ভুল ফাইল পাথ এক্সপোজারের মতো নিরাপত্তা ঝুঁকি থাকতে পারে — তাই পুরো সোর্স কোড ও NuGet প্যাকেজ অডিট করা হয়েছে।

---

## 1. Audited Controls & Verified Evidence

| Security / Privacy Control | Verified Status & Evidence (যাচাইকৃত প্রমাণ) |
|---|---|
| **Parameterized SQL & Wildcard Safety** | **Passed:** Zero raw SQL string concatenation (`FromSqlRaw` / `FromSqlInterpolated` = `0` hits; only static `"PRAGMA journal_mode=WAL;"` executes cleanly). All LINQ searches parameterize values AND escape `\`, `%`, `_` (`BUG-04` via [AcademicValidators.Common.cs](../../CampusMate/Services/AcademicValidators.Common.cs)). |
| **NuGet Package Vulnerability Scan** | **Passed:** Running `dotnet list CampusMate.sln package --vulnerable --include-transitive` reported **`0` vulnerable packages** in both `CampusMate` and `CampusMate.Tests`. |
| **Offline-First & Zero Telemetry** | **Passed:** Static code scan confirmed `0` `HttpClient` / `WebClient` network requests, `0` hardcoded secrets/API keys, and `0` analytics endpoints. *(ছাত্রছাত্রীর ডাটা কখনোই ডিভাইসের বাইরে যায় না।)* |
| **Process / Shell Execution** | **Passed:** Zero `Process.Start` or dynamic shell executions exist in runtime application assemblies. |
| **Platform Storage Isolation** | **Passed:** Always resolves `~/Library/Application Support/CampusMate/campusmate.db` via `.NET` special-folder APIs + `Path.GetFullPath` ([DatabasePathProvider.cs](../../CampusMate/Data/DatabasePathProvider.cs)). |
| **Safe Error Messaging** | **Passed:** Stack traces never display in UI; `FeedbackBanner` renders translated `UserMessage` descriptions only ([DatabaseErrorTranslator.cs](../../CampusMate/Data/DatabaseErrorTranslator.cs)). |

---

## 2. Honest Threat-Model Boundaries (সৎ সীমাবদ্ধতা)

- **Standard Offline File Permissions:** CampusMate is a single-user unauthenticated local desktop tool; `campusmate.db` relies on macOS user account permissions rather than SQLCipher disk-level database encryption. *(বাংলা: এটি একক-ব্যবহারকারীর অফলাইন অ্যাপ হওয়ায় আলাদা পাসওয়ার্ড বা ডিস্ক-এনক্রিপশন ছাড়াই আপনার ম্যাক ইউজার একাউন্টের নিরাপত্তায় ডাটা থাকে।)*
- **Point-in-Time CVE Check:** NuGet advisory scans verify published CVEs at audit time and should be re-run before upgrading future packages. *(Ad-hoc macOS bundle signing details are covered cleanly in [10_RELEASE_AND_PACKAGING.md](../phase-10/10_RELEASE_AND_PACKAGING.md); ভবিষ্যতে লাইব্রেরি আপডেট করলে পুনরায় সিকিউরিটি স্ক্যান চালানো উচিত।)*

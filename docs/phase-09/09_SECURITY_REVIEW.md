# 09 — Security & Privacy Review (Offline Desktop Audit)

Evaluates CampusMate against local desktop application security best practices (input sanitization, parameterized queries, path validation, NuGet advisories, and offline privacy).

---

## 1. Findings & Verified Controls

| Audit Control | Verification Finding | Evidence / File |
|---|---|---|
| **SQL Injection Prevention** | **Passed:** Zero dynamic SQL string concatenation; all EF Core queries use parameterized LINQ and `EF.Functions.Like(..., pattern, "\\")` (`BUG-04` added wildcard escaping). One static SQL string exists: `"PRAGMA journal_mode=WAL;"`. | [DatabaseInitializer.cs](../CampusMate/Services/DatabaseInitializer.cs#L47), [AcademicValidators.cs](../CampusMate/Services/AcademicValidators.cs) |
| **NuGet Package Advisories** | **Passed:** `dotnet list CampusMate.sln package --vulnerable --include-transitive` reported **0 known vulnerabilities** in both `CampusMate` and `CampusMate.Tests`. | NuGet audit scan (`Phase 09`) |
| **Secrets & Telemetry** | **Passed:** Zero hardcoded credentials, API keys, external HTTP clients (`HttpClient`/`WebClient`), telemetry endpoints, or external cloud calls. | Static scan across `CampusMate/` |
| **Process Execution** | **Passed:** Zero `Process.Start` or dynamic shell command invocations inside application runtime code. | Static scan across `CampusMate/` |
| **Platform Storage Isolation** | **Passed:** Resolves `~/Library/Application Support/CampusMate/campusmate.db` via `Environment.GetFolderPath` + `Path.GetFullPath`, rather than user-editable URL paths or build directories. | [DatabasePathProvider.cs](../CampusMate/Data/DatabasePathProvider.cs) |
| **Exception & Data Exposure** | **Passed:** Raw stack traces never render in UI; `FeedbackBanner` displays sanitized `UserMessage` strings only. | [DatabaseErrorTranslator.cs](../CampusMate/Data/DatabaseErrorTranslator.cs) |

---

## 2. Security Audit Scope & Honest Limitations
- **Local-First Single-User Threat Model:** CampusMate is an unauthenticated offline personal study tool. The local SQLite file (`campusmate.db`) relies on macOS OS-level user account permissions rather than database-level encryption (SQLCipher).
- Static package scanning checks known CVE feeds at audit time and should be re-run before future dependency updates.

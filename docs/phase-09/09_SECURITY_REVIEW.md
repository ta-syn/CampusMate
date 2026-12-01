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
| **Live SQLCipher & File ACLs (`1105976`)** | **Passed:** Live DB encrypted via `SQLitePCLRaw.bundle_e_sqlcipher` (`2.1.11`) + per-workspace `.dbkey`; `FileSecurityHelper` locks sensitive files (`.db`, `-wal`, `-shm`, `.dbkey`, `.secrets.json`, `.keystore`, `.prefs.json`, `profiles.json`, backups, `.cmvault`) with `0600` ACLs; `SqliteHardeningInterceptor` enforces `foreign_keys`, `busy_timeout`, `secure_delete`. |
| **Authentication & Brute-Force Lockouts** | **Passed:** `v2$` **`600,000`-iter `PBKDF2-SHA256`**, `FixedTimeEquals`, `5`-attempt/`30s` lockouts on login & 24-char offline Recovery Key reset, zeroed KDF key buffers, plus **AES-256-GCM `.cmvault`** snapshots (`256 MB` ceiling). |
| **Strict Network & AI URI Allow-Lists** | **Passed:** Zero hidden telemetry. Optional GitHub release checks enforce HTTPS allow-list (`ta-syn/CampusMate/releases`) + **`SHA256SUMS.txt`**. Opt-in AI Copilot enforces HTTPS / loopback-only (`localhost`/`127.0.0.1`) URI guard. |
| **Platform Storage Isolation** | **Passed:** Resolves macOS `Application Support/CampusMate/` and Windows `%LocalAppData%\CampusMate\` ([DatabasePathProvider.cs](../../CampusMate/Data/DatabasePathProvider.cs)). |
| **Safe Error & Media Handling** | **Passed:** `DatabaseErrorTranslator` hides raw stack traces; `AvatarImageCodec` enforces `8 MB` cap + `SKCodec` pre-decode dimension bounds (`SKCodec` bomb protection). |

---

## 2. Honest Threat-Model Boundaries (সৎ সীমাবদ্ধতা — Current `1105976`)

- **Unattended Workspace `.dbkey` Model:** Active SQLCipher `.dbkey` and `.keystore` files rely on owner-only OS permissions (`0600` POSIX mode / Windows ACLs) so the desktop app opens without a separate OS Keychain prompt on each launch; portable raw `.db` backups remain unencrypted SQLite (use **`.cmvault`** for encrypted snapshots). *(দেখুন [SECURITY.md](../../SECURITY.md)।)*
- **Unsigned Open-Source Distribution & Dependency Hygiene:** NuGet vulnerability scan passes cleanly (**`0` vulnerable packages**), while open-source macOS ad-hoc / Windows unsigned installers require one-time Gatekeeper `Open Anyway` / SmartScreen `Run anyway` ([10_RELEASE_AND_PACKAGING.md](../phase-10/10_RELEASE_AND_PACKAGING.md)).

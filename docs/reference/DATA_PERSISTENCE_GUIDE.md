# 04 — Data Persistence, SQLCipher Encryption, Transactions & Backup Guide (CampusMate)

এই ডকুমেন্টে CampusMate কীভাবে **SQLCipher AES-256** এনক্রিপশন, **Persistence Lifecycle**, **Atomic Transactions**, **`.cmvault` E2EE Merge Sync**, এবং **WAL Backup & Restore** পরিচালনা করে তা **English + বাংলা**-তে বোঝানো হয়েছে।

---

## 1. How Data Persists Securely Across Restarts (ডাটা কীভাবে নিরাপদে টিকে থাকে)

1. **Application Storage Outside Source/App Bundle:**
   - macOS: `~/Library/Application Support/CampusMate/`
   - Windows: `%LocalAppData%\CampusMate\`
   - সংরক্ষিত ফাইলসমূহ: SQLCipher-এনক্রিপ্টেড `campusmate.db` (+ `-wal`, `-shm`), per-workspace 256-bit `<db>.dbkey`, `campusmate.db.prefs.json` (`ThemeMode`, `ColorTheme`, `KeepMeSignedIn`, `AutoCheckUpdates`, ও `ReminderPersistedState`), `.secrets.json` / `.keystore` (BYOK AI key), এবং `profiles.json` (মাল্টি-প্রোফাইল তালিকা)। এই সব সংবেদনশীল ফাইলে `FileSecurityHelper` দিয়ে POSIX `0600` (অথবা Windows user-only ACL) প্রয়োগ করা হয়।
2. **Startup SQLCipher Provisioning & Migrations:**
   - অ্যাপ চালুর সময় [App.axaml.cs](../../CampusMate/App.axaml.cs) অ্যাসিঙ্ক `InitializeDesktopShellAsync` (`2s` splashসহ) `IDatabaseInitializer.InitializeAsync()` কল করে।
   - `[ModuleInitializer]` `Batteries_V2.Init()` সক্রিয় হওয়ার পর `SqliteCipherHelper` legacy plaintext DB থাকলে কোনো ডেটা না হারিয়েই SQLCipher AES-256-এ রূপান্তর করে, `SqliteHardeningInterceptor` PRAGMA (`foreign_keys = ON`, `busy_timeout = 5000`, `synchronous = NORMAL`, `temp_store = MEMORY`, `secure_delete = ON`) চালায় এবং EF Core **৯টি additive migration** আপ্লাই করে।

---

## 2. Timestamps, `SyncId` & Soft Delete Tombstones

- সব timestamp `DateTime.UtcNow` হিসেবে সংরক্ষিত হয় (UI-তে দেখানোর সময় `.ToLocalTime()` ব্যবহার করা হয়)।
- প্রতিটি সিঙ্কযোগ্য এনটিটিতে অপরিবর্তনীয় `Guid SyncId` এবং ডিলিট/রিনেম প্রোপাগেশনের জন্য `SyncTombstones` টেবিল (`SyncTombstoneHelper`) সংরক্ষিত আছে (`DatabaseService.CompactAndOptimizeAsync` ৯০ দিনের পুরোনো tombstone পরিষ্কার ও `wal_checkpoint(TRUNCATE)` + `VACUUM` করে)।

---

## 3. Atomic Transactions & Rollback (`DatabaseService.ExecuteInTransactionAsync`)

একাধিক পরিবর্তন (যেমন ব্যাচ টাস্ক কমপ্লিশন `CompleteDueTasksBatchAsync` বা কোর্স+শিডিউল তৈরি) `BeginTransactionAsync()` দিয়ে চলে; ভেতরের অপারেশন ব্যর্থ হলে `RollbackAsync(CancellationToken.None)` আগের অবস্থায় ফিরিয়ে দেয় এবং `DatabaseErrorTranslator.ExecuteAsync` / `Translate` দিয়ে নিরাপদ `DatabaseOperationException` দেয় (তবে `OperationCanceledException` ও `InputValidationException` সরাসরি pass-through হয়)।

---

## 4. Test Database Isolation

অটোমেটেড টেস্ট (`CampusMate.Tests/`, **`183 / 183` tests**) কখনোই আসল ইউজার AppData ডাটাবেস ব্যবহার করে না। `ServiceRegistration.ConfigureServices(services, customDatabaseFilePath)` প্রতিটি টেস্টের জন্য `Path.GetTempPath()`-এ আলাদা টেম্পোরারি `.db` + `.dbkey` তৈরি করে এবং `Dispose()`-এ পরিষ্কার করে দেয়।

---

## 5. Backups, Encrypted `.cmvault` Merge Sync & Maintenance

1. **In-App WAL / SQLCipher Backup & Restore (`DatabaseBackupService`):** Settings -> **Export Backup...** / **Restore Backup...** টেম্পোরারি-ফাইল সোয়্যাপ (`atomic temp-swap`), SQLite/SQLCipher ভ্যালিডেশন, অটোমেটিক রোলব্যাক স্ন্যাপশট ও রিস্টোর-পরবর্তী `Logout()` লকসহ চলে। *(দ্রষ্টব্য: পোর্টেবল `.db` ব্যাকআপ বাই-ডিজাইন স্ট্যান্ডার্ড SQLite, আর এনক্রিপ্টেড পোর্টেবল স্ন্যাপশটের জন্য `.cmvault` ব্যবহার করুন।)*
2. **Bi-Directional AES-256-GCM `.cmvault` Vault & Merge Sync (`EncryptedVaultService`):** অন্য ডিভাইসের সাথে ডেটা সিঙ্ক করতে Settings থেকে পাসফ্রেজ-এনক্রিপ্টেড `.cmvault` (`256 MB` ceiling, zeroed KDF buffers) এক্সপোর্ট ও **Merge Sync...** (`MergeEncryptedVaultAsync`) করা যায় — Last-Write-Wins + `SyncId`/`SyncTombstone` নিয়মে।
3. **Database Optimization:** Settings -> **Compact & Optimize** কল করলে `DatabaseService.CompactAndOptimizeAsync` WAL চেকপয়েন্ট, `PRAGMA optimize`, `VACUUM`, ও পুরোনো tombstone প্রুনিং চালায়।

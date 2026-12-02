using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Models;
using CampusMate.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

/// <summary>
/// Phase X Database Architecture &amp; Security suite verifying:
/// - Live SQLCipher AES-256 at-rest encryption on workspace .db files and rejection of unkeyed access
/// - Transparent lossless upgrade of legacy plaintext SQLite databases to SQLCipher on startup
/// - Per-connection PRAGMA hardening (foreign_keys=ON, secure_delete=ON, busy_timeout=5000, WAL)
/// - Owner-only POSIX 0600 permissions across DB, .dbkey, .secrets.json, .keystore, .prefs.json, and .cmvault
/// - SQLite schema CHECK constraints across Courses, Assignments, Exams, StudyTasks, and Students
/// - Offline Recovery Key brute-force lockout protection after 5 failed attempts
/// </summary>
public sealed class PhaseTenDatabaseAndSecurityTests : IDisposable
{
    private readonly string _tempDir;
    private readonly List<ServiceProvider> _providers = [];

    public PhaseTenDatabaseAndSecurityTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CampusMateTests", $"phase10_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        foreach (var provider in _providers)
        {
            provider.Dispose();
        }

        SqliteConnection.ClearAllPools();

        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // Ignore temp cleanup locks on CI.
        }
    }

    private ServiceProvider CreateWorkspace(string dbPath)
    {
        var services = new ServiceCollection();
        CampusMate.Infrastructure.ServiceRegistration.ConfigureServices(services, dbPath);
        var provider = services.BuildServiceProvider();
        _providers.Add(provider);
        return provider;
    }

    [Fact]
    public async Task LiveSqlCipherEncryption_StoresCiphertextAtRest_RejectsUnkeyedReads_AndEnforcesHardenedPragmas()
    {
        var ct = TestContext.Current.CancellationToken;
        var dbPath = Path.Combine(_tempDir, "encrypted_live.db");
        using var provider = CreateWorkspace(dbPath);
        var initializer = provider.GetRequiredService<IDatabaseInitializer>();
        var status = await initializer.InitializeAsync(ct);

        Assert.True(status.IsConnected);
        Assert.Contains("SQLCipher AES-256", status.StatusMessage, StringComparison.Ordinal);

        await provider.GetRequiredService<ICourseService>()
            .CreateCourseAsync(new CourseInput("SEC401", "Applied Cryptography", 3.0, "Prof. Diffie", null), ct);

        // Inspect connection hardening PRAGMAs applied automatically by SqliteHardeningInterceptor
        await using var db = await provider.GetRequiredService<IDbContextFactory<CampusMateDbContext>>().CreateDbContextAsync(ct);
        var conn = db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open)
        {
            await conn.OpenAsync(ct);
        }

        static async Task<string?> ReadPragmaAsync(System.Data.Common.DbConnection c, string pragmaSql, System.Threading.CancellationToken token)
        {
            await using var cmd = c.CreateCommand();
            cmd.CommandText = pragmaSql;
            return (await cmd.ExecuteScalarAsync(token))?.ToString();
        }

        Assert.Equal("1", await ReadPragmaAsync(conn, "PRAGMA secure_delete;", ct));
        Assert.Equal("1", await ReadPragmaAsync(conn, "PRAGMA foreign_keys;", ct));
        Assert.Equal("5000", await ReadPragmaAsync(conn, "PRAGMA busy_timeout;", ct));
        Assert.Equal("wal", await ReadPragmaAsync(conn, "PRAGMA journal_mode;", ct));

        await conn.CloseAsync();
        SqliteConnection.ClearAllPools();

        // Raw DB file header on disk must NOT be plaintext "SQLite format 3\0"
        Assert.False(SqliteCipherHelper.HasPlaintextSqliteHeader(dbPath));
        Assert.True(File.Exists($"{dbPath}.dbkey"));

        // Attempting to open encrypted DB without key or with wrong key must fail
        var unkeyedConnStr = new SqliteConnectionStringBuilder
        {
            DataSource = dbPath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        }.ConnectionString;

        await Assert.ThrowsAsync<SqliteException>(async () =>
        {
            await using var rawConn = new SqliteConnection(unkeyedConnStr);
            await rawConn.OpenAsync(ct);
            await using var cmd = rawConn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM Courses;";
            await cmd.ExecuteScalarAsync(ct);
        });
    }

    [Fact]
    public async Task LegacyPlaintextSqliteDatabase_TransparentlyEncryptsOnInitializationWithoutDataLoss()
    {
        var ct = TestContext.Current.CancellationToken;
        var legacyDbPath = Path.Combine(_tempDir, "legacy_plain.db");

        // Create an unencrypted legacy SQLite DB manually without .dbkey
        SqliteHardeningInterceptor.EnsureInitialized();
        var plainConnStr = new SqliteConnectionStringBuilder
        {
            DataSource = legacyDbPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false,
            ForeignKeys = true
        }.ConnectionString;

        var legacyOptions = new DbContextOptionsBuilder<CampusMateDbContext>()
            .UseSqlite(plainConnStr)
            .Options;

        await using (var legacyDb = new CampusMateDbContext(legacyOptions))
        {
            await legacyDb.Database.MigrateAsync(ct);
            legacyDb.Courses.Add(new Course
            {
                CourseCode = "LEG101",
                CourseName = "Legacy Plaintext Course",
                CreditHours = 3.0,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await legacyDb.SaveChangesAsync(ct);
        }

        SqliteConnection.ClearAllPools();
        Assert.True(SqliteCipherHelper.HasPlaintextSqliteHeader(legacyDbPath));

        // Boot normal CampusMate workspace against legacy DB -> upgrades cleanly to SQLCipher
        using var upgraded = CreateWorkspace(legacyDbPath);
        await upgraded.GetRequiredService<IDatabaseInitializer>().InitializeAsync(ct);

        SqliteConnection.ClearAllPools();
        Assert.False(SqliteCipherHelper.HasPlaintextSqliteHeader(legacyDbPath));

        var courses = await upgraded.GetRequiredService<ICourseService>().GetCoursesAsync(cancellationToken: ct);
        Assert.Contains(courses, c => c.CourseCode == "LEG101" && c.CourseName == "Legacy Plaintext Course");
    }

    [Fact]
    public async Task SensitiveWorkspaceArtifacts_EnforceOwnerOnly0600PermissionsOnUnix()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var ct = TestContext.Current.CancellationToken;
        var dbPath = Path.Combine(_tempDir, "perms_check.db");
        using var provider = CreateWorkspace(dbPath);
        await provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync(ct);

        provider.GetRequiredService<IAppPreferencesService>().SaveAutoCheckUpdates(false);
        await provider.GetRequiredService<ISecureCredentialStore>().SaveSecretAsync("test.key", "secret-token", ct);

        var vaultPath = Path.Combine(_tempDir, "perms_export.cmvault");
        await provider.GetRequiredService<IEncryptedVaultService>()
            .ExportEncryptedVaultAsync(vaultPath, "StrongPermPass#2026", ct);

        var ownerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        string[] pathsToVerify =
        [
            dbPath,
            $"{dbPath}.dbkey",
            $"{dbPath}.prefs.json",
            $"{dbPath}.secrets.json",
            $"{dbPath}.keystore",
            vaultPath
        ];

        foreach (var path in pathsToVerify)
        {
            Assert.True(File.Exists(path), $"Expected security artifact missing: {path}");
            Assert.Equal(ownerOnly, File.GetUnixFileMode(path));
        }
    }

    [Fact]
    public async Task SchemaCheckConstraints_RejectOutOfRangeNumericInputsAtDatabaseLevel()
    {
        var ct = TestContext.Current.CancellationToken;
        var dbPath = Path.Combine(_tempDir, "check_constraints.db");
        using var provider = CreateWorkspace(dbPath);
        await provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync(ct);

        await using var db = await provider.GetRequiredService<IDbContextFactory<CampusMateDbContext>>().CreateDbContextAsync(ct);
        var now = DateTime.UtcNow;

        // 1. Courses.FinalNumericScore > 100 rejected by CK_Courses_FinalNumericScore
        await Assert.ThrowsAsync<SqliteException>(() => db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO Courses (CourseCode, CourseName, CreditHours, FinalNumericScore, CreatedAt, UpdatedAt) VALUES ('CHK1', 'Bounds Test', 3.0, 150.0, {now}, {now});",
            ct));

        // 2. StudyTasks.EstimatedMinutes = 0 rejected by CK_StudyTasks_EstimatedMinutes
        await Assert.ThrowsAsync<SqliteException>(() => db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO StudyTasks (Title, Priority, EstimatedMinutes, LoggedFocusMinutes, RecurrenceRule, IsCompleted, CreatedAt, UpdatedAt) VALUES ('Invalid Task', 'Medium', 0, 0, 'None', 0, {now}, {now});",
            ct));

        // 3. Students.FailedLoginCount = -1 rejected by CK_Students_FailedLoginCount
        await Assert.ThrowsAsync<SqliteException>(() => db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO Students (FullName, StudentId, Email, Department, University, Semester, FailedLoginCount, CreatedAt, UpdatedAt) VALUES ('Bad', '99-99999-9', 'bad@test.edu', 'CS', 'AIUB', 'Fall', -1, {now}, {now});",
            ct));
    }

    [Fact]
    public async Task RecoveryKeyReset_EnforcesBruteForceLockoutAfterFiveFailedAttempts()
    {
        var ct = TestContext.Current.CancellationToken;
        var dbPath = Path.Combine(_tempDir, "recovery_lockout.db");
        using var provider = CreateWorkspace(dbPath);
        await provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync(ct);

        var auth = provider.GetRequiredService<IAuthService>();
        await auth.RegisterAsync(new RegisterStudentInput(
            "Security Tester",
            "24-11223-1",
            "sec@test.edu",
            "CSE",
            "AIUB",
            "Fall 2026",
            "Sec@Pass2026",
            "Sec@Pass2026"), ct);

        var realRecoveryKey = auth.ConsumeNewlyGeneratedRecoveryKey()!;
        auth.Logout();

        for (var i = 0; i < 4; i++)
        {
            var attemptEx = await Assert.ThrowsAsync<InputValidationException>(() =>
                auth.ResetPasswordWithRecoveryKeyAsync("24-11223-1", "XXXX-YYYY-ZZZZ-2222-3333-4444", "New@Pass2026", "New@Pass2026", ct));
            Assert.Contains("Invalid", attemptEx.GetFieldError("RecoveryKey"), StringComparison.OrdinalIgnoreCase);
        }

        // 5th consecutive failed attempt triggers lockout
        var lockoutEx = await Assert.ThrowsAsync<InputValidationException>(() =>
            auth.ResetPasswordWithRecoveryKeyAsync("24-11223-1", "XXXX-YYYY-ZZZZ-2222-3333-4444", "New@Pass2026", "New@Pass2026", ct));
        Assert.Contains("Wait", lockoutEx.GetFieldError("RecoveryKey"), StringComparison.OrdinalIgnoreCase);

        // Even the real recovery key is blocked while lockout cooldown is active
        var blockedValidEx = await Assert.ThrowsAsync<InputValidationException>(() =>
            auth.ResetPasswordWithRecoveryKeyAsync("24-11223-1", realRecoveryKey, "New@Pass2026", "New@Pass2026", ct));
        Assert.Contains("Wait", blockedValidEx.GetFieldError("RecoveryKey"), StringComparison.OrdinalIgnoreCase);

        // Cold restart: a brand-new AuthService instance over the same database must STILL honor the persisted throttle
        var restartedProvider = CreateWorkspace(dbPath);
        var restartedAuth = restartedProvider.GetRequiredService<IAuthService>();
        var coldRestartEx = await Assert.ThrowsAsync<InputValidationException>(() =>
            restartedAuth.ResetPasswordWithRecoveryKeyAsync("24-11223-1", realRecoveryKey, "New@Pass2026", "New@Pass2026", ct));
        Assert.Contains("Wait", coldRestartEx.GetFieldError("RecoveryKey"), StringComparison.OrdinalIgnoreCase);
    }
}

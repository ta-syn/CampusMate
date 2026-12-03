using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Infrastructure;
using CampusMate.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusMate.Services;

/// <summary>
/// Cross-platform AES-256-GCM + PBKDF2-SHA256 (600,000 iterations) encrypted snapshot &amp; E2EE delta-merge engine
/// wrapping WAL-safe SQLite backups into authenticated `.cmvault` containers.
/// </summary>
public sealed class EncryptedVaultService : IEncryptedVaultService
{
    private const int SaltBytes = 16;
    private const int NonceBytes = 12;
    private const int TagBytes = 16;
    private const int KeyBytes = 32;
    private const int Pbkdf2Iterations = 600_000;
    private const long MaxVaultFileBytes = 256L * 1024 * 1024;
    private static readonly byte[] VaultMagic = Encoding.ASCII.GetBytes("CMVAULT1");

    private readonly IDatabaseBackupService _backupService;
    private readonly IDbContextFactory<CampusMateDbContext>? _contextFactory;

    public EncryptedVaultService(
        IDatabaseBackupService backupService,
        IDbContextFactory<CampusMateDbContext>? contextFactory = null)
    {
        ArgumentNullException.ThrowIfNull(backupService);
        _backupService = backupService;
        _contextFactory = contextFactory;
    }

    public async Task<EncryptedVaultSummary> ExportEncryptedVaultAsync(
        string destinationVaultPath,
        string passphrase,
        CancellationToken cancellationToken = default)
    {
        ValidateInputs(destinationVaultPath, passphrase, requireMinimumPassphrase: true);

        var fullVaultPath = Path.GetFullPath(destinationVaultPath.Trim());
        var destDir = Path.GetDirectoryName(fullVaultPath);
        if (!string.IsNullOrWhiteSpace(destDir))
        {
            Directory.CreateDirectory(destDir);
        }

        var tempDbPath = Path.Combine(Path.GetTempPath(), $"cm_vault_export_{Guid.NewGuid():N}.db");
        var tempOutPath = $"{fullVaultPath}.{Guid.NewGuid():N}.tmp";

        try
        {
            await _backupService.ExportBackupAsync(tempDbPath, cancellationToken).ConfigureAwait(false);
            var plainSqliteBytes = await File.ReadAllBytesAsync(tempDbPath, cancellationToken).ConfigureAwait(false);

            var salt = RandomNumberGenerator.GetBytes(SaltBytes);
            var nonce = RandomNumberGenerator.GetBytes(NonceBytes);
            var key = DeriveKey(passphrase, salt);
            var cipherBytes = new byte[plainSqliteBytes.Length];
            var tag = new byte[TagBytes];

            try
            {
                using var aes = new AesGcm(key, TagBytes);
                aes.Encrypt(nonce, plainSqliteBytes, cipherBytes, tag, VaultMagic);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
                CryptographicOperations.ZeroMemory(plainSqliteBytes);
            }

            await using (var fs = new FileStream(tempOutPath, FileMode.Create, FileAccess.Write, FileShare.None, 65536, useAsync: true))
            {
                await fs.WriteAsync(VaultMagic, cancellationToken).ConfigureAwait(false);
                await fs.WriteAsync(salt, cancellationToken).ConfigureAwait(false);
                await fs.WriteAsync(nonce, cancellationToken).ConfigureAwait(false);
                await fs.WriteAsync(tag, cancellationToken).ConfigureAwait(false);
                await fs.WriteAsync(cipherBytes, cancellationToken).ConfigureAwait(false);
            }

            FileSecurityHelper.RestrictOwnerOnlyPermissions(tempOutPath);
            File.Move(tempOutPath, fullVaultPath, overwrite: true);
            FileSecurityHelper.RestrictOwnerOnlyPermissions(fullVaultPath);
            var len = new FileInfo(fullVaultPath).Length;
            return new EncryptedVaultSummary(fullVaultPath, len, DateTimeOffset.UtcNow);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not InputValidationException and not DatabaseOperationException)
        {
            throw DatabaseErrorTranslator.Translate(ex, "EncryptedVaultService.ExportEncryptedVaultAsync");
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            DeleteQuietly(tempDbPath);
            SqliteCipherHelper.DeleteSidecars(tempDbPath);
            DeleteQuietly(tempOutPath);
        }
    }

    public async Task<DatabaseRestoreSummary> ImportEncryptedVaultAsync(
        string sourceVaultPath,
        string passphrase,
        CancellationToken cancellationToken = default)
    {
        ValidateInputs(sourceVaultPath, passphrase, requireMinimumPassphrase: false);
        var tempDbPath = Path.Combine(Path.GetTempPath(), $"cm_vault_import_{Guid.NewGuid():N}.db");

        try
        {
            await DecryptVaultToTempDbFileAsync(sourceVaultPath, passphrase, tempDbPath, cancellationToken).ConfigureAwait(false);
            return await _backupService.RestoreBackupAsync(tempDbPath, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            DeleteQuietly(tempDbPath);
        }
    }

    public async Task<VaultSyncMergeSummary> MergeEncryptedVaultAsync(
        string sourceVaultPath,
        string passphrase,
        CancellationToken cancellationToken = default)
    {
        if (_contextFactory is null)
        {
            throw new DatabaseOperationException(
                DatabaseErrorKind.UnexpectedError,
                "Database context factory is unavailable for vault sync merge.",
                "EncryptedVaultService._contextFactory is null.");
        }

        ValidateInputs(sourceVaultPath, passphrase, requireMinimumPassphrase: false);
        var tempDbPath = Path.Combine(Path.GetTempPath(), $"cm_vault_merge_{Guid.NewGuid():N}.db");

        try
        {
            await DecryptVaultToTempDbFileAsync(sourceVaultPath, passphrase, tempDbPath, cancellationToken).ConfigureAwait(false);

            var peerConnStr = new SqliteConnectionStringBuilder
            {
                DataSource = tempDbPath,
                Mode = SqliteOpenMode.ReadWrite,
                ForeignKeys = true,
                Pooling = false,
                DefaultTimeout = 5
            }.ConnectionString;

            var peerOptions = new DbContextOptionsBuilder<CampusMateDbContext>()
                .UseSqlite(peerConnStr)
                .AddInterceptors(SqliteHardeningInterceptor.Instance)
                .Options;

            SqliteHardeningInterceptor.EnsureInitialized();
            await using var peerDb = new CampusMateDbContext(peerOptions);
            await ValidatePeerDatabaseIntegrityAsync(peerConnStr, checkForeignKeys: false, cancellationToken).ConfigureAwait(false);
            await peerDb.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
            await ValidatePeerDatabaseIntegrityAsync(peerConnStr, checkForeignKeys: true, cancellationToken).ConfigureAwait(false);

            var peerSemesters = await peerDb.Semesters.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
            var peerCourses = await peerDb.Courses.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
            var peerSchedules = await peerDb.ClassSchedules.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
            var peerAttendances = await peerDb.Attendances.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
            var peerAssignments = await peerDb.Assignments.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
            var peerExams = await peerDb.Exams.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
            var peerNotes = await peerDb.Notes.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
            var peerStudyTasks = await peerDb.StudyTasks.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
            var peerTombstones = await peerDb.SyncTombstones.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);

            await using var localDb = await _contextFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
            await using var tx = await localDb.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            var inserted = 0;
            var updated = 0;
            var skipped = 0;
            var deleted = 0;

            var localTombstones = await localDb.SyncTombstones.ToListAsync(cancellationToken).ConfigureAwait(false);
            var localTombstoneMap = localTombstones.ToDictionary(t => (t.EntityType, t.EntitySyncId));

            bool IsLocallyTombstonedNewer(string entityType, Guid syncId, DateTime peerTimestamp) =>
                syncId != Guid.Empty &&
                localTombstoneMap.TryGetValue((entityType, syncId), out var tomb) &&
                tomb.DeletedAtUtc > peerTimestamp;

            // 1. Merge Semesters (matched by immutable SyncId first, falling back to Name NOCASE)
            var localSemesters = await localDb.Semesters.ToListAsync(cancellationToken).ConfigureAwait(false);
            var semesterIdMap = new Dictionary<int, int>();
            var pendingSemesters = new List<(int PeerId, Semester Entity)>();
            foreach (var pSem in peerSemesters)
            {
                if (IsLocallyTombstonedNewer(nameof(Semester), pSem.SyncId, pSem.UpdatedAt))
                {
                    skipped++;
                    continue;
                }

                var match = FindSyncMatch(
                    localSemesters,
                    pSem.SyncId,
                    s => s.SyncId,
                    s => string.Equals(s.Name, pSem.Name, StringComparison.OrdinalIgnoreCase));
                if (match is null)
                {
                    var created = new Semester
                    {
                        SyncId = pSem.SyncId == Guid.Empty ? Guid.NewGuid() : pSem.SyncId,
                        Name = pSem.Name,
                        StartDate = pSem.StartDate,
                        EndDate = pSem.EndDate,
                        IsCurrent = false,
                        IsArchived = pSem.IsArchived,
                        CreatedAt = pSem.CreatedAt,
                        UpdatedAt = pSem.UpdatedAt
                    };
                    localDb.Semesters.Add(created);
                    localSemesters.Add(created);
                    pendingSemesters.Add((pSem.Id, created));
                    inserted++;
                }
                else
                {
                    semesterIdMap[pSem.Id] = match.Id;
                    if (IsPeerNewer(pSem.UpdatedAt, match.UpdatedAt))
                    {
                        if (!localSemesters.Any(s => s.Id != match.Id && string.Equals(s.Name, pSem.Name, StringComparison.OrdinalIgnoreCase)))
                        {
                            match.Name = pSem.Name;
                        }
                        match.StartDate = pSem.StartDate;
                        match.EndDate = pSem.EndDate;
                        match.IsArchived = pSem.IsArchived;
                        match.UpdatedAt = pSem.UpdatedAt;
                        updated++;
                    }
                    else
                    {
                        skipped++;
                    }
                }
            }
            await localDb.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            foreach (var (peerId, entity) in pendingSemesters)
            {
                semesterIdMap[peerId] = entity.Id;
            }

            // 2. Merge Courses (matched by SyncId first, falling back to SemesterId? + CourseCode NOCASE)
            var localCourses = await localDb.Courses.ToListAsync(cancellationToken).ConfigureAwait(false);
            var courseIdMap = new Dictionary<int, int>();
            var pendingCourses = new List<(int PeerId, Course Entity)>();
            foreach (var pCourse in peerCourses)
            {
                if (IsLocallyTombstonedNewer(nameof(Course), pCourse.SyncId, pCourse.UpdatedAt))
                {
                    skipped++;
                    continue;
                }

                int? mappedSemId = pCourse.SemesterId.HasValue && semesterIdMap.TryGetValue(pCourse.SemesterId.Value, out var sId)
                    ? sId
                    : null;

                var match = FindSyncMatch(
                    localCourses,
                    pCourse.SyncId,
                    c => c.SyncId,
                    c => c.SemesterId == mappedSemId &&
                         string.Equals(c.CourseCode, pCourse.CourseCode, StringComparison.OrdinalIgnoreCase));

                if (match is null)
                {
                    var created = new Course
                    {
                        SyncId = pCourse.SyncId == Guid.Empty ? Guid.NewGuid() : pCourse.SyncId,
                        CourseCode = pCourse.CourseCode,
                        CourseName = pCourse.CourseName,
                        CreditHours = pCourse.CreditHours,
                        InstructorName = pCourse.InstructorName,
                        Description = pCourse.Description,
                        SemesterId = mappedSemId,
                        TargetAttendancePercent = pCourse.TargetAttendancePercent,
                        FinalLetterGrade = pCourse.FinalLetterGrade,
                        FinalNumericScore = pCourse.FinalNumericScore,
                        ColorHex = pCourse.ColorHex,
                        CreatedAt = pCourse.CreatedAt,
                        UpdatedAt = pCourse.UpdatedAt
                    };
                    localDb.Courses.Add(created);
                    localCourses.Add(created);
                    pendingCourses.Add((pCourse.Id, created));
                    inserted++;
                }
                else
                {
                    courseIdMap[pCourse.Id] = match.Id;
                    if (IsPeerNewer(pCourse.UpdatedAt, match.UpdatedAt))
                    {
                        if (!localCourses.Any(c => c.Id != match.Id && c.SemesterId == match.SemesterId && string.Equals(c.CourseCode, pCourse.CourseCode, StringComparison.OrdinalIgnoreCase)))
                        {
                            match.CourseCode = pCourse.CourseCode;
                        }
                        match.CourseName = pCourse.CourseName;
                        match.CreditHours = pCourse.CreditHours;
                        match.InstructorName = pCourse.InstructorName;
                        match.Description = pCourse.Description;
                        match.TargetAttendancePercent = pCourse.TargetAttendancePercent;
                        match.FinalLetterGrade = pCourse.FinalLetterGrade;
                        match.FinalNumericScore = pCourse.FinalNumericScore;
                        match.ColorHex = pCourse.ColorHex;
                        match.UpdatedAt = pCourse.UpdatedAt;
                        updated++;
                    }
                    else
                    {
                        skipped++;
                    }
                }
            }
            await localDb.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            foreach (var (peerId, entity) in pendingCourses)
            {
                courseIdMap[peerId] = entity.Id;
            }

            // 3. Merge ClassSchedules (SyncId first, two-pass conflict check allowing safe weekday slot swaps)
            var localSchedules = await localDb.ClassSchedules.ToListAsync(cancellationToken).ConfigureAwait(false);
            var deferredSchedules = new List<(ClassSchedule Peer, int LocalCourseId, ClassSchedule? Match)>();

            void TryMergeSchedule(ClassSchedule pSched, int localCourseId, ClassSchedule? match, IReadOnlySet<ClassSchedule>? vacatingSlots)
            {
                bool Overlaps(ClassSchedule? ignore, Func<ClassSchedule, bool> check) =>
                    localSchedules.Any(s =>
                        !ReferenceEquals(s, ignore) &&
                        (vacatingSlots is null || !vacatingSlots.Contains(s)) &&
                        check(s));

                if (match is null)
                {
                    if (Overlaps(null, s => s.DayOfWeek == pSched.DayOfWeek && pSched.StartTime < s.EndTime && pSched.EndTime > s.StartTime))
                    {
                        if (vacatingSlots is null)
                        {
                            deferredSchedules.Add((pSched, localCourseId, null));
                        }
                        else
                        {
                            skipped++;
                        }
                        return;
                    }

                    var created = new ClassSchedule
                    {
                        SyncId = pSched.SyncId == Guid.Empty ? Guid.NewGuid() : pSched.SyncId,
                        CourseId = localCourseId,
                        DayOfWeek = pSched.DayOfWeek,
                        SessionKind = pSched.SessionKind,
                        StartTime = pSched.StartTime,
                        EndTime = pSched.EndTime,
                        Room = pSched.Room,
                        CreatedAt = pSched.CreatedAt,
                        UpdatedAt = pSched.UpdatedAt
                    };
                    localDb.ClassSchedules.Add(created);
                    localSchedules.Add(created);
                    inserted++;
                    return;
                }

                if (!IsPeerNewer(pSched.UpdatedAt, match.UpdatedAt))
                {
                    skipped++;
                    return;
                }

                if (Overlaps(match, s => s.DayOfWeek == pSched.DayOfWeek && pSched.StartTime < s.EndTime && pSched.EndTime > s.StartTime))
                {
                    if (vacatingSlots is null)
                    {
                        deferredSchedules.Add((pSched, localCourseId, match));
                    }
                    else
                    {
                        skipped++;
                    }
                    return;
                }

                match.DayOfWeek = pSched.DayOfWeek;
                match.StartTime = pSched.StartTime;
                match.EndTime = pSched.EndTime;
                match.Room = pSched.Room;
                match.SessionKind = pSched.SessionKind;
                match.UpdatedAt = pSched.UpdatedAt;
                updated++;
            }

            foreach (var pSched in peerSchedules)
            {
                if (IsLocallyTombstonedNewer(nameof(ClassSchedule), pSched.SyncId, pSched.UpdatedAt) ||
                    !courseIdMap.TryGetValue(pSched.CourseId, out var localCourseId))
                {
                    if (IsLocallyTombstonedNewer(nameof(ClassSchedule), pSched.SyncId, pSched.UpdatedAt))
                    {
                        skipped++;
                    }
                    continue;
                }

                var match = FindSyncMatch(
                    localSchedules,
                    pSched.SyncId,
                    s => s.SyncId,
                    s => s.CourseId == localCourseId &&
                         s.DayOfWeek == pSched.DayOfWeek &&
                         s.StartTime == pSched.StartTime);
                TryMergeSchedule(pSched, localCourseId, match, vacatingSlots: null);
            }

            if (deferredSchedules.Count > 0)
            {
                var vacating = deferredSchedules
                    .Where(d => d.Match is not null && IsPeerNewer(d.Peer.UpdatedAt, d.Match.UpdatedAt))
                    .Select(d => d.Match!)
                    .ToHashSet();
                var acceptedTargets = new List<ClassSchedule>();

                foreach (var (pSched, localCourseId, match) in deferredSchedules)
                {
                    var collidesWithAccepted = acceptedTargets.Any(a =>
                        a.DayOfWeek == pSched.DayOfWeek &&
                        pSched.StartTime < a.EndTime &&
                        pSched.EndTime > a.StartTime);
                    if (collidesWithAccepted)
                    {
                        skipped++;
                        continue;
                    }

                    TryMergeSchedule(pSched, localCourseId, match, vacating);
                    acceptedTargets.Add(pSched);
                }
            }

            // 4. Merge Attendances (SyncId first, falling back to CourseId + ClassDate + SessionType)
            var localAttendances = await localDb.Attendances.ToListAsync(cancellationToken).ConfigureAwait(false);
            foreach (var pAtt in peerAttendances)
            {
                if (IsLocallyTombstonedNewer(nameof(Attendance), pAtt.SyncId, pAtt.UpdatedAt))
                {
                    skipped++;
                    continue;
                }

                if (!courseIdMap.TryGetValue(pAtt.CourseId, out var localCourseId))
                {
                    continue;
                }

                var match = FindSyncMatch(
                    localAttendances,
                    pAtt.SyncId,
                    a => a.SyncId,
                    a => a.CourseId == localCourseId &&
                         a.ClassDate == pAtt.ClassDate &&
                         a.SessionType == pAtt.SessionType);

                if (match is null)
                {
                    var created = new Attendance
                    {
                        SyncId = pAtt.SyncId == Guid.Empty ? Guid.NewGuid() : pAtt.SyncId,
                        CourseId = localCourseId,
                        ClassDate = pAtt.ClassDate,
                        SessionType = pAtt.SessionType,
                        Status = pAtt.Status,
                        Remarks = pAtt.Remarks,
                        CreatedAt = pAtt.CreatedAt,
                        UpdatedAt = pAtt.UpdatedAt
                    };
                    localDb.Attendances.Add(created);
                    localAttendances.Add(created);
                    inserted++;
                }
                else if (IsPeerNewer(pAtt.UpdatedAt, match.UpdatedAt))
                {
                    match.Status = pAtt.Status;
                    match.Remarks = pAtt.Remarks;
                    match.UpdatedAt = pAtt.UpdatedAt;
                    updated++;
                }
                else
                {
                    skipped++;
                }
            }

            // 5. Merge Assignments (SyncId first, falling back to CourseId + Title NOCASE)
            var localAssignments = await localDb.Assignments.ToListAsync(cancellationToken).ConfigureAwait(false);
            var assignmentIdMap = new Dictionary<int, int>();
            var pendingAssignments = new List<(int PeerId, Assignment Entity)>();
            foreach (var pAssign in peerAssignments)
            {
                if (IsLocallyTombstonedNewer(nameof(Assignment), pAssign.SyncId, pAssign.UpdatedAt))
                {
                    skipped++;
                    continue;
                }

                if (!courseIdMap.TryGetValue(pAssign.CourseId, out var localCourseId))
                {
                    continue;
                }

                var match = FindSyncMatch(
                    localAssignments,
                    pAssign.SyncId,
                    a => a.SyncId,
                    a => a.CourseId == localCourseId &&
                         string.Equals(a.Title, pAssign.Title, StringComparison.OrdinalIgnoreCase));

                if (match is null)
                {
                    var created = new Assignment
                    {
                        SyncId = pAssign.SyncId == Guid.Empty ? Guid.NewGuid() : pAssign.SyncId,
                        CourseId = localCourseId,
                        Title = pAssign.Title,
                        Description = pAssign.Description,
                        DueDate = pAssign.DueDate,
                        DueTime = pAssign.DueTime,
                        Priority = pAssign.Priority,
                        Status = pAssign.Status,
                        ObtainedMarks = pAssign.ObtainedMarks,
                        MaxMarks = pAssign.MaxMarks,
                        WeightPercentage = pAssign.WeightPercentage,
                        CreatedAt = pAssign.CreatedAt,
                        UpdatedAt = pAssign.UpdatedAt
                    };
                    localDb.Assignments.Add(created);
                    localAssignments.Add(created);
                    pendingAssignments.Add((pAssign.Id, created));
                    inserted++;
                }
                else
                {
                    assignmentIdMap[pAssign.Id] = match.Id;
                    if (IsPeerNewer(pAssign.UpdatedAt, match.UpdatedAt))
                    {
                        match.Title = pAssign.Title;
                        match.Description = pAssign.Description;
                        match.DueDate = pAssign.DueDate;
                        match.DueTime = pAssign.DueTime;
                        match.Priority = pAssign.Priority;
                        match.Status = pAssign.Status;
                        match.ObtainedMarks = pAssign.ObtainedMarks;
                        match.MaxMarks = pAssign.MaxMarks;
                        match.WeightPercentage = pAssign.WeightPercentage;
                        match.UpdatedAt = pAssign.UpdatedAt;
                        updated++;
                    }
                    else
                    {
                        skipped++;
                    }
                }
            }
            await localDb.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            foreach (var (peerId, entity) in pendingAssignments)
            {
                assignmentIdMap[peerId] = entity.Id;
            }

            // 6. Merge Exams (SyncId first, falling back to CourseId + ExamType + Title NOCASE)
            var localExams = await localDb.Exams.ToListAsync(cancellationToken).ConfigureAwait(false);
            var examIdMap = new Dictionary<int, int>();
            var pendingExams = new List<(int PeerId, Exam Entity)>();
            foreach (var pExam in peerExams)
            {
                if (IsLocallyTombstonedNewer(nameof(Exam), pExam.SyncId, pExam.UpdatedAt))
                {
                    skipped++;
                    continue;
                }

                if (!courseIdMap.TryGetValue(pExam.CourseId, out var localCourseId))
                {
                    continue;
                }

                var match = FindSyncMatch(
                    localExams,
                    pExam.SyncId,
                    e => e.SyncId,
                    e => e.CourseId == localCourseId &&
                         e.ExamType == pExam.ExamType &&
                         string.Equals(e.Title, pExam.Title, StringComparison.OrdinalIgnoreCase));

                if (match is null)
                {
                    var created = new Exam
                    {
                        SyncId = pExam.SyncId == Guid.Empty ? Guid.NewGuid() : pExam.SyncId,
                        CourseId = localCourseId,
                        Title = pExam.Title,
                        ExamType = pExam.ExamType,
                        ExamDate = pExam.ExamDate,
                        StartTime = pExam.StartTime,
                        DurationMinutes = pExam.DurationMinutes,
                        Location = pExam.Location,
                        Notes = pExam.Notes,
                        ObtainedMarks = pExam.ObtainedMarks,
                        MaxMarks = pExam.MaxMarks,
                        WeightPercentage = pExam.WeightPercentage,
                        CreatedAt = pExam.CreatedAt,
                        UpdatedAt = pExam.UpdatedAt
                    };
                    localDb.Exams.Add(created);
                    localExams.Add(created);
                    pendingExams.Add((pExam.Id, created));
                    inserted++;
                }
                else
                {
                    examIdMap[pExam.Id] = match.Id;
                    if (IsPeerNewer(pExam.UpdatedAt, match.UpdatedAt))
                    {
                        match.Title = pExam.Title;
                        match.ExamDate = pExam.ExamDate;
                        match.StartTime = pExam.StartTime;
                        match.DurationMinutes = pExam.DurationMinutes;
                        match.Location = pExam.Location;
                        match.Notes = pExam.Notes;
                        match.ObtainedMarks = pExam.ObtainedMarks;
                        match.MaxMarks = pExam.MaxMarks;
                        match.WeightPercentage = pExam.WeightPercentage;
                        match.UpdatedAt = pExam.UpdatedAt;
                        updated++;
                    }
                    else
                    {
                        skipped++;
                    }
                }
            }
            await localDb.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            foreach (var (peerId, entity) in pendingExams)
            {
                examIdMap[peerId] = entity.Id;
            }

            // 7. Merge Notes (SyncId first, falling back to CourseId? + Title NOCASE)
            var localNotes = await localDb.Notes.ToListAsync(cancellationToken).ConfigureAwait(false);
            foreach (var pNote in peerNotes)
            {
                if (IsLocallyTombstonedNewer(nameof(Note), pNote.SyncId, pNote.UpdatedAt))
                {
                    skipped++;
                    continue;
                }

                int? mappedCourseId = pNote.CourseId.HasValue && courseIdMap.TryGetValue(pNote.CourseId.Value, out var cId)
                    ? cId
                    : null;

                var match = FindSyncMatch(
                    localNotes,
                    pNote.SyncId,
                    n => n.SyncId,
                    n => n.CourseId == mappedCourseId &&
                         string.Equals(n.Title, pNote.Title, StringComparison.OrdinalIgnoreCase));

                if (match is null)
                {
                    var created = new Note
                    {
                        SyncId = pNote.SyncId == Guid.Empty ? Guid.NewGuid() : pNote.SyncId,
                        CourseId = mappedCourseId,
                        Title = pNote.Title,
                        Content = pNote.Content,
                        Tags = pNote.Tags,
                        IsPinned = pNote.IsPinned,
                        CreatedAt = pNote.CreatedAt,
                        UpdatedAt = pNote.UpdatedAt
                    };
                    localDb.Notes.Add(created);
                    localNotes.Add(created);
                    inserted++;
                }
                else if (IsPeerNewer(pNote.UpdatedAt, match.UpdatedAt))
                {
                    match.Title = pNote.Title;
                    match.Content = pNote.Content;
                    match.Tags = pNote.Tags;
                    match.IsPinned = pNote.IsPinned;
                    match.UpdatedAt = pNote.UpdatedAt;
                    updated++;
                }
                else
                {
                    skipped++;
                }
            }

            // 8. Merge StudyTasks (SyncId first, falling back to CourseId? + Title NOCASE)
            var localTasks = await localDb.StudyTasks.ToListAsync(cancellationToken).ConfigureAwait(false);
            foreach (var pTask in peerStudyTasks)
            {
                if (IsLocallyTombstonedNewer(nameof(StudyTask), pTask.SyncId, pTask.UpdatedAt))
                {
                    skipped++;
                    continue;
                }

                int? mappedCourseId = pTask.CourseId.HasValue && courseIdMap.TryGetValue(pTask.CourseId.Value, out var cId)
                    ? cId
                    : null;
                int? mappedAssignId = pTask.AssignmentId.HasValue && assignmentIdMap.TryGetValue(pTask.AssignmentId.Value, out var aId)
                    ? aId
                    : null;
                int? mappedExamId = pTask.ExamId.HasValue && examIdMap.TryGetValue(pTask.ExamId.Value, out var eId)
                    ? eId
                    : null;

                var match = FindSyncMatch(
                    localTasks,
                    pTask.SyncId,
                    t => t.SyncId,
                    t => t.CourseId == mappedCourseId &&
                         string.Equals(t.Title, pTask.Title, StringComparison.OrdinalIgnoreCase));

                if (match is null)
                {
                    var created = new StudyTask
                    {
                        SyncId = pTask.SyncId == Guid.Empty ? Guid.NewGuid() : pTask.SyncId,
                        CourseId = mappedCourseId,
                        AssignmentId = mappedAssignId,
                        ExamId = mappedExamId,
                        Title = pTask.Title,
                        Description = pTask.Description,
                        DueDate = pTask.DueDate,
                        Priority = pTask.Priority,
                        EstimatedMinutes = pTask.EstimatedMinutes,
                        LoggedFocusMinutes = pTask.LoggedFocusMinutes,
                        RecurrenceRule = pTask.RecurrenceRule,
                        IsCompleted = pTask.IsCompleted,
                        CreatedAt = pTask.CreatedAt,
                        UpdatedAt = pTask.UpdatedAt
                    };
                    localDb.StudyTasks.Add(created);
                    localTasks.Add(created);
                    inserted++;
                }
                else if (IsPeerNewer(pTask.UpdatedAt, match.UpdatedAt))
                {
                    match.Title = pTask.Title;
                    match.Description = pTask.Description;
                    match.DueDate = pTask.DueDate;
                    match.Priority = pTask.Priority;
                    match.EstimatedMinutes = pTask.EstimatedMinutes;
                    match.LoggedFocusMinutes = Math.Max(match.LoggedFocusMinutes, pTask.LoggedFocusMinutes);
                    match.RecurrenceRule = pTask.RecurrenceRule;
                    match.IsCompleted = pTask.IsCompleted;
                    match.UpdatedAt = pTask.UpdatedAt;
                    updated++;
                }
                else
                {
                    skipped++;
                }
            }

            // 9. Reconcile peer deletion tombstones in child-to-parent order
            if (peerTombstones.Count > 0)
            {
                static int DeleteOrder(string entityType) => entityType switch
                {
                    nameof(StudyTask) => 0,
                    nameof(Note) => 1,
                    nameof(Exam) => 2,
                    nameof(Assignment) => 3,
                    nameof(Attendance) => 4,
                    nameof(ClassSchedule) => 5,
                    nameof(Course) => 6,
                    nameof(Semester) => 7,
                    _ => 8
                };

                await localDb.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

                foreach (var pTomb in peerTombstones.OrderBy(t => DeleteOrder(t.EntityType)))
                {
                    var removedHere = pTomb.EntityType switch
                    {
                        nameof(StudyTask) => TryRemoveBySyncId(localDb.StudyTasks, localTasks, pTomb.EntitySyncId, t => t.SyncId, t => t.UpdatedAt, pTomb.DeletedAtUtc),
                        nameof(Note) => TryRemoveBySyncId(localDb.Notes, localNotes, pTomb.EntitySyncId, n => n.SyncId, n => n.UpdatedAt, pTomb.DeletedAtUtc),
                        nameof(Exam) => !localTasks.Any(st => st.ExamId.HasValue && localExams.Any(e => e.SyncId == pTomb.EntitySyncId && e.Id == st.ExamId.Value)) &&
                                        TryRemoveBySyncId(localDb.Exams, localExams, pTomb.EntitySyncId, e => e.SyncId, e => e.UpdatedAt, pTomb.DeletedAtUtc),
                        nameof(Assignment) => !localTasks.Any(st => st.AssignmentId.HasValue && localAssignments.Any(a => a.SyncId == pTomb.EntitySyncId && a.Id == st.AssignmentId.Value)) &&
                                              TryRemoveBySyncId(localDb.Assignments, localAssignments, pTomb.EntitySyncId, a => a.SyncId, a => a.UpdatedAt, pTomb.DeletedAtUtc),
                        nameof(Attendance) => TryRemoveBySyncId(localDb.Attendances, localAttendances, pTomb.EntitySyncId, a => a.SyncId, a => a.UpdatedAt, pTomb.DeletedAtUtc),
                        nameof(ClassSchedule) => TryRemoveBySyncId(localDb.ClassSchedules, localSchedules, pTomb.EntitySyncId, s => s.SyncId, s => s.UpdatedAt, pTomb.DeletedAtUtc),
                        nameof(Course) => TryRemoveCourseIfChildFree(localDb, localCourses, localSchedules, localAttendances, localAssignments, localExams, pTomb),
                        nameof(Semester) => TryRemoveSemesterIfChildFree(localDb, localSemesters, localCourses, pTomb),
                        _ => false
                    };

                    if (removedHere)
                    {
                        deleted++;
                    }

                    var stillActiveLocally = !removedHere && pTomb.EntityType switch
                    {
                        nameof(StudyTask) => localTasks.Any(t => t.SyncId == pTomb.EntitySyncId),
                        nameof(Note) => localNotes.Any(n => n.SyncId == pTomb.EntitySyncId),
                        nameof(Exam) => localExams.Any(e => e.SyncId == pTomb.EntitySyncId),
                        nameof(Assignment) => localAssignments.Any(a => a.SyncId == pTomb.EntitySyncId),
                        nameof(Attendance) => localAttendances.Any(a => a.SyncId == pTomb.EntitySyncId),
                        nameof(ClassSchedule) => localSchedules.Any(s => s.SyncId == pTomb.EntitySyncId),
                        nameof(Course) => localCourses.Any(c => c.SyncId == pTomb.EntitySyncId),
                        nameof(Semester) => localSemesters.Any(s => s.SyncId == pTomb.EntitySyncId),
                        _ => false
                    };

                    if (stillActiveLocally)
                    {
                        continue;
                    }

                    if (localTombstoneMap.TryGetValue((pTomb.EntityType, pTomb.EntitySyncId), out var existingTomb))
                    {
                        if (pTomb.DeletedAtUtc > existingTomb.DeletedAtUtc)
                        {
                            existingTomb.DeletedAtUtc = pTomb.DeletedAtUtc;
                        }
                    }
                    else
                    {
                        var addedTomb = new SyncTombstone
                        {
                            EntityType = pTomb.EntityType,
                            EntitySyncId = pTomb.EntitySyncId,
                            DeletedAtUtc = pTomb.DeletedAtUtc
                        };
                        localDb.SyncTombstones.Add(addedTomb);
                        localTombstoneMap[(addedTomb.EntityType, addedTomb.EntitySyncId)] = addedTomb;
                    }
                }
            }

            await localDb.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            await tx.CommitAsync(cancellationToken).ConfigureAwait(false);

            return new VaultSyncMergeSummary(inserted, updated, skipped, DateTimeOffset.UtcNow, deleted);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not InputValidationException and not DatabaseOperationException)
        {
            throw DatabaseErrorTranslator.Translate(ex, "EncryptedVaultService.MergeEncryptedVaultAsync");
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            DeleteQuietly(tempDbPath);
            SqliteCipherHelper.DeleteSidecars(tempDbPath);
        }
    }

    private static TEntity? FindSyncMatch<TEntity>(
        IReadOnlyList<TEntity> localItems,
        Guid peerSyncId,
        Func<TEntity, Guid> getSyncId,
        Func<TEntity, bool> fallbackPredicate) where TEntity : class
    {
        if (peerSyncId != Guid.Empty)
        {
            foreach (var item in localItems)
            {
                if (getSyncId(item) == peerSyncId)
                {
                    return item;
                }
            }
        }

        return localItems.FirstOrDefault(fallbackPredicate);
    }

    private static async Task ValidatePeerDatabaseIntegrityAsync(
        string connectionString,
        bool checkForeignKeys,
        CancellationToken cancellationToken)
    {
        await using var conn = new SqliteConnection(connectionString);
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);

        await using (var integrityCmd = conn.CreateCommand())
        {
            integrityCmd.CommandText = "PRAGMA integrity_check;";
            var result = (await integrityCmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))?.ToString();
            if (!string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase))
            {
                throw new InputValidationException($"The selected .cmvault database failed integrity verification ({result}).");
            }
        }

        if (checkForeignKeys)
        {
            await using var fkCmd = conn.CreateCommand();
            fkCmd.CommandText = "PRAGMA foreign_key_check;";
            await using var reader = await fkCmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                throw new InputValidationException("The selected .cmvault database failed referential foreign-key verification.");
            }
        }
    }

    private static bool TryRemoveBySyncId<TEntity>(
        DbSet<TEntity> dbSet,
        List<TEntity> cachedList,
        Guid syncId,
        Func<TEntity, Guid> getSyncId,
        Func<TEntity, DateTime> getUpdatedAt,
        DateTime peerDeletedAtUtc) where TEntity : class
    {
        var target = cachedList.FirstOrDefault(e => getSyncId(e) == syncId);
        if (target is null || IsPeerNewer(getUpdatedAt(target), peerDeletedAtUtc))
        {
            return false;
        }

        dbSet.Remove(target);
        cachedList.Remove(target);
        return true;
    }

    private static bool TryRemoveCourseIfChildFree(
        CampusMateDbContext localDb,
        List<Course> localCourses,
        List<ClassSchedule> localSchedules,
        List<Attendance> localAttendances,
        List<Assignment> localAssignments,
        List<Exam> localExams,
        SyncTombstone tombstone)
    {
        var target = localCourses.FirstOrDefault(c => c.SyncId == tombstone.EntitySyncId);
        if (target is null || IsPeerNewer(target.UpdatedAt, tombstone.DeletedAtUtc))
        {
            return false;
        }

        var hasChildren =
            localSchedules.Any(s => s.CourseId == target.Id) ||
            localAttendances.Any(a => a.CourseId == target.Id) ||
            localAssignments.Any(a => a.CourseId == target.Id) ||
            localExams.Any(e => e.CourseId == target.Id);
        if (hasChildren)
        {
            return false;
        }

        localDb.Courses.Remove(target);
        localCourses.Remove(target);
        return true;
    }

    private static bool TryRemoveSemesterIfChildFree(
        CampusMateDbContext localDb,
        List<Semester> localSemesters,
        List<Course> localCourses,
        SyncTombstone tombstone)
    {
        var target = localSemesters.FirstOrDefault(s => s.SyncId == tombstone.EntitySyncId);
        if (target is null || IsPeerNewer(target.UpdatedAt, tombstone.DeletedAtUtc))
        {
            return false;
        }

        if (localCourses.Any(c => c.SemesterId == target.Id))
        {
            return false;
        }

        localDb.Semesters.Remove(target);
        localSemesters.Remove(target);
        return true;
    }

    private static bool IsPeerNewer(DateTime peerUtc, DateTime localUtc) =>
        peerUtc > localUtc.AddMilliseconds(50);

    private static async Task DecryptVaultToTempDbFileAsync(
        string sourceVaultPath,
        string passphrase,
        string tempDbPath,
        CancellationToken cancellationToken)
    {
        var fullVaultPath = Path.GetFullPath(sourceVaultPath.Trim());
        var vaultInfo = new FileInfo(fullVaultPath);
        if (!vaultInfo.Exists)
        {
            throw new InputValidationException("The selected encrypted .cmvault file could not be found.");
        }

        if (vaultInfo.Length > MaxVaultFileBytes)
        {
            throw new InputValidationException("The selected encrypted .cmvault archive exceeds the 256 MB safety limit.");
        }

        var headerLen = VaultMagic.Length + SaltBytes + NonceBytes + TagBytes;
        var allBytes = await File.ReadAllBytesAsync(fullVaultPath, cancellationToken).ConfigureAwait(false);
        if (allBytes.Length <= headerLen + 32)
        {
            throw new InputValidationException("The selected file is too small or is not a valid CampusMate .cmvault archive.");
        }

        if (!allBytes.AsSpan(0, VaultMagic.Length).SequenceEqual(VaultMagic))
        {
            throw new InputValidationException("Unrecognized vault format. Choose an authentic .cmvault file exported by CampusMate.");
        }

        var offset = VaultMagic.Length;
        var salt = allBytes.AsSpan(offset, SaltBytes).ToArray();
        offset += SaltBytes;
        var nonce = allBytes.AsSpan(offset, NonceBytes);
        offset += NonceBytes;
        var tag = allBytes.AsSpan(offset, TagBytes);
        offset += TagBytes;
        var cipher = allBytes.AsSpan(offset);

        var key = DeriveKey(passphrase, salt);
        var plaintext = new byte[cipher.Length];

        try
        {
            try
            {
                using var aes = new AesGcm(key, TagBytes);
                aes.Decrypt(nonce, cipher, tag, plaintext, VaultMagic);
            }
            catch (CryptographicException)
            {
                throw new InputValidationException("Incorrect vault passphrase or corrupted .cmvault file.");
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
            }

            await FileSecurityHelper.WriteAllBytesRestrictedAsync(tempDbPath, plaintext, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(salt);
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    private static byte[] DeriveKey(string passphrase, byte[] salt)
    {
        var passphraseBytes = Encoding.UTF8.GetBytes(passphrase);
        try
        {
            return Rfc2898DeriveBytes.Pbkdf2(
                passphraseBytes,
                salt,
                Pbkdf2Iterations,
                HashAlgorithmName.SHA256,
                KeyBytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passphraseBytes);
        }
    }

    private static void ValidateInputs(string path, string passphrase, bool requireMinimumPassphrase)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new InputValidationException("Choose a valid .cmvault file path.");
        }

        if (string.IsNullOrEmpty(passphrase))
        {
            throw new InputValidationException("Enter a vault encryption passphrase.");
        }

        if (requireMinimumPassphrase && passphrase.Length < 8)
        {
            throw new InputValidationException("Vault passphrase must be at least 8 characters long.");
        }
    }

    private static void DeleteQuietly(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Ignore temp cleanup failure.
        }
    }
}

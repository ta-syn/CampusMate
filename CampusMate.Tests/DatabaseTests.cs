using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

public sealed class DatabaseTests : IDisposable
{
    private readonly string _tempDbPath;
    private readonly ServiceProvider _provider;

    public DatabaseTests()
    {
        _tempDbPath = Path.Combine(
            Path.GetTempPath(),
            "CampusMateTests",
            $"campusmate_test_{Guid.NewGuid():N}.db");

        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, _tempDbPath);
        _provider = services.BuildServiceProvider();
    }

    public void Dispose()
    {
        _provider.Dispose();
        var dir = Path.GetDirectoryName(_tempDbPath);
        if (dir is not null && Directory.Exists(dir))
        {
            foreach (var file in Directory.GetFiles(dir, $"{Path.GetFileName(_tempDbPath)}*"))
            {
                try { File.Delete(file); } catch { /* ignore temp cleanup races */ }
            }
        }
    }

    [Fact]
    public void DefaultDatabasePath_PointsToApplicationDataOutsideSourceAndBuildFolders()
    {
        var defaultPath = DatabasePathProvider.GetDefaultDatabaseFilePath();

        Assert.EndsWith(Path.Combine("CampusMate", "campusmate.db"), defaultPath);
        Assert.DoesNotContain("/bin/", defaultPath);
        Assert.DoesNotContain("/obj/", defaultPath);
        if (OperatingSystem.IsMacOS())
        {
            Assert.Contains(Path.Combine("Library", "Application Support", "CampusMate"), defaultPath);
        }
        else if (OperatingSystem.IsWindows())
        {
            Assert.Contains(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), defaultPath);
        }
    }

    [Fact]
    public async Task InitializeAsync_CreatesDatabaseAndAllEightTables_AndIsIdempotent()
    {
        var ct = TestContext.Current.CancellationToken;
        var initializer = _provider.GetRequiredService<IDatabaseInitializer>();
        var dbService = _provider.GetRequiredService<IDatabaseService>();

        var status = await initializer.InitializeAsync(ct);
        var tables = await dbService.GetTableNamesAsync(ct);

        Assert.True(status.IsConnected);
        Assert.True(status.DatabaseFileExists);
        Assert.Equal(_tempDbPath, status.DatabasePath);
        Assert.Equal(10, status.TableCount);
        Assert.Equal(0, status.PendingMigrationsCount);
        Assert.True(status.AppliedMigrationsCount >= 1);

        Assert.Equal(
            ["Assignments", "Attendances", "ClassSchedules", "Courses", "Exams", "Notes", "Semesters", "Students", "StudyTasks", "SyncTombstones"],
            tables);

        // Insert a record, then verify running InitializeAsync again preserves existing data
        await dbService.ExecuteInTransactionAsync(ctx =>
        {
            ctx.StudyTasks.Add(new StudyTask { Title = "Keep Across Startup" });
            return Task.CompletedTask;
        }, ct);

        var secondStatus = await initializer.InitializeAsync(ct);
        Assert.Equal(10, secondStatus.TableCount);

        var factory = _provider.GetRequiredService<IDbContextFactory<CampusMateDbContext>>();
        await using var verifyCtx = await factory.CreateDbContextAsync(ct);
        Assert.Single(await verifyCtx.StudyTasks.ToListAsync(ct));
    }

    [Fact]
    public async Task AllEightEntities_PersistAcrossReopenedDbContext()
    {
        var ct = TestContext.Current.CancellationToken;
        var initializer = _provider.GetRequiredService<IDatabaseInitializer>();
        await initializer.InitializeAsync(ct);

        var factory = _provider.GetRequiredService<IDbContextFactory<CampusMateDbContext>>();

        await using (var writeCtx = await factory.CreateDbContextAsync(ct))
        {
            var student = new Student
            {
                FullName = "Nishan",
                StudentId = "2023-1-60-001",
                Email = "nishan@university.edu",
                Department = "CSE",
                University = "CampusMate University",
                Semester = "Fall 2026"
            };

            var course = new Course
            {
                CourseCode = "CSE 3101",
                CourseName = "Software Engineering",
                CreditHours = 3.0,
                InstructorName = "Dr. Rahman",
                Description = "MVVM & desktop software architecture"
            };

            writeCtx.Students.Add(student);
            writeCtx.Courses.Add(course);
            await writeCtx.SaveChangesAsync(ct);

            writeCtx.ClassSchedules.Add(new ClassSchedule
            {
                CourseId = course.Id,
                DayOfWeek = DayOfWeek.Monday,
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(10, 20),
                Room = "Room 402"
            });

            writeCtx.Attendances.Add(new Attendance
            {
                CourseId = course.Id,
                ClassDate = new DateOnly(2026, 11, 28),
                Status = AttendanceStatus.Present,
                Remarks = "On time"
            });

            writeCtx.Assignments.Add(new Assignment
            {
                CourseId = course.Id,
                Title = "Database Schema ER Diagram",
                DueDate = DateTime.UtcNow.AddDays(3),
                Status = AssignmentStatus.InProgress,
                Priority = TaskPriority.High
            });

            writeCtx.Exams.Add(new Exam
            {
                CourseId = course.Id,
                Title = "Midterm Examination",
                ExamDate = DateTime.UtcNow.AddDays(14),
                ExamType = ExamType.Midterm,
                Location = "Main Hall"
            });

            writeCtx.Notes.AddRange(
                new Note
                {
                    CourseId = course.Id,
                    Title = "EF Core Migrations Notes",
                    Content = "Use dotnet ef migrations add..."
                },
                new Note
                {
                    CourseId = null,
                    Title = "Standalone Semester Goal",
                    Content = "Maintain >= 90% attendance"
                });

            writeCtx.StudyTasks.Add(new StudyTask
            {
                Title = "Review Foreign Key Constraints",
                Priority = TaskPriority.High,
                IsCompleted = false
            });

            await writeCtx.SaveChangesAsync(ct);
        }

        // Reopen a fresh DbContext and verify everything persisted
        await using var readCtx = await factory.CreateDbContextAsync(ct);

        var loadedStudent = await readCtx.Students.SingleAsync(ct);
        Assert.Equal("2023-1-60-001", loadedStudent.StudentId);

        var loadedCourse = await readCtx.Courses
            .Include(c => c.ClassSchedules)
            .Include(c => c.Attendances)
            .Include(c => c.Assignments)
            .Include(c => c.Exams)
            .Include(c => c.Notes)
            .SingleAsync(ct);

        Assert.Equal("CSE 3101", loadedCourse.CourseCode);
        Assert.Single(loadedCourse.ClassSchedules);
        Assert.Equal(DayOfWeek.Monday, loadedCourse.ClassSchedules.First().DayOfWeek);
        Assert.Single(loadedCourse.Attendances);
        Assert.Equal(AttendanceStatus.Present, loadedCourse.Attendances.First().Status);
        Assert.Single(loadedCourse.Assignments);
        Assert.Equal(TaskPriority.High, loadedCourse.Assignments.First().Priority);
        Assert.Single(loadedCourse.Exams);
        Assert.Equal(ExamType.Midterm, loadedCourse.Exams.First().ExamType);
        Assert.Single(loadedCourse.Notes);

        var allNotes = await readCtx.Notes.ToListAsync(ct);
        Assert.Equal(2, allNotes.Count);
        Assert.Contains(allNotes, n => n.CourseId is null && n.Title == "Standalone Semester Goal");
        Assert.Single(await readCtx.StudyTasks.ToListAsync(ct));
    }

    [Fact]
    public async Task UniqueAndCheckConstraints_RejectInvalidOrDuplicateDataWithFriendlyExceptions()
    {
        var ct = TestContext.Current.CancellationToken;
        await _provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync(ct);
        var dbService = _provider.GetRequiredService<IDatabaseService>();

        await dbService.ExecuteInTransactionAsync(ctx =>
        {
            ctx.Students.Add(new Student
            {
                FullName = "Student A",
                StudentId = "S-100",
                Email = "a@uni.edu",
                Department = "CSE",
                University = "Uni",
                Semester = "Fall 2026"
            });
            ctx.Courses.Add(new Course
            {
                CourseCode = "CSE 101",
                CourseName = "Intro to CS",
                CreditHours = 3.0
            });
            return Task.CompletedTask;
        }, ct);

        // Duplicate StudentId
        var dupStudentEx = await Assert.ThrowsAsync<DatabaseOperationException>(() =>
            dbService.ExecuteInTransactionAsync(ctx =>
            {
                ctx.Students.Add(new Student
                {
                    FullName = "Student B",
                    StudentId = "S-100",
                    Email = "b@uni.edu",
                    Department = "CSE",
                    University = "Uni",
                    Semester = "Fall 2026"
                });
                return Task.CompletedTask;
            }, ct));
        Assert.Equal(DatabaseErrorKind.DuplicateRecord, dupStudentEx.ErrorKind);

        // Duplicate Attendance for same Course + ClassDate
        var factory = _provider.GetRequiredService<IDbContextFactory<CampusMateDbContext>>();
        int courseId;
        await using (var ctx = await factory.CreateDbContextAsync(ct))
        {
            courseId = (await ctx.Courses.SingleAsync(ct)).Id;
        }

        await dbService.ExecuteInTransactionAsync(ctx =>
        {
            ctx.Attendances.Add(new Attendance
            {
                CourseId = courseId,
                ClassDate = new DateOnly(2026, 11, 28),
                Status = AttendanceStatus.Present
            });
            return Task.CompletedTask;
        }, ct);

        var dupAttendanceEx = await Assert.ThrowsAsync<DatabaseOperationException>(() =>
            dbService.ExecuteInTransactionAsync(ctx =>
            {
                ctx.Attendances.Add(new Attendance
                {
                    CourseId = courseId,
                    ClassDate = new DateOnly(2026, 11, 28),
                    Status = AttendanceStatus.Absent
                });
                return Task.CompletedTask;
            }, ct));
        Assert.Equal(DatabaseErrorKind.DuplicateRecord, dupAttendanceEx.ErrorKind);

        // Check constraint: negative CreditHours rejected (0-credit courses supported since Phase II)
        var invalidCreditEx = await Assert.ThrowsAsync<DatabaseOperationException>(() =>
            dbService.ExecuteInTransactionAsync(ctx =>
            {
                ctx.Courses.Add(new Course
                {
                    CourseCode = "CSE 102",
                    CourseName = "Invalid Credits",
                    CreditHours = -0.5
                });
                return Task.CompletedTask;
            }, ct));
        Assert.Equal(DatabaseErrorKind.ConstraintViolation, invalidCreditEx.ErrorKind);

        // Check constraint: ClassSchedule EndTime <= StartTime rejected
        var invalidTimeEx = await Assert.ThrowsAsync<DatabaseOperationException>(() =>
            dbService.ExecuteInTransactionAsync(ctx =>
            {
                ctx.ClassSchedules.Add(new ClassSchedule
                {
                    CourseId = courseId,
                    DayOfWeek = DayOfWeek.Tuesday,
                    StartTime = new TimeOnly(11, 0),
                    EndTime = new TimeOnly(10, 0),
                    Room = "Room 101"
                });
                return Task.CompletedTask;
            }, ct));
        Assert.Equal(DatabaseErrorKind.ConstraintViolation, invalidTimeEx.ErrorKind);
    }

    [Fact]
    public async Task DeleteBehaviorsAndTransactions_EnforceReferentialIntegrityAndRollback()
    {
        var ct = TestContext.Current.CancellationToken;
        await _provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync(ct);
        var dbService = _provider.GetRequiredService<IDatabaseService>();
        var factory = _provider.GetRequiredService<IDbContextFactory<CampusMateDbContext>>();

        int protectedCourseId = 0;
        int noteOnlyCourseId = 0;

        await dbService.ExecuteInTransactionAsync(async ctx =>
        {
            var protectedCourse = new Course { CourseCode = "CSE 201", CourseName = "Data Structures", CreditHours = 3.0 };
            var noteCourse = new Course { CourseCode = "ENG 101", CourseName = "Technical Writing", CreditHours = 2.0 };
            ctx.Courses.AddRange(protectedCourse, noteCourse);
            await ctx.SaveChangesAsync(ct);

            protectedCourseId = protectedCourse.Id;
            noteOnlyCourseId = noteCourse.Id;

            ctx.Assignments.Add(new Assignment
            {
                CourseId = protectedCourse.Id,
                Title = "Linked List Lab",
                DueDate = DateTime.UtcNow.AddDays(2)
            });

            ctx.Notes.Add(new Note
            {
                CourseId = noteCourse.Id,
                Title = "Essay Structure Tips",
                Content = "Clear thesis statement."
            });
        }, ct);

        // 1. DeleteBehavior.Restrict prevents deleting a course with assignments
        var restrictEx = await Assert.ThrowsAsync<DatabaseOperationException>(() =>
            dbService.ExecuteInTransactionAsync(async ctx =>
            {
                var course = await ctx.Courses.FindAsync([protectedCourseId], ct);
                ctx.Courses.Remove(course!);
            }, ct));
        Assert.Equal(DatabaseErrorKind.ForeignKeyConstraint, restrictEx.ErrorKind);

        // 2. DeleteBehavior.SetNull allows deleting course while preserving linked Note
        await dbService.ExecuteInTransactionAsync(async ctx =>
        {
            var course = await ctx.Courses.FindAsync([noteOnlyCourseId], ct);
            ctx.Courses.Remove(course!);
        }, ct);

        await using (var verifyCtx = await factory.CreateDbContextAsync(ct))
        {
            var preservedNote = await verifyCtx.Notes.SingleAsync(ct);
            Assert.Null(preservedNote.CourseId);
            Assert.Equal("Essay Structure Tips", preservedNote.Title);
        }

        // 3. Transaction rollback prevents partial saves on error
        await Assert.ThrowsAsync<DatabaseOperationException>(() =>
            dbService.ExecuteInTransactionAsync(async ctx =>
            {
                ctx.StudyTasks.Add(new StudyTask { Title = "Should Roll Back" });
                await ctx.SaveChangesAsync(ct);

                // Force a foreign key error using an invalid CourseId
                ctx.Exams.Add(new Exam
                {
                    CourseId = 99999,
                    Title = "Orphan Exam",
                    ExamDate = DateTime.UtcNow.AddDays(5)
                });
            }, ct));

        await using (var verifyCtx = await factory.CreateDbContextAsync(ct))
        {
            Assert.Empty(await verifyCtx.StudyTasks.ToListAsync(ct));
        }
    }

    [Fact]
    public async Task InvalidDatabasePath_ThrowsUserFriendlyDatabaseOperationException()
    {
        var ct = TestContext.Current.CancellationToken;
        var services = new ServiceCollection();
        var blockingFile = Path.GetTempFileName();
        try
        {
            var impossibleDbPath = Path.Combine(blockingFile, "nested", "campusmate.db");
            ServiceRegistration.ConfigureServices(services, impossibleDbPath);
            using var badProvider = services.BuildServiceProvider();

            var initializer = badProvider.GetRequiredService<IDatabaseInitializer>();
            var ex = await Assert.ThrowsAsync<DatabaseOperationException>(() => initializer.InitializeAsync(ct));

            Assert.True(
                ex.ErrorKind is DatabaseErrorKind.FileUnavailable or DatabaseErrorKind.InvalidPath or DatabaseErrorKind.MigrationFailed);
            Assert.False(string.IsNullOrWhiteSpace(initializer.LastErrorMessage));
            Assert.DoesNotContain("Exception", ex.UserMessage);
        }
        finally
        {
            File.Delete(blockingFile);
        }
    }

    [Fact]
    public async Task DatabaseBackupService_And_SettingsViewModel_ExportWalSafeBackup_RejectInvalidFiles_AndRestoreCleanly()
    {
        var ct = TestContext.Current.CancellationToken;
        await _provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync(ct);

        var auth = _provider.GetRequiredService<IAuthService>();
        var reg = await auth.RegisterAsync(new RegisterStudentInput(
            FullName: "Nishan Backup Test",
            StudentId: "23-53919-3",
            Email: "23-53919-3@student.aiub.edu",
            Department: "CSE",
            University: "AIUB",
            Semester: "Fall 2026",
            Password: "Backup@Pass1",
            ConfirmPassword: "Backup@Pass1"), ct);
        Assert.Equal("23-53919-3", reg.StudentId);
        Assert.True(auth.IsAuthenticated);

        var courseService = _provider.GetRequiredService<ICourseService>();
        var coreCourse = await courseService.CreateCourseAsync(
            new CourseInput("CSE 4100", "Software Verification", 3.0, "Dr. Karim", "Core backup snapshot course."), ct);
        var secondaryCourse = await courseService.CreateCourseAsync(
            new CourseInput("MAT 3101", "Numerical Methods", 3.0, "Dr. Salma", "Added right before WAL backup."), ct);

        var settingsVm = _provider.GetRequiredService<SettingsViewModel>();
        Assert.True(settingsVm.CanOpenPasswordForm);

        var tempWorkDir = Path.Combine(Path.GetTempPath(), "CampusMateTests", $"backup_suite_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempWorkDir);
        var backupFilePath = Path.Combine(tempWorkDir, "campusmate-snapshot.db");
        var corruptFilePath = Path.Combine(tempWorkDir, "not-a-sqlite-db.txt");
        var foreignSqlitePath = Path.Combine(tempWorkDir, "foreign-empty.db");

        try
        {
            // 1. Export WAL-safe backup while database is live & open
            Assert.True(await settingsVm.ExportBackupToPathAsync(backupFilePath, ct));
            Assert.True(File.Exists(backupFilePath));
            Assert.True(new FileInfo(backupFilePath).Length > 4096);
            Assert.Equal(SemanticTone.Success, settingsVm.FeedbackTone);

            // 2. Reject non-SQLite text file cleanly without losing active workspace data or session
            await File.WriteAllTextAsync(corruptFilePath, "Plain text masquerading as backup", ct);
            Assert.False(await settingsVm.RestoreBackupFromPathAsync(corruptFilePath, ct));
            Assert.Equal(SemanticTone.Danger, settingsVm.FeedbackTone);
            Assert.True(auth.IsAuthenticated);
            Assert.Equal(2, (await courseService.GetCoursesAsync(cancellationToken: ct)).Count);

            // 3. Reject valid SQLite database missing CampusMate schema
            var foreignConnStr = new SqliteConnectionStringBuilder
            {
                DataSource = foreignSqlitePath,
                Mode = SqliteOpenMode.ReadWriteCreate,
                Pooling = false
            }.ConnectionString;
            using (var foreignConn = new SqliteConnection(foreignConnStr))
            {
                await foreignConn.OpenAsync(ct);
                using var cmd = foreignConn.CreateCommand();
                cmd.CommandText = "CREATE TABLE unrelated (id INTEGER PRIMARY KEY, label TEXT); INSERT INTO unrelated (label) VALUES ('x');";
                await cmd.ExecuteNonQueryAsync(ct);
            }

            Assert.False(await settingsVm.RestoreBackupFromPathAsync(foreignSqlitePath, ct));
            Assert.Equal(SemanticTone.Danger, settingsVm.FeedbackTone);
            Assert.True(auth.IsAuthenticated);
            Assert.Equal(2, (await courseService.GetCoursesAsync(cancellationToken: ct)).Count);

            // 4. Mutate active database after backup, then restore via confirmation flow
            Assert.True(await courseService.DeleteCourseAsync(secondaryCourse.Id, ct));
            Assert.Single(await courseService.GetCoursesAsync(cancellationToken: ct));

            settingsVm.RequestRestoreConfirmation(backupFilePath);
            Assert.True(settingsVm.IsRestoreConfirmVisible);
            Assert.Contains("campusmate-snapshot.db", settingsVm.RestoreConfirmMessage);

            Assert.True(await settingsVm.ConfirmRestoreAsync(ct));
            Assert.False(settingsVm.IsRestoreConfirmVisible);
            Assert.False(auth.IsAuthenticated); // Restoring backup locks active session cleanly
            Assert.False(settingsVm.CanOpenPasswordForm);
            Assert.Equal(SemanticTone.Success, settingsVm.FeedbackTone);

            // Sign back in and confirm both backed-up courses were fully restored
            var login = await auth.LoginAsync("23-53919-3", "Backup@Pass1", ct);
            Assert.True(login.Succeeded);
            var restoredCourses = await courseService.GetCoursesAsync(cancellationToken: ct);
            Assert.Equal(2, restoredCourses.Count);
            Assert.Contains(restoredCourses, c => c.Id == coreCourse.Id && c.CourseCode == "CSE 4100");
            Assert.Contains(restoredCourses, c => c.CourseCode == "MAT 3101");

            // 5. Post-logout notice message is queued on AuthService when restore completes
            auth.Logout();
            var restore2NoticeBefore = auth.ConsumePostLogoutNotice();
            Assert.Null(restore2NoticeBefore);

            Assert.True(await auth.LoginAsync("23-53919-3", "Backup@Pass1", ct) is { Succeeded: true });
            var backupService = _provider.GetRequiredService<IDatabaseBackupService>();
            var restoreSummary = await backupService.RestoreBackupAsync(backupFilePath, ct);
            Assert.True(restoreSummary.RequiresReauthentication);
            var notice = auth.ConsumePostLogoutNotice();
            Assert.False(string.IsNullOrWhiteSpace(notice));
            Assert.Null(auth.ConsumePostLogoutNotice());

            // 6. Backup with broken foreign-key row (PRAGMA foreign_key_check) is rejected cleanly
            var fkBrokenPath = Path.Combine(tempWorkDir, "broken-fk-backup.db");
            await backupService.ExportBackupAsync(fkBrokenPath, ct);
            var fkConnStr = new SqliteConnectionStringBuilder
            {
                DataSource = fkBrokenPath,
                Mode = SqliteOpenMode.ReadWrite,
                Pooling = false
            }.ConnectionString;
            using (var fkConn = new SqliteConnection(fkConnStr))
            {
                await fkConn.OpenAsync(ct);
                using var fkCmd = fkConn.CreateCommand();
                fkCmd.CommandText = """
                    PRAGMA foreign_keys = OFF;
                    INSERT INTO Notes (CourseId, Title, Content, IsPinned, CreatedAt, UpdatedAt)
                    VALUES (999999, 'Orphaned Note', 'Broken FK reference', 0, '2026-12-01T00:00:00Z', '2026-12-01T00:00:00Z');
                    """;
                await fkCmd.ExecuteNonQueryAsync(ct);
            }

            Assert.True(await auth.LoginAsync("23-53919-3", "Backup@Pass1", ct) is { Succeeded: true });
            await Assert.ThrowsAsync<InputValidationException>(() => backupService.RestoreBackupAsync(fkBrokenPath, ct));
            Assert.True(auth.IsAuthenticated);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(tempWorkDir))
            {
                Directory.Delete(tempWorkDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task PhaseTwoMigration_EnforcesCollateNocase_AndCreatesPerformanceIndexes()
    {
        var ct = TestContext.Current.CancellationToken;
        await _provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync(ct);

        await using var db = await _provider.GetRequiredService<IDbContextFactory<CampusMateDbContext>>().CreateDbContextAsync(ct);
        var conn = db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open)
        {
            await conn.OpenAsync(ct);
        }

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT name FROM sqlite_master
            WHERE type = 'index' AND name IN (
                'IX_Exams_ExamDate',
                'IX_ClassSchedules_DayOfWeek_StartTime',
                'IX_Attendances_ClassDate',
                'IX_Assignments_DueDate',
                'IX_Assignments_Status_DueDate'
            )
            ORDER BY name;
            """;

        var foundIndexes = new System.Collections.Generic.List<string>();
        await using (var reader = await cmd.ExecuteReaderAsync(ct))
        {
            while (await reader.ReadAsync(ct))
            {
                foundIndexes.Add(reader.GetString(0));
            }
        }

        Assert.Equal(5, foundIndexes.Count);

        var courseService = _provider.GetRequiredService<ICourseService>();
        await courseService.CreateCourseAsync(
            new CourseInput("CSE 5101", "Advanced Compilers", 3.0, null, null), ct);

        var dupEx = await Assert.ThrowsAsync<InputValidationException>(() =>
            courseService.CreateCourseAsync(
                new CourseInput("cse 5101", "Compiler Variant", 3.0, null, null), ct));
        Assert.NotNull(dupEx.GetFieldError(nameof(Course.CourseCode)));
    }
}

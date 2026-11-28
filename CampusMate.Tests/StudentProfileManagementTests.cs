using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

public sealed class StudentProfileManagementTests : IDisposable
{
    private readonly string _tempDbPath;
    private readonly ServiceProvider _provider;

    public StudentProfileManagementTests()
    {
        _tempDbPath = Path.Combine(
            Path.GetTempPath(),
            "CampusMateTests",
            $"student_mgmt_{Guid.NewGuid():N}.db");

        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, _tempDbPath);
        _provider = services.BuildServiceProvider();
        _provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync().GetAwaiter().GetResult();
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
    public async Task StudentService_CreateRetrieveUpdateDelete_PersistsInSqlite()
    {
        var ct = TestContext.Current.CancellationToken;
        var studentService = _provider.GetRequiredService<IStudentService>();

        // 1. Empty before creation
        Assert.Null(await studentService.GetActiveProfileAsync(ct));

        // 2. Create profile
        var created = await studentService.CreateProfileAsync(new StudentInput(
            FullName: "Nishan Rahman",
            StudentId: "2023-1-60-001",
            Email: "nishan@university.edu",
            Department: "CSE",
            University: "CampusMate University",
            Semester: "Fall 2026"), ct);

        Assert.True(created.Id > 0);

        // 3. Verify persistence via fresh DbContext
        var factory = _provider.GetRequiredService<IDbContextFactory<CampusMateDbContext>>();
        await using (var verifyCtx = await factory.CreateDbContextAsync(ct))
        {
            var stored = await verifyCtx.Students.SingleAsync(ct);
            Assert.Equal("Nishan Rahman", stored.FullName);
            Assert.Equal("2023-1-60-001", stored.StudentId);
        }

        // 4. Update existing record
        var updated = await studentService.UpdateProfileAsync(created.Id, new StudentInput(
            FullName: "Nishan A. Rahman",
            StudentId: "2023-1-60-001",
            Email: "nishan.cse@university.edu",
            Department: "Computer Science & Engineering",
            University: "CampusMate University",
            Semester: "Spring 2027"), ct);

        Assert.Equal(created.Id, updated.Id);
        Assert.Equal("Spring 2027", updated.Semester);
        Assert.True(updated.UpdatedAt >= created.CreatedAt);

        var reloaded = await studentService.GetActiveProfileAsync(ct);
        Assert.NotNull(reloaded);
        Assert.Equal("nishan.cse@university.edu", reloaded.Email);

        // 5. Delete profile
        Assert.True(await studentService.DeleteProfileAsync(created.Id, ct));
        Assert.Null(await studentService.GetActiveProfileAsync(ct));
    }

    [Fact]
    public async Task StudentService_PreventsDuplicateActiveProfiles_AndValidatesInputs()
    {
        var ct = TestContext.Current.CancellationToken;
        var studentService = _provider.GetRequiredService<IStudentService>();

        // Invalid & dummy numeric fields rejected before insert
        var validationEx = await Assert.ThrowsAsync<InputValidationException>(() =>
            studentService.CreateProfileAsync(new StudentInput(
                FullName: "   ",
                StudentId: "x",
                Email: "not-an-email",
                Department: "",
                University: "Uni",
                Semester: ""), ct));

        Assert.NotNull(validationEx.GetFieldError(nameof(Student.FullName)));
        Assert.NotNull(validationEx.GetFieldError(nameof(Student.StudentId)));
        Assert.NotNull(validationEx.GetFieldError(nameof(Student.Email)));
        Assert.NotNull(validationEx.GetFieldError(nameof(Student.Department)));
        Assert.NotNull(validationEx.GetFieldError(nameof(Student.Semester)));

        // Dummy/repeated inputs (such as "111111" ID or "11" in Department/University/Semester) are rejected cleanly
        var dummyEx = await Assert.ThrowsAsync<InputValidationException>(() =>
            studentService.CreateProfileAsync(new StudentInput(
                FullName: "1234",
                StudentId: "111111",
                Email: "test@a.1",
                Department: "11",
                University: "11",
                Semester: "11"), ct));

        Assert.NotNull(dummyEx.GetFieldError(nameof(Student.FullName)));
        Assert.NotNull(dummyEx.GetFieldError(nameof(Student.StudentId)));
        Assert.NotNull(dummyEx.GetFieldError(nameof(Student.Email)));
        Assert.NotNull(dummyEx.GetFieldError(nameof(Student.Department)));
        Assert.NotNull(dummyEx.GetFieldError(nameof(Student.University)));
        Assert.NotNull(dummyEx.GetFieldError(nameof(Student.Semester)));

        // Valid creation succeeds
        await studentService.CreateProfileAsync(new StudentInput(
            FullName: "Student One",
            StudentId: "S-2026-01",
            Email: "one@uni.edu",
            Department: "CSE",
            University: "Uni",
            Semester: "Fall 2026"), ct);

        // Second profile attempt blocked to preserve single active profile rule
        var dupEx = await Assert.ThrowsAsync<InputValidationException>(() =>
            studentService.CreateProfileAsync(new StudentInput(
                FullName: "Student Two",
                StudentId: "S-2026-02",
                Email: "two@uni.edu",
                Department: "EEE",
                University: "Uni",
                Semester: "Fall 2026"), ct));

        Assert.Contains("already exists", dupEx.UserMessage, StringComparison.OrdinalIgnoreCase);

        var factory = _provider.GetRequiredService<IDbContextFactory<CampusMateDbContext>>();
        await using var ctx = await factory.CreateDbContextAsync(ct);
        Assert.Single(await ctx.Students.ToListAsync(ct));
    }

    [Fact]
    public async Task StudentService_UpdateRejectsConflictingStudentIdOrEmail()
    {
        var ct = TestContext.Current.CancellationToken;
        var studentService = _provider.GetRequiredService<IStudentService>();
        var factory = _provider.GetRequiredService<IDbContextFactory<CampusMateDbContext>>();

        // Seed two rows directly at DB level to test unique StudentId / Email enforcement during UpdateProfileAsync
        int secondId;
        await using (var seedCtx = await factory.CreateDbContextAsync(ct))
        {
            var s1 = new Student
            {
                FullName = "First Student",
                StudentId = "S-1001",
                Email = "first@uni.edu",
                Department = "CSE",
                University = "Uni",
                Semester = "Fall 2026"
            };
            var s2 = new Student
            {
                FullName = "Second Student",
                StudentId = "S-1002",
                Email = "second@uni.edu",
                Department = "CSE",
                University = "Uni",
                Semester = "Fall 2026"
            };
            seedCtx.Students.AddRange(s1, s2);
            await seedCtx.SaveChangesAsync(ct);
            secondId = s2.Id;
        }

        // Updating S-1002 with S-1001's StudentId & Email (case-insensitive) must be blocked cleanly
        var conflictEx = await Assert.ThrowsAsync<InputValidationException>(() =>
            studentService.UpdateProfileAsync(secondId, new StudentInput(
                FullName: "Second Student",
                StudentId: "s-1001",
                Email: "FIRST@UNI.EDU",
                Department: "CSE",
                University: "Uni",
                Semester: "Fall 2026"), ct));

        Assert.NotNull(conflictEx.GetFieldError(nameof(Student.StudentId)));
        Assert.NotNull(conflictEx.GetFieldError(nameof(Student.Email)));
    }

    [Fact]
    public async Task ProfileViewModel_ManagesStatesValidationAndConfirmationFlow()
    {
        var ct = TestContext.Current.CancellationToken;
        var vm = _provider.GetRequiredService<ProfileViewModel>();
        await vm.InitializationTask;

        Assert.True(vm.ShowEmptyState);
        Assert.False(vm.ShowProfileCard);

        // Begin create & fail validation intentionally -> inputs must be preserved
        vm.BeginCreate();
        Assert.True(vm.IsFormOpen);
        Assert.False(vm.IsEditMode);

        vm.FullNameInput = "Tariq Hasan";
        vm.StudentIdInput = "2024-01";
        vm.EmailInput = "bad-email";
        vm.DepartmentInput = "CSE";
        vm.UniversityInput = "CampusMate Uni";
        vm.SemesterInput = "Fall 2026";

        var savedBad = await vm.SaveProfileAsync(ct);
        Assert.False(savedBad);
        Assert.NotNull(vm.EmailError);
        Assert.Equal("Tariq Hasan", vm.FullNameInput); // form data preserved!
        Assert.Equal("bad-email", vm.EmailInput);

        // Fix email and save successfully
        vm.EmailInput = "tariq@campus.edu";
        var savedGood = await vm.SaveProfileAsync(ct);
        Assert.True(savedGood);
        Assert.False(vm.IsFormOpen);
        Assert.True(vm.ShowProfileCard);
        Assert.Equal(SemanticTone.Success, vm.FeedbackTone);
        Assert.Equal("TH", vm.StudentInitials);

        // Delete confirmation gate protects accidental click
        vm.RequestDelete();
        Assert.True(vm.IsDeleteConfirmVisible);
        vm.CancelDeleteCommand.Execute(null);
        Assert.False(vm.IsDeleteConfirmVisible);
        Assert.True(vm.HasProfile);

        // Confirm delete removes record & restores empty state
        vm.RequestDelete();
        Assert.True(await vm.DeleteProfileAsync(ct));
        Assert.False(vm.IsDeleteConfirmVisible);
        Assert.True(vm.ShowEmptyState);
    }
}
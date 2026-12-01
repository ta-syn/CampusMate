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

    [Fact]
    public async Task AvatarImageCodec_AndStudentService_ValidatePersistAndClearAvatarSafely()
    {
        var ct = TestContext.Current.CancellationToken;
        var studentService = _provider.GetRequiredService<IStudentService>();
        var created = await studentService.CreateProfileAsync(new StudentInput(
            FullName: "Nishan Rahman",
            StudentId: "2023-1-60-001",
            Email: "nishan@university.edu",
            Department: "CSE",
            University: "CampusMate University",
            Semester: "Fall 2026"), ct);

        // 1. Reject corrupt/non-image and oversized payloads
        await Assert.ThrowsAsync<InputValidationException>(() =>
            studentService.UpdateAvatarAsync(created.Id, [0x48, 0x65, 0x6C, 0x6C, 0x6F], ct));

        var oversized = new byte[AvatarImageCodec.MaxRawUploadBytes + 128];
        oversized[0] = 0x89;
        oversized[1] = 0x50;
        oversized[2] = 0x4E;
        oversized[3] = 0x47;
        oversized[4] = 0x0D;
        oversized[5] = 0x0A;
        oversized[6] = 0x1A;
        oversized[7] = 0x0A;
        await Assert.ThrowsAsync<InputValidationException>(() =>
            studentService.UpdateAvatarAsync(created.Id, oversized, ct));

        // 2. Accept valid minimal PNG header bytes & persist cleanly in SQLite
        var samplePng = new byte[]
        {
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
            0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52,
            0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01,
            0x08, 0x06, 0x00, 0x00, 0x00, 0x1F, 0x15, 0xC4, 0x89
        };
        var updated = await studentService.UpdateAvatarAsync(created.Id, samplePng, ct);
        Assert.Equal(samplePng, updated.AvatarData);

        var reloaded = await studentService.GetActiveProfileAsync(ct);
        Assert.NotNull(reloaded);
        Assert.Equal(samplePng, reloaded.AvatarData);

        // 3. Clearing avatar sets null cleanly
        var cleared = await studentService.UpdateAvatarAsync(created.Id, null, ct);
        Assert.Null(cleared.AvatarData);
        Assert.Null((await studentService.GetActiveProfileAsync(ct))!.AvatarData);
    }

    [Fact]
    public async Task ProfileViewModel_DeviceAvatarUploadCancelAndSave_SyncsSidebarWithoutNavigatingAway()
    {
        var ct = TestContext.Current.CancellationToken;
        var authService = _provider.GetRequiredService<IAuthService>();
        await authService.RegisterAsync(new RegisterStudentInput(
            "Nishan Rahman",
            "2023-1-60-001",
            "nishan@university.edu",
            "CSE",
            "CampusMate Uni",
            "Fall 2026",
            "Pass123",
            "Pass123"), ct);

        var mainVm = _provider.GetRequiredService<MainViewModel>();
        await mainVm.AuthInitializationTask;
        mainVm.NavigateCommand.Execute(AppSection.Profile);
        Assert.Equal(AppSection.Profile, mainVm.CurrentSection);

        var fakePicker = new StubProfileImagePicker();
        var studentService = _provider.GetRequiredService<IStudentService>();
        var vm = new ProfileViewModel(studentService, fakePicker);
        await vm.InitializationTask;

        Assert.False(vm.HasAvatar);
        Assert.Equal("Choose Photo...", vm.FormAvatarActionLabel);

        // Card-level upload/remove stay disabled until Edit Profile form is open
        Assert.False(vm.UploadAvatarCommand.CanExecute(null));
        Assert.False(vm.RemoveAvatarCommand.CanExecute(null));
        Assert.False(await vm.PickAndApplyAvatarAsync(ct));
        Assert.False(await vm.ClearAvatarAsync(ct));

        // Open Edit Profile form -> photo management lives cleanly inside Edit Form
        vm.BeginEdit();
        Assert.True(vm.IsFormOpen);
        Assert.True(vm.UploadAvatarCommand.CanExecute(null));

        // 1. Cancel dialog returns cleanly without modifying state
        fakePicker.NextResult = null;
        Assert.False(await vm.PickAndApplyAvatarAsync(ct));
        Assert.False(vm.HasFormAvatar);

        // 2. Picker error surfaces clean feedback banner
        fakePicker.NextResult = new ProfileAvatarPickResult(null, "bad.txt", "Unsupported image format.");
        Assert.False(await vm.PickAndApplyAvatarAsync(ct));
        Assert.Equal(SemanticTone.Danger, vm.FeedbackTone);
        Assert.Contains("Unsupported", vm.FeedbackMessage);

        // 3. Stage photo in Edit Form -> Save Changes persists to SQLite, syncs sidebar footer, and stays on Profile route
        var firstPhoto = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46 };
        fakePicker.NextResult = new ProfileAvatarPickResult(firstPhoto, "me.jpg", null);
        Assert.True(await vm.PickAndApplyAvatarAsync(ct));
        Assert.True(vm.HasFormAvatar);
        Assert.Equal("Change Photo...", vm.FormAvatarActionLabel);
        Assert.Null(vm.ActiveAvatarData); // not committed until Save Changes!
        Assert.True(await vm.SaveProfileAsync(ct));
        Assert.True(vm.HasAvatar);
        Assert.Equal(firstPhoto, vm.ActiveAvatarData);
        Assert.Equal(firstPhoto, mainVm.SignedInStudentAvatar);
        Assert.Equal(AppSection.Profile, mainVm.CurrentSection);

        // 4. Form edit staging: Cancel discards pending avatar change cleanly
        vm.BeginEdit();
        Assert.Equal("Change Photo...", vm.FormAvatarActionLabel);
        var secondPhoto = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00 };
        fakePicker.NextResult = new ProfileAvatarPickResult(secondPhoto, "me2.png", null);
        Assert.True(await vm.PickAndApplyAvatarAsync(ct));
        Assert.Equal(secondPhoto, vm.FormAvatarData);
        Assert.Equal(firstPhoto, vm.ActiveAvatarData);

        vm.CancelForm();
        Assert.Equal(firstPhoto, vm.ActiveAvatarData);

        // 5. Save Changes persists edited avatar cleanly
        vm.BeginEdit();
        fakePicker.NextResult = new ProfileAvatarPickResult(secondPhoto, "me2.png", null);
        Assert.True(await vm.PickAndApplyAvatarAsync(ct));
        vm.SemesterInput = "Spring 2027";
        Assert.True(await vm.SaveProfileAsync(ct));
        Assert.Equal(secondPhoto, vm.ActiveAvatarData);
        Assert.Equal(secondPhoto, mainVm.SignedInStudentAvatar);
        Assert.Equal("Spring 2027", vm.ActiveStudent!.Semester);

        // 6. Remove photo inside Edit Form + Save Changes clears SQLite & sidebar avatar cleanly
        vm.BeginEdit();
        Assert.True(await vm.ClearAvatarAsync(ct));
        Assert.False(vm.HasFormAvatar);
        Assert.Equal("Choose Photo...", vm.FormAvatarActionLabel);
        Assert.Equal(secondPhoto, vm.ActiveAvatarData); // preserved until saved
        Assert.True(await vm.SaveProfileAsync(ct));
        Assert.False(vm.HasAvatar);
        Assert.Null(vm.ActiveAvatarData);
        Assert.Null(mainVm.SignedInStudentAvatar);
        Assert.Equal(AppSection.Profile, mainVm.CurrentSection);
    }

    [Fact]
    public async Task AvatarImageCodec_RejectsOversizedPixelHeadersBeforeDecode_AndIdentityProjectionSkipsBlob()
    {
        var ct = TestContext.Current.CancellationToken;
        var studentService = _provider.GetRequiredService<IStudentService>();
        await studentService.CreateProfileAsync(new StudentInput(
            "O’Connor Hasan", "235391", "oconnor@du.ac.bd", "CSE", "DU", "Fall 2026"), ct);

        var summary = await studentService.GetActiveIdentitySummaryAsync(ct);
        Assert.NotNull(summary);
        Assert.Equal("O'Connor Hasan", summary.FullName);
        Assert.Equal("235391", summary.StudentId);
        Assert.Equal("CSE", summary.Department);
        Assert.Equal("Fall 2026", summary.Semester);

        // Synthetic 64-byte BMP claiming 10000x10000 pixels (> MaxRawImageDimension 8192 & > 40M px)
        var oversizedBmp = new byte[64];
        oversizedBmp[0] = (byte)'B';
        oversizedBmp[1] = (byte)'M';
        BitConverter.TryWriteBytes(oversizedBmp.AsSpan(2, 4), 64);
        BitConverter.TryWriteBytes(oversizedBmp.AsSpan(10, 4), 54);
        BitConverter.TryWriteBytes(oversizedBmp.AsSpan(14, 4), 40);
        BitConverter.TryWriteBytes(oversizedBmp.AsSpan(18, 4), 10_000);
        BitConverter.TryWriteBytes(oversizedBmp.AsSpan(22, 4), 10_000);
        BitConverter.TryWriteBytes(oversizedBmp.AsSpan(26, 2), (short)1);
        BitConverter.TryWriteBytes(oversizedBmp.AsSpan(28, 2), (short)24);

        var valid = AvatarImageCodec.TryValidateImageBytes(oversizedBmp, out var dimError);
        Assert.False(valid);
        Assert.False(string.IsNullOrWhiteSpace(dimError));
    }

    private sealed class StubProfileImagePicker : IProfileImagePicker
    {
        public ProfileAvatarPickResult? NextResult { get; set; }

        public Task<ProfileAvatarPickResult?> PickProfileImageAsync(
            System.Threading.CancellationToken cancellationToken = default) =>
            Task.FromResult(NextResult);
    }
}

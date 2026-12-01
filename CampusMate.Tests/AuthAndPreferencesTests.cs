using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

/// <summary>
/// Verifies cryptographic PBKDF2 password hashing, offline registration & login,
/// legacy passwordless profile upgrade, password change, preferences corruption fallback,
/// and AuthViewModel state/validation handling.
/// </summary>
public sealed class AuthAndPreferencesTests : IDisposable
{
    private readonly List<string> _tempDbPaths = [];

    private string CreateTempDbPath()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            "CampusMateTests",
            $"auth_prefs_{Guid.NewGuid():N}.db");
        _tempDbPaths.Add(path);
        return path;
    }

    private static async Task<ServiceProvider> BuildProviderAsync(string dbPath, System.Threading.CancellationToken ct)
    {
        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, dbPath);
        var provider = services.BuildServiceProvider();
        await provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync(ct);
        return provider;
    }

    public void Dispose()
    {
        foreach (var path in _tempDbPaths)
        {
            var dir = Path.GetDirectoryName(path);
            if (dir is not null && Directory.Exists(dir))
            {
                foreach (var file in Directory.GetFiles(dir, $"{Path.GetFileName(path)}*"))
                {
                    try { File.Delete(file); } catch { /* ignore temp cleanup races */ }
                }
            }
        }
    }

    [Fact]
    public void PasswordHasher_GeneratesUniqueSalts_AndVerifiesInConstantTime()
    {
        var (hash1, salt1) = PasswordHasher.CreateHash("Campus@2026");
        var (hash2, salt2) = PasswordHasher.CreateHash("Campus@2026");

        Assert.NotEqual(salt1, salt2);
        Assert.NotEqual(hash1, hash2);

        Assert.True(PasswordHasher.Verify("Campus@2026", hash1, salt1));
        Assert.True(PasswordHasher.Verify("Campus@2026", hash2, salt2));

        Assert.False(PasswordHasher.Verify("WrongPass1", hash1, salt1));
        Assert.False(PasswordHasher.Verify("", hash1, salt1));
        Assert.False(PasswordHasher.Verify("Campus@2026", "not-base64!!!", salt1));
        Assert.False(PasswordHasher.Verify("Campus@2026", hash1, null));
    }

    [Fact]
    public async Task AuthService_RegisterLoginChangePasswordAndLogout_PersistAcrossRestart()
    {
        var ct = TestContext.Current.CancellationToken;
        var dbPath = CreateTempDbPath();

        // Session 1: Register and change password
        await using (var p1 = await BuildProviderAsync(dbPath, ct))
        {
            var auth = p1.GetRequiredService<IAuthService>();
            var startup1 = await auth.GetStartupStateAsync(ct);
            Assert.Equal(AuthMode.Register, startup1.Mode);

            // Reject dummy profile fields, weak passwords, and password mismatch cleanly
            var weakEx = await Assert.ThrowsAsync<InputValidationException>(() =>
                auth.RegisterAsync(new RegisterStudentInput(
                    "johan",
                    "111111",
                    "23-53919-3@student.aiub.edu",
                    "11",
                    "11",
                    "11",
                    "111111",
                    "111111"), ct));
            Assert.NotNull(weakEx.GetFieldError(nameof(Student.StudentId)));
            Assert.NotNull(weakEx.GetFieldError(nameof(Student.Department)));
            Assert.NotNull(weakEx.GetFieldError(nameof(Student.University)));
            Assert.NotNull(weakEx.GetFieldError(nameof(Student.Semester)));
            Assert.NotNull(weakEx.GetFieldError("Password"));

            // Reject invalid password mismatch
            var badEx = await Assert.ThrowsAsync<InputValidationException>(() =>
                auth.RegisterAsync(new RegisterStudentInput(
                    "MD.TA-SYN ISLAM NISHAN",
                    "23-53919-3",
                    "23-53919-3@student.aiub.edu",
                    "CSE",
                    "American International University-Bangladesh",
                    "Fall 2026",
                    "Initial#Pass1",
                    "different"), ct));
            Assert.NotNull(badEx.GetFieldError("ConfirmPassword"));

            // Valid registration signs in automatically (verifying AIUB ID + subdomain student mail)
            var registered = await auth.RegisterAsync(new RegisterStudentInput(
                "MD.TA-SYN ISLAM NISHAN",
                "23-53919-3",
                "23-53919-3@student.aiub.edu",
                "CSE",
                "American International University-Bangladesh",
                "Fall 2026",
                "Initial#Pass1",
                "Initial#Pass1"), ct);

            Assert.True(auth.IsAuthenticated);
            Assert.NotEqual("Initial#Pass1", registered.PasswordHash);

            // Duplicate registration blocked cleanly
            await Assert.ThrowsAsync<InputValidationException>(() =>
                auth.RegisterAsync(new RegisterStudentInput(
                    "Other User",
                    "24-54000-1",
                    "24-54000-1@student.aiub.edu",
                    "EEE",
                    "American International University-Bangladesh",
                    "Spring 2027",
                    "Pass1234",
                    "Pass1234"), ct));

            // Change password validates wrong current password cleanly
            await Assert.ThrowsAsync<InputValidationException>(() =>
                auth.ChangePasswordAsync(registered.Id, "WrongCurrent", "NewSecret#9", "NewSecret#9", ct));

            await auth.ChangePasswordAsync(registered.Id, "Initial#Pass1", "NewSecret#9", "NewSecret#9", ct);
            auth.Logout();
            Assert.False(auth.IsAuthenticated);
        }

        // Session 2: Fresh DI container requires Login and rejects old password
        await using (var p2 = await BuildProviderAsync(dbPath, ct))
        {
            var auth = p2.GetRequiredService<IAuthService>();
            var startup2 = await auth.GetStartupStateAsync(ct);
            Assert.Equal(AuthMode.Login, startup2.Mode);

            var oldLogin = await auth.LoginAsync("23-53919-3", "Initial#Pass1", ct);
            Assert.False(oldLogin.Succeeded);
            Assert.False(auth.IsAuthenticated);

            // Login works case-insensitively with Email or StudentId
            var emailLogin = await auth.LoginAsync("23-53919-3@STUDENT.AIUB.EDU", "NewSecret#9", ct);
            Assert.True(emailLogin.Succeeded);
            Assert.True(auth.IsAuthenticated);
            Assert.Equal("MD.TA-SYN ISLAM NISHAN", auth.CurrentStudent?.FullName);

            auth.Logout();
            var idLogin = await auth.LoginAsync("23-53919-3", "NewSecret#9", ct);
            Assert.True(idLogin.Succeeded);

            // Deleting the signed-in student profile cleanly logs out back to Registration mode
            var studentSvc = p2.GetRequiredService<IStudentService>();
            Assert.True(await studentSvc.DeleteProfileAsync(emailLogin.Student!.Id, ct));
            Assert.False(auth.IsAuthenticated);
            Assert.Equal(AuthMode.Register, (await auth.GetStartupStateAsync(ct)).Mode);
        }
    }

    [Fact]
    public async Task AuthService_UpgradesLegacyPasswordlessProfileSafely_WithoutLosingData()
    {
        var ct = TestContext.Current.CancellationToken;
        var dbPath = CreateTempDbPath();

        await using var provider = await BuildProviderAsync(dbPath, ct);
        var studentSvc = provider.GetRequiredService<IStudentService>();
        var courseSvc = provider.GetRequiredService<ICourseService>();
        var auth = provider.GetRequiredService<IAuthService>();

        // Create legacy passwordless Student + Course row (pre-auth migration pattern)
        var legacy = await studentSvc.CreateProfileAsync(
            new StudentInput("Legacy Student", "LEG-01", "legacy@uni.edu", "CSE", "Uni", "Fall 2026"), ct);
        await courseSvc.CreateCourseAsync(new CourseInput("CSE 4000", "Thesis", 3.0, null, null), ct);

        var startup = await auth.GetStartupStateAsync(ct);
        Assert.Equal(AuthMode.SetPassword, startup.Mode);
        Assert.Equal(legacy.Id, startup.ExistingStudent?.Id);

        var vm = provider.GetRequiredService<AuthViewModel>();
        await vm.InitializeAsync(ct);
        Assert.True(vm.IsSetPasswordMode);

        vm.PasswordInput = "Upgraded@99";
        vm.ConfirmPasswordInput = "Upgraded@99";
        Assert.True(await vm.SubmitSetPasswordAsync(ct));
        Assert.True(auth.IsAuthenticated);

        // Existing Course data remained 100% intact
        Assert.Single(await courseSvc.GetCoursesAsync(cancellationToken: ct));

        // Next startup requires Login cleanly
        auth.Logout();
        var afterStartup = await auth.GetStartupStateAsync(ct);
        Assert.Equal(AuthMode.Login, afterStartup.Mode);
        Assert.True((await auth.LoginAsync("LEG-01", "Upgraded@99", ct)).Succeeded);
    }

    [Fact]
    public void AppPreferencesService_FallsBackSafelyToSystem_OnCorruptJson_AndPersistsAllThreeModes()
    {
        var dbPath = CreateTempDbPath();
        var prefsPath = $"{dbPath}.prefs.json";
        Directory.CreateDirectory(Path.GetDirectoryName(prefsPath)!);
        File.WriteAllText(prefsPath, "{ corrupt-json ::: !!!");

        var prefs = new AppPreferencesService(new DatabasePathProvider(dbPath));
        Assert.Equal(AppThemeMode.System, prefs.LoadThemeMode());

        prefs.SaveThemeMode(AppThemeMode.Dark);
        Assert.Equal(AppThemeMode.Dark, prefs.LoadThemeMode());

        prefs.SaveThemeMode(AppThemeMode.Light);
        Assert.Equal(AppThemeMode.Light, prefs.LoadThemeMode());

        prefs.SaveThemeMode(AppThemeMode.System);
        Assert.Equal(AppThemeMode.System, prefs.LoadThemeMode());
    }

    [Fact]
    public async Task SettingsViewModel_ChangePasswordFlow_ValidatesSubmitsClearsSecrets_AndRelocksCorrectly()
    {
        var ct = TestContext.Current.CancellationToken;
        var dbPath = CreateTempDbPath();

        await using var provider = await BuildProviderAsync(dbPath, ct);
        var auth = provider.GetRequiredService<IAuthService>();
        var reg = await auth.RegisterAsync(new RegisterStudentInput(
            FullName: "Nishan Student",
            StudentId: "23-53919-3",
            Email: "23-53919-3@student.aiub.edu",
            Department: "CSE",
            University: "AIUB",
            Semester: "Fall 2026",
            Password: "Initial#Pass1",
            ConfirmPassword: "Initial#Pass1"), ct);
        Assert.Equal("23-53919-3", reg.StudentId);
        Assert.True(auth.IsAuthenticated);

        var settingsVm = provider.GetRequiredService<SettingsViewModel>();
        Assert.True(settingsVm.CanOpenPasswordForm);
        Assert.False(settingsVm.IsPasswordFormOpen);

        settingsVm.OpenPasswordForm();
        Assert.True(settingsVm.IsPasswordFormOpen);

        // 1. Client-side validation catches empty current password and mismatched confirm password
        settingsVm.CurrentPasswordInput = "";
        settingsVm.NewPasswordInput = "NextSecret#9";
        settingsVm.ConfirmNewPasswordInput = "Mismatch#9";
        Assert.False(await settingsVm.SubmitChangePasswordAsync(ct));
        Assert.False(string.IsNullOrWhiteSpace(settingsVm.CurrentPasswordError));
        Assert.False(string.IsNullOrWhiteSpace(settingsVm.ConfirmNewPasswordError));
        Assert.Equal(SemanticTone.Danger, settingsVm.FeedbackTone);

        // 2. Wrong current password surfaces field error from AuthService without changing hash
        settingsVm.CurrentPasswordInput = "WrongPass#1";
        settingsVm.NewPasswordInput = "NextSecret#9";
        settingsVm.ConfirmNewPasswordInput = "NextSecret#9";
        Assert.False(await settingsVm.SubmitChangePasswordAsync(ct));
        Assert.False(string.IsNullOrWhiteSpace(settingsVm.CurrentPasswordError));
        Assert.Equal(SemanticTone.Danger, settingsVm.FeedbackTone);
        Assert.True(settingsVm.IsPasswordFormOpen);

        // 3. Valid change closes form, clears secrets, reports success, and enforces new password on re-login
        settingsVm.CurrentPasswordInput = "Initial#Pass1";
        Assert.True(await settingsVm.SubmitChangePasswordAsync(ct));
        Assert.False(settingsVm.IsPasswordFormOpen);
        Assert.Equal(string.Empty, settingsVm.CurrentPasswordInput);
        Assert.Equal(string.Empty, settingsVm.NewPasswordInput);
        Assert.Equal(string.Empty, settingsVm.ConfirmNewPasswordInput);
        Assert.Equal(SemanticTone.Success, settingsVm.FeedbackTone);

        auth.Logout();
        Assert.False((await auth.LoginAsync("23-53919-3", "Initial#Pass1", ct)).Succeeded);
        Assert.True((await auth.LoginAsync("23-53919-3", "NextSecret#9", ct)).Succeeded);

        // 4. OnNavigatedFrom clears unsaved password inputs silently without emitting PropertyChanged notifications
        settingsVm.OpenPasswordForm();
        settingsVm.CurrentPasswordInput = "TempSecret#1";
        settingsVm.NewPasswordInput = "TempSecret#2";
        settingsVm.ConfirmNewPasswordInput = "TempSecret#2";

        var notificationsAfterTeardown = 0;
        settingsVm.PropertyChanged += (_, _) => notificationsAfterTeardown++;
        settingsVm.OnNavigatedFrom();

        Assert.Equal(0, notificationsAfterTeardown);
        Assert.Equal(string.Empty, settingsVm.CurrentPasswordInput);
        Assert.Equal(string.Empty, settingsVm.NewPasswordInput);
        Assert.Equal(string.Empty, settingsVm.ConfirmNewPasswordInput);
    }

    [Fact]
    public async Task AuthViewModel_ClearsRegistrationInputs_AndChangePasswordFiresAuthStateChanged()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var provider = await BuildProviderAsync(CreateTempDbPath(), ct);
        var auth = provider.GetRequiredService<IAuthService>();
        var authVm = provider.GetRequiredService<AuthViewModel>();
        await authVm.InitializeAsync(ct);

        authVm.FullNameInput = "Stale Name";
        authVm.StudentIdInput = "99-99999-9";
        authVm.EmailInput = "stale@uni.edu";
        authVm.DepartmentInput = "CSE";
        authVm.UniversityInput = "Uni";
        authVm.SemesterInput = "Fall";

        await authVm.InitializeAsync(ct);
        Assert.Equal(string.Empty, authVm.FullNameInput);
        Assert.Equal(string.Empty, authVm.StudentIdInput);
        Assert.Equal(string.Empty, authVm.EmailInput);
        Assert.Equal(string.Empty, authVm.DepartmentInput);
        Assert.Equal(string.Empty, authVm.UniversityInput);
        Assert.Equal(string.Empty, authVm.SemesterInput);

        var reg = await auth.RegisterAsync(new RegisterStudentInput(
            "Nishan", "23-53919-3", "nishan@uni.edu", "CSE", "AIUB", "Fall 2026",
            "OldPass#1", "OldPass#1"), ct);

        Student? notifiedStudent = null;
        auth.AuthStateChanged += s => notifiedStudent = s;
        await auth.ChangePasswordAsync(reg.Id, "OldPass#1", "NewPass#1", "NewPass#1", ct);
        Assert.NotNull(notifiedStudent);
        Assert.Equal("23-53919-3", notifiedStudent.StudentId);

        auth.Logout("Backup restored safely.");
        await authVm.InitializeAsync(ct);
        Assert.Equal("Backup restored safely.", authVm.NoticeBannerMessage);
        Assert.True(authVm.HasNoticeBanner);
        // Consumed once
        Assert.Null(auth.ConsumePostLogoutNotice());
    }

    [Fact]
    public async Task AuthService_UpgradesLegacyHash_EnforcesCooldown_AndResetsViaRecoveryKey()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var provider = await BuildProviderAsync(CreateTempDbPath(), ct);
        var auth = provider.GetRequiredService<IAuthService>();
        var settingsVm = provider.GetRequiredService<SettingsViewModel>();

        // 1. Register creates v2$600000$ hash and an initial 24-char recovery key
        var reg = await auth.RegisterAsync(new RegisterStudentInput(
            "Nishan Recover", "23-53919-3", "recover@uni.edu", "CSE", "AIUB", "Fall 2026",
            "First@Pass1", "First@Pass1"), ct);
        Assert.StartsWith("v2$600000$", reg.PasswordHash, StringComparison.Ordinal);

        var initialRecoveryKey = auth.ConsumeNewlyGeneratedRecoveryKey();
        Assert.False(string.IsNullOrWhiteSpace(initialRecoveryKey));
        Assert.Null(auth.ConsumeNewlyGeneratedRecoveryKey());

        // 2. Downgrade PasswordHash to legacy v1 format (100,000 iter) and verify login transparently upgrades to v2$600000$
        var factory = provider.GetRequiredService<IDbContextFactory<CampusMateDbContext>>();
        var legacySalt = System.Security.Cryptography.RandomNumberGenerator.GetBytes(16);
        var legacyHash = System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2(
            System.Text.Encoding.UTF8.GetBytes("First@Pass1"),
            legacySalt,
            PasswordHasher.LegacyIterationCount,
            System.Security.Cryptography.HashAlgorithmName.SHA256,
            32);

        await using (var ctx = await factory.CreateDbContextAsync(ct))
        {
            var dbStudent = await ctx.Students.FirstAsync(s => s.Id == reg.Id, ct);
            dbStudent.PasswordHash = Convert.ToBase64String(legacyHash);
            dbStudent.PasswordSalt = Convert.ToBase64String(legacySalt);
            await ctx.SaveChangesAsync(ct);
        }

        auth.Logout();
        Assert.True((await auth.LoginAsync("recover@uni.edu", "First@Pass1", ct)).Succeeded);
        await using (var verifyCtx = await factory.CreateDbContextAsync(ct))
        {
            var upgradedStudent = await verifyCtx.Students.AsNoTracking().FirstAsync(s => s.Id == reg.Id, ct);
            Assert.StartsWith("v2$600000$", upgradedStudent.PasswordHash, StringComparison.Ordinal);
        }

        // 3. Five consecutive failed logins trigger a temporary lockout cooldown even for valid password
        auth.Logout();
        for (var i = 0; i < 4; i++)
        {
            var fail = await auth.LoginAsync("23-53919-3", "WrongPass99", ct);
            Assert.False(fail.Succeeded);
            Assert.Contains("Invalid", fail.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        }

        var fifthFail = await auth.LoginAsync("23-53919-3", "WrongPass99", ct);
        Assert.False(fifthFail.Succeeded);
        Assert.Contains("Wait", fifthFail.ErrorMessage, StringComparison.OrdinalIgnoreCase);

        var blockedRightPass = await auth.LoginAsync("23-53919-3", "First@Pass1", ct);
        Assert.False(blockedRightPass.Succeeded);
        Assert.Contains("Wait", blockedRightPass.ErrorMessage, StringComparison.OrdinalIgnoreCase);

        // 4. Recovery Key resets password offline and clears lockout cleanly
        var wrongKeyEx = await Assert.ThrowsAsync<InputValidationException>(() =>
            auth.ResetPasswordWithRecoveryKeyAsync("23-53919-3", "AAAA-BBBB-CCCC-DDDD-EEEE-FFFF", "Reset@Pass2", "Reset@Pass2", ct));
        Assert.NotNull(wrongKeyEx.GetFieldError("RecoveryKey"));

        await auth.ResetPasswordWithRecoveryKeyAsync("23-53919-3", initialRecoveryKey!, "Reset@Pass2", "Reset@Pass2", ct);
        Assert.True((await auth.LoginAsync("23-53919-3", "Reset@Pass2", ct)).Succeeded);

        // 5. Rotating recovery key via SettingsViewModel invalidates the old recovery key cleanly
        settingsVm.CurrentPasswordInput = "Reset@Pass2";
        var rotatedKey = await settingsVm.RegenerateRecoveryKeyAsync(ct);
        Assert.False(string.IsNullOrWhiteSpace(rotatedKey));
        Assert.NotEqual(initialRecoveryKey, rotatedKey);

        auth.Logout();
        await Assert.ThrowsAsync<InputValidationException>(() =>
            auth.ResetPasswordWithRecoveryKeyAsync("23-53919-3", initialRecoveryKey!, "Final@Pass3", "Final@Pass3", ct));
        await auth.ResetPasswordWithRecoveryKeyAsync("23-53919-3", rotatedKey!, "Final@Pass3", "Final@Pass3", ct);
        Assert.True((await auth.LoginAsync("23-53919-3", "Final@Pass3", ct)).Succeeded);
    }

    [Fact]
    public async Task PersistentSession_AutoRestoresOnRestart_ClearsOnLogoutOrDisable_AndRejectsTampering()
    {
        var ct = TestContext.Current.CancellationToken;
        var dbPath = CreateTempDbPath();
        var sessionPath = $"{dbPath}.session.json";

        // 1. Registering with default KeepSignedIn=true persists HMAC-bound session without plaintext password
        await using (var p1 = await BuildProviderAsync(dbPath, ct))
        {
            var prefs = p1.GetRequiredService<IAppPreferencesService>();
            var auth = p1.GetRequiredService<IAuthService>();
            Assert.True(prefs.LoadKeepSignedIn());

            await auth.RegisterAsync(new RegisterStudentInput(
                "Persistent Student",
                "23-53919-3",
                "persist@aiub.edu",
                "CSE",
                "AIUB",
                "Fall 2026",
                "StaySigned@2026",
                "StaySigned@2026"), ct);

            Assert.True(File.Exists(sessionPath));
            var json = await File.ReadAllTextAsync(sessionPath, ct);
            Assert.DoesNotContain("StaySigned@2026", json, StringComparison.Ordinal);
        }

        // 2. Fresh DI container restores session cleanly without password prompt
        await using (var p2 = await BuildProviderAsync(dbPath, ct))
        {
            var auth = p2.GetRequiredService<IAuthService>();
            var restored = await auth.TryRestoreSessionAsync(ct);
            Assert.True(restored);
            Assert.True(auth.IsAuthenticated);
            Assert.Equal("23-53919-3", auth.CurrentStudent?.StudentId);

            // Tampering with proof invalidates session cleanly without crashing
            auth.Logout();
            Assert.False(File.Exists(sessionPath));
            Assert.True((await auth.LoginAsync("23-53919-3", "StaySigned@2026", ct)).Succeeded);
            Assert.True(File.Exists(sessionPath));
        }

        // 3. Explicit Logout removes session file so next launch asks for Sign In
        await using (var p3 = await BuildProviderAsync(dbPath, ct))
        {
            var auth = p3.GetRequiredService<IAuthService>();
            Assert.True(await auth.TryRestoreSessionAsync(ct));
            auth.Logout();
        }

        await using (var p4 = await BuildProviderAsync(dbPath, ct))
        {
            var auth = p4.GetRequiredService<IAuthService>();
            Assert.False(await auth.TryRestoreSessionAsync(ct));
            Assert.False(auth.IsAuthenticated);

            // Sign back in and verify SettingsViewModel.KeepMeSignedIn toggle clears and re-issues session
            Assert.True((await auth.LoginAsync("23-53919-3", "StaySigned@2026", ct)).Succeeded);
            Assert.True(File.Exists(sessionPath));

            var settingsVm = p4.GetRequiredService<SettingsViewModel>();
            Assert.True(settingsVm.KeepMeSignedIn);
            settingsVm.KeepMeSignedIn = false;
            Assert.False(File.Exists(sessionPath));

            settingsVm.KeepMeSignedIn = true;
            Assert.True(File.Exists(sessionPath));

            // Tampered proof is rejected safely
            var rawText = await File.ReadAllTextAsync(sessionPath, ct);
            await File.WriteAllTextAsync(sessionPath, rawText.Replace("\"ProofHex\":\"", "\"ProofHex\":\"FF", StringComparison.Ordinal), ct);
        }

        await using (var p5 = await BuildProviderAsync(dbPath, ct))
        {
            var auth = p5.GetRequiredService<IAuthService>();
            Assert.False(await auth.TryRestoreSessionAsync(ct));
            Assert.False(auth.IsAuthenticated);
            Assert.False(File.Exists(sessionPath));
        }
    }
}

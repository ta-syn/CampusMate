using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Infrastructure;
using CampusMate.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusMate.Services;

/// <summary>
/// Implements offline single-student account registration, PBKDF2-SHA256 login,
/// HMAC-bound persistent device session restore, legacy password upgrade,
/// password change, and explicit logout/lock cleanly against SQLite.
/// </summary>
public sealed class AuthService : IAuthService
{
    private const int MaxFailedLoginAttempts = 5;
    private const int LockoutCooldownSeconds = 30;
    private const int SessionLifetimeDays = 30;

    private static readonly JsonSerializerOptions SessionJsonOptions = new()
    {
        WriteIndented = false
    };

    private readonly IDbContextFactory<CampusMateDbContext> _contextFactory;
    private readonly IAppPreferencesService? _preferencesService;
    private readonly string? _databaseFilePath;
    private readonly string? _sessionFilePath;
    private readonly string? _recoveryThrottleFilePath;
    private readonly object _recoveryThrottleLock = new();
    private readonly object _sessionFileLock = new();
    private readonly Dictionary<string, (int FailedAttempts, DateTime? LockoutUntilUtc)> _recoveryAttemptState = new(StringComparer.OrdinalIgnoreCase);
    private Student? _currentStudent;
    private string? _pendingPostLogoutNotice;
    private string? _pendingNewRecoveryKey;

    public AuthService(
        IDbContextFactory<CampusMateDbContext> contextFactory,
        IDatabasePathProvider? databasePathProvider = null,
        IAppPreferencesService? preferencesService = null)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        _contextFactory = contextFactory;
        _preferencesService = preferencesService;
        _databaseFilePath = databasePathProvider?.DatabaseFilePath;
        _sessionFilePath = string.IsNullOrWhiteSpace(_databaseFilePath)
            ? null
            : $"{_databaseFilePath}.session.json";
        _recoveryThrottleFilePath = string.IsNullOrWhiteSpace(_databaseFilePath)
            ? null
            : $"{_databaseFilePath}.recovery-throttle.json";
        LoadRecoveryThrottleUnsafe();
    }

    public Student? CurrentStudent => _currentStudent;

    public bool IsAuthenticated => _currentStudent is not null;

    public event Action<Student?>? AuthStateChanged;

    public async Task<AuthStartupState> GetStartupStateAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var existing = await CampusMateCompiledQueries.FirstOrDefaultAsync(
                CampusMateCompiledQueries.ActiveStudentProfiles(context),
                cancellationToken);

            if (existing is null)
            {
                return new AuthStartupState(AuthMode.Register, null);
            }

            if (string.IsNullOrWhiteSpace(existing.PasswordHash) ||
                string.IsNullOrWhiteSpace(existing.PasswordSalt))
            {
                return new AuthStartupState(AuthMode.SetPassword, existing);
            }

            return new AuthStartupState(AuthMode.Login, existing);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "AuthService.GetStartupStateAsync");
        }
    }

    public async Task<Student> RegisterAsync(RegisterStudentInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = AcademicValidators.ValidateRegistration(input);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var normalizedProfile = AcademicValidators.NormalizeStudent(new StudentInput(
            input.FullName,
            input.StudentId,
            input.Email,
            input.Department,
            input.University,
            input.Semester));

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            if (await context.Students.AnyAsync(cancellationToken))
            {
                throw new InputValidationException(
                    "An active student account already exists on this device. Please sign in instead.");
            }

            await StudentService.EnsureUniqueIdentityAsync(context, excludeId: null, normalizedProfile, cancellationToken);

            var (hash, salt) = PasswordHasher.CreateHash(input.Password);
            var rawRecoveryKey = PasswordHasher.GenerateRecoveryKey();
            var (recoveryHash, recoverySalt) = PasswordHasher.CreateHash(PasswordHasher.NormalizeRecoveryKey(rawRecoveryKey));
            var now = DateTime.UtcNow;

            var student = new Student
            {
                FullName = normalizedProfile.FullName,
                StudentId = normalizedProfile.StudentId,
                Email = normalizedProfile.Email,
                Department = normalizedProfile.Department,
                University = normalizedProfile.University,
                Semester = normalizedProfile.Semester,
                PasswordHash = hash,
                PasswordSalt = salt,
                RecoveryKeyHash = recoveryHash,
                RecoveryKeySalt = recoverySalt,
                CreatedAt = now,
                UpdatedAt = now
            };

            context.Students.Add(student);
            if (!await context.Semesters.AnyAsync(cancellationToken) &&
                !string.IsNullOrWhiteSpace(student.Semester))
            {
                context.Semesters.Add(new Semester
                {
                    Name = student.Semester.Trim(),
                    IsCurrent = true,
                    IsArchived = false,
                    CreatedAt = now,
                    UpdatedAt = now
                });
            }

            await context.SaveChangesAsync(cancellationToken);

            _pendingNewRecoveryKey = rawRecoveryKey;
            SetAuthenticatedStudentAndPersistIfEnabled(student);
            return student;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (InputValidationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "AuthService.RegisterAsync");
        }
    }

    public async Task<Student> CompletePasswordSetupAsync(
        int studentId,
        string password,
        string confirmPassword,
        CancellationToken cancellationToken = default)
    {
        var errors = AcademicValidators.ValidatePasswordPair(password, confirmPassword);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var existing = await context.Students.FirstOrDefaultAsync(s => s.Id == studentId, cancellationToken);
            if (existing is null)
            {
                throw new InputValidationException("The student profile could not be found. Please register a new account.");
            }

            var (hash, salt) = PasswordHasher.CreateHash(password);
            existing.PasswordHash = hash;
            existing.PasswordSalt = salt;
            if (string.IsNullOrWhiteSpace(existing.RecoveryKeyHash) || string.IsNullOrWhiteSpace(existing.RecoveryKeySalt))
            {
                var rawRecoveryKey = PasswordHasher.GenerateRecoveryKey();
                var (recoveryHash, recoverySalt) = PasswordHasher.CreateHash(PasswordHasher.NormalizeRecoveryKey(rawRecoveryKey));
                existing.RecoveryKeyHash = recoveryHash;
                existing.RecoveryKeySalt = recoverySalt;
                _pendingNewRecoveryKey = rawRecoveryKey;
            }

            existing.FailedLoginCount = 0;
            existing.LockoutUntilUtc = null;
            existing.UpdatedAt = DateTime.UtcNow;

            await context.SaveChangesAsync(cancellationToken);

            SetAuthenticatedStudentAndPersistIfEnabled(existing);
            return existing;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (InputValidationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "AuthService.CompletePasswordSetupAsync");
        }
    }

    public async Task<LoginResult> LoginAsync(
        string identifier,
        string password,
        CancellationToken cancellationToken = default)
    {
        var errors = AcademicValidators.ValidateLogin(identifier, password);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var trimmedIdentifier = identifier.Trim();

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var matched = await context.Students
                .FirstOrDefaultAsync(
                    s => s.StudentId == trimmedIdentifier || s.Email == trimmedIdentifier,
                    cancellationToken);

            if (matched is not null && matched.LockoutUntilUtc is { } lockoutUntil && lockoutUntil > DateTime.UtcNow)
            {
                var remainingSeconds = Math.Max(1, (int)Math.Ceiling((lockoutUntil - DateTime.UtcNow).TotalSeconds));
                return new LoginResult(
                    Succeeded: false,
                    Student: null,
                    ErrorMessage: $"Too many failed login attempts. Wait {remainingSeconds}s before trying again.");
            }

            var needsUpgrade = false;
            var isVerified = matched is not null &&
                             PasswordHasher.Verify(password, matched.PasswordHash, matched.PasswordSalt, out needsUpgrade);

            if (matched is null || !isVerified)
            {
                if (matched is not null)
                {
                    matched.FailedLoginCount++;
                    if (matched.FailedLoginCount >= MaxFailedLoginAttempts)
                    {
                        matched.FailedLoginCount = 0;
                        matched.LockoutUntilUtc = DateTime.UtcNow.AddSeconds(LockoutCooldownSeconds);
                    }

                    matched.UpdatedAt = DateTime.UtcNow;
                    await context.SaveChangesAsync(cancellationToken);

                    if (matched.LockoutUntilUtc is { } newLock && newLock > DateTime.UtcNow)
                    {
                        return new LoginResult(
                            Succeeded: false,
                            Student: null,
                            ErrorMessage: $"Too many failed login attempts. Wait {LockoutCooldownSeconds}s before trying again.");
                    }
                }

                return new LoginResult(
                    Succeeded: false,
                    Student: null,
                    ErrorMessage: "Invalid Student ID / email or password.");
            }

            var needsSave = matched.FailedLoginCount != 0 || matched.LockoutUntilUtc is not null;
            matched.FailedLoginCount = 0;
            matched.LockoutUntilUtc = null;

            if (needsUpgrade)
            {
                var (upgradedHash, upgradedSalt) = PasswordHasher.CreateHash(password);
                matched.PasswordHash = upgradedHash;
                matched.PasswordSalt = upgradedSalt;
                needsSave = true;
            }

            if (needsSave)
            {
                matched.UpdatedAt = DateTime.UtcNow;
                await context.SaveChangesAsync(cancellationToken);
            }

            SetAuthenticatedStudentAndPersistIfEnabled(matched);
            return new LoginResult(Succeeded: true, Student: matched, ErrorMessage: null);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "AuthService.LoginAsync");
        }
    }

    public async Task ChangePasswordAsync(
        int studentId,
        string currentPassword,
        string newPassword,
        string confirmPassword,
        CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string>(
            AcademicValidators.ValidatePasswordPair(newPassword, confirmPassword, "NewPassword", "ConfirmNewPassword"),
            StringComparer.Ordinal);

        if (string.IsNullOrEmpty(currentPassword))
        {
            errors["CurrentPassword"] = "Current password is required.";
        }

        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var existing = await context.Students.FirstOrDefaultAsync(s => s.Id == studentId, cancellationToken);
            if (existing is null)
            {
                throw new InputValidationException("The student profile could not be found.");
            }

            if (!PasswordHasher.Verify(currentPassword, existing.PasswordHash, existing.PasswordSalt))
            {
                throw InputValidationException.FromErrors(new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["CurrentPassword"] = "Current password is incorrect."
                });
            }

            var (hash, salt) = PasswordHasher.CreateHash(newPassword);
            existing.PasswordHash = hash;
            existing.PasswordSalt = salt;
            existing.UpdatedAt = DateTime.UtcNow;

            await context.SaveChangesAsync(cancellationToken);

            if (_currentStudent?.Id == existing.Id)
            {
                SetAuthenticatedStudentAndPersistIfEnabled(existing);
            }
            else
            {
                ClearSavedSession();
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (InputValidationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "AuthService.ChangePasswordAsync");
        }
    }

    public async Task<string> RegenerateRecoveryKeyAsync(
        int studentId,
        string currentPassword,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(currentPassword))
        {
            throw InputValidationException.FromErrors(new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["CurrentPassword"] = "Current password is required to generate a recovery key."
            });
        }

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var existing = await context.Students.FirstOrDefaultAsync(s => s.Id == studentId, cancellationToken);
            if (existing is null)
            {
                throw new InputValidationException("The student profile could not be found.");
            }

            if (!PasswordHasher.Verify(currentPassword, existing.PasswordHash, existing.PasswordSalt))
            {
                throw InputValidationException.FromErrors(new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["CurrentPassword"] = "Current password is incorrect."
                });
            }

            var rawRecoveryKey = PasswordHasher.GenerateRecoveryKey();
            var (recoveryHash, recoverySalt) = PasswordHasher.CreateHash(PasswordHasher.NormalizeRecoveryKey(rawRecoveryKey));
            existing.RecoveryKeyHash = recoveryHash;
            existing.RecoveryKeySalt = recoverySalt;
            existing.UpdatedAt = DateTime.UtcNow;

            await context.SaveChangesAsync(cancellationToken);

            if (_currentStudent?.Id == existing.Id)
            {
                SetAuthenticatedStudentAndPersistIfEnabled(existing);
            }
            else
            {
                ClearSavedSession();
            }

            return rawRecoveryKey;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (InputValidationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "AuthService.RegenerateRecoveryKeyAsync");
        }
    }

    public async Task ResetPasswordWithRecoveryKeyAsync(
        string identifier,
        string recoveryKey,
        string newPassword,
        string confirmPassword,
        CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string>(
            AcademicValidators.ValidatePasswordPair(newPassword, confirmPassword, "Password", "ConfirmPassword"),
            StringComparer.Ordinal);

        if (string.IsNullOrWhiteSpace(identifier))
        {
            errors["LoginIdentifier"] = "Enter your Student ID or email address.";
        }

        var normalizedKey = PasswordHasher.NormalizeRecoveryKey(recoveryKey);
        if (normalizedKey.Length < 16)
        {
            errors["RecoveryKey"] = "Enter your 24-character offline Recovery Key.";
        }

        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var trimmedId = identifier.Trim();
        lock (_recoveryThrottleLock)
        {
            if (_recoveryAttemptState.TryGetValue(trimmedId, out var throttle) &&
                throttle.LockoutUntilUtc is { } lockedUntil &&
                lockedUntil > DateTime.UtcNow)
            {
                var remainingSeconds = Math.Max(1, (int)Math.Ceiling((lockedUntil - DateTime.UtcNow).TotalSeconds));
                throw InputValidationException.FromErrors(new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["RecoveryKey"] = $"Too many failed recovery key attempts. Wait {remainingSeconds}s before trying again."
                });
            }
        }

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var existing = await context.Students
                .FirstOrDefaultAsync(
                    s => s.StudentId == trimmedId || s.Email == trimmedId,
                    cancellationToken);

            if (existing is not null)
            {
                lock (_recoveryThrottleLock)
                {
                    if (_recoveryAttemptState.TryGetValue(existing.StudentId, out var canonicalThrottle) &&
                        canonicalThrottle.LockoutUntilUtc is { } canonicalLockedUntil &&
                        canonicalLockedUntil > DateTime.UtcNow)
                    {
                        var remainingSeconds = Math.Max(1, (int)Math.Ceiling((canonicalLockedUntil - DateTime.UtcNow).TotalSeconds));
                        throw InputValidationException.FromErrors(new Dictionary<string, string>(StringComparer.Ordinal)
                        {
                            ["RecoveryKey"] = $"Too many failed recovery key attempts. Wait {remainingSeconds}s before trying again."
                        });
                    }
                }
            }

            if (existing is null ||
                string.IsNullOrWhiteSpace(existing.RecoveryKeyHash) ||
                string.IsNullOrWhiteSpace(existing.RecoveryKeySalt) ||
                !PasswordHasher.Verify(normalizedKey, existing.RecoveryKeyHash, existing.RecoveryKeySalt))
            {
                var throttleKey = existing?.StudentId ?? trimmedId;
                var message = "Invalid Student ID / email or Recovery Key.";
                lock (_recoveryThrottleLock)
                {
                    _recoveryAttemptState.TryGetValue(throttleKey, out var current);
                    var nextCount = current.FailedAttempts + 1;
                    if (nextCount >= MaxFailedLoginAttempts)
                    {
                        _recoveryAttemptState[throttleKey] = (0, DateTime.UtcNow.AddSeconds(LockoutCooldownSeconds));
                        message = $"Too many failed recovery key attempts. Wait {LockoutCooldownSeconds}s before trying again.";
                    }
                    else
                    {
                        _recoveryAttemptState[throttleKey] = (nextCount, null);
                    }
                    SaveRecoveryThrottleUnsafe();
                }

                throw InputValidationException.FromErrors(new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["RecoveryKey"] = message
                });
            }

            lock (_recoveryThrottleLock)
            {
                var clearedCanonical = _recoveryAttemptState.Remove(existing.StudentId);
                var clearedInput = !string.Equals(existing.StudentId, trimmedId, StringComparison.Ordinal) &&
                                   _recoveryAttemptState.Remove(trimmedId);
                if (clearedCanonical || clearedInput)
                {
                    SaveRecoveryThrottleUnsafe();
                }
            }

            var (hash, salt) = PasswordHasher.CreateHash(newPassword);
            existing.PasswordHash = hash;
            existing.PasswordSalt = salt;
            existing.FailedLoginCount = 0;
            existing.LockoutUntilUtc = null;
            existing.UpdatedAt = DateTime.UtcNow;

            await context.SaveChangesAsync(cancellationToken);
            ClearSavedSession();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (InputValidationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "AuthService.ResetPasswordWithRecoveryKeyAsync");
        }
    }

    public async Task<bool> TryRestoreSessionAsync(CancellationToken cancellationToken = default)
    {
        if (!IsKeepSignedInEnabled() || string.IsNullOrWhiteSpace(_sessionFilePath))
        {
            ClearSavedSession();
            return false;
        }

        DeviceSessionPayload? payload;
        lock (_sessionFileLock)
        {
            payload = ReadSessionPayloadUnsafe();
        }

        if (payload is null ||
            payload.StudentRecordId <= 0 ||
            string.IsNullOrWhiteSpace(payload.NonceBase64) ||
            string.IsNullOrWhiteSpace(payload.ProofHex) ||
            payload.ExpiresAtUtc <= DateTime.UtcNow)
        {
            ClearSavedSession();
            return false;
        }

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var student = await context.Students
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == payload.StudentRecordId, cancellationToken);

            if (student is null ||
                string.IsNullOrWhiteSpace(student.PasswordHash) ||
                string.IsNullOrWhiteSpace(student.PasswordSalt) ||
                (student.LockoutUntilUtc is { } lockedUntil && lockedUntil > DateTime.UtcNow) ||
                !VerifySessionProof(payload, student, _databaseFilePath))
            {
                ClearSavedSession();
                return false;
            }

            // Refresh rolling 30-day session expiration and update authenticated state cleanly.
            PersistDeviceSession(student);
            SetAuthenticatedStudent(student);
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"Could not restore persistent desktop session: {ex.Message}");
            return false;
        }
    }

    public void PersistCurrentSession()
    {
        if (_currentStudent is { } active && IsKeepSignedInEnabled())
        {
            PersistDeviceSession(active);
        }
    }

    public void ClearSavedSession()
    {
        if (string.IsNullOrWhiteSpace(_sessionFilePath))
        {
            return;
        }

        lock (_sessionFileLock)
        {
            DeleteSessionFileUnsafe();
        }
    }

    public string? ConsumeNewlyGeneratedRecoveryKey()
    {
        var key = _pendingNewRecoveryKey;
        _pendingNewRecoveryKey = null;
        return key;
    }

    public void SyncAuthenticatedStudent(Student student)
    {
        ArgumentNullException.ThrowIfNull(student);
        if (_currentStudent?.Id == student.Id)
        {
            SetAuthenticatedStudent(student);
        }
    }

    public void Logout(string? noticeMessage = null)
    {
        ClearSavedSession();
        _pendingPostLogoutNotice = string.IsNullOrWhiteSpace(noticeMessage) ? null : noticeMessage.Trim();
        SetAuthenticatedStudent(null);
    }

    public string? ConsumePostLogoutNotice()
    {
        var notice = _pendingPostLogoutNotice;
        _pendingPostLogoutNotice = null;
        return notice;
    }

    private void SetAuthenticatedStudent(Student? student)
    {
        _currentStudent = student;
        AuthStateChanged?.Invoke(student);
    }

    private void SetAuthenticatedStudentAndPersistIfEnabled(Student student)
    {
        if (IsKeepSignedInEnabled())
        {
            PersistDeviceSession(student);
        }
        else
        {
            ClearSavedSession();
        }

        SetAuthenticatedStudent(student);
    }

    private bool IsKeepSignedInEnabled() => _preferencesService?.LoadKeepSignedIn() ?? true;

    private void PersistDeviceSession(Student student)
    {
        if (string.IsNullOrWhiteSpace(_sessionFilePath) ||
            string.IsNullOrWhiteSpace(student.PasswordHash) ||
            string.IsNullOrWhiteSpace(_databaseFilePath))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var expires = now.AddDays(SessionLifetimeDays);
        var nonceBytes = RandomNumberGenerator.GetBytes(24);
        var nonceBase64 = Convert.ToBase64String(nonceBytes);
        var proofHex = ComputeSessionProofHex(
            student.Id,
            now,
            expires,
            nonceBase64,
            student.PasswordHash,
            _databaseFilePath);

        var payload = new DeviceSessionPayload
        {
            StudentRecordId = student.Id,
            IssuedAtUtc = now,
            ExpiresAtUtc = expires,
            NonceBase64 = nonceBase64,
            ProofHex = proofHex
        };

        lock (_sessionFileLock)
        {
            WriteSessionPayloadUnsafe(payload);
        }
    }

    private DeviceSessionPayload? ReadSessionPayloadUnsafe()
    {
        if (string.IsNullOrWhiteSpace(_sessionFilePath) || !File.Exists(_sessionFilePath))
        {
            return null;
        }

        try
        {
            var json = File.ReadAllText(_sessionFilePath);
            return JsonSerializer.Deserialize<DeviceSessionPayload>(json, SessionJsonOptions);
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"Could not parse session file '{_sessionFilePath}': {ex.Message}");
            return null;
        }
    }

    private void WriteSessionPayloadUnsafe(DeviceSessionPayload payload)
    {
        if (string.IsNullOrWhiteSpace(_sessionFilePath))
        {
            return;
        }

        var tempPath = $"{_sessionFilePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            var directory = Path.GetDirectoryName(_sessionFilePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(payload, SessionJsonOptions);
            FileSecurityHelper.WriteAllTextRestricted(tempPath, json);
            File.Move(tempPath, _sessionFilePath, overwrite: true);
            FileSecurityHelper.RestrictOwnerOnlyPermissions(_sessionFilePath);
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"Could not save session file '{_sessionFilePath}': {ex.Message}");
            try
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch
            {
                // Ignore temp cleanup races.
            }
        }
    }

    private void DeleteSessionFileUnsafe()
    {
        if (string.IsNullOrWhiteSpace(_sessionFilePath) || !File.Exists(_sessionFilePath))
        {
            return;
        }

        try
        {
            File.Delete(_sessionFilePath);
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"Could not remove session file '{_sessionFilePath}': {ex.Message}");
        }
    }

    private static bool VerifySessionProof(
        DeviceSessionPayload payload,
        Student student,
        string? databaseFilePath)
    {
        if (string.IsNullOrWhiteSpace(student.PasswordHash) ||
            string.IsNullOrWhiteSpace(databaseFilePath))
        {
            return false;
        }

        try
        {
            var expectedHex = ComputeSessionProofHex(
                student.Id,
                payload.IssuedAtUtc,
                payload.ExpiresAtUtc,
                payload.NonceBase64,
                student.PasswordHash,
                databaseFilePath);

            var expectedBytes = Convert.FromHexString(expectedHex);
            var actualBytes = Convert.FromHexString(payload.ProofHex.Trim());
            return expectedBytes.Length == actualBytes.Length &&
                   CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static string ComputeSessionProofHex(
        int studentRecordId,
        DateTime issuedAtUtc,
        DateTime expiresAtUtc,
        string nonceBase64,
        string passwordHash,
        string databaseFilePath)
    {
        var normalizedDbPath = Path.GetFullPath(databaseFilePath);
        var keyBytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{passwordHash}|{normalizedDbPath}"));
        try
        {
            var message = string.Create(
                CultureInfo.InvariantCulture,
                $"v1|{studentRecordId}|{issuedAtUtc.ToUniversalTime():O}|{expiresAtUtc.ToUniversalTime():O}|{nonceBase64}");
            var messageBytes = Encoding.UTF8.GetBytes(message);
            var mac = HMACSHA256.HashData(keyBytes, messageBytes);
            return Convert.ToHexString(mac);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(keyBytes);
        }
    }

    private sealed class DeviceSessionPayload
    {
        public int StudentRecordId { get; set; }
        public DateTime IssuedAtUtc { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
        public string NonceBase64 { get; set; } = string.Empty;
        public string ProofHex { get; set; } = string.Empty;
    }

    private void LoadRecoveryThrottleUnsafe()
    {
        if (string.IsNullOrWhiteSpace(_recoveryThrottleFilePath) || !File.Exists(_recoveryThrottleFilePath))
        {
            return;
        }

        try
        {
            var json = File.ReadAllText(_recoveryThrottleFilePath);
            var parsed = JsonSerializer.Deserialize<Dictionary<string, RecoveryThrottleEntry>>(json);
            if (parsed is null)
            {
                return;
            }

            var now = DateTime.UtcNow;
            lock (_recoveryThrottleLock)
            {
                foreach (var (key, entry) in parsed)
                {
                    if (!string.IsNullOrWhiteSpace(key) &&
                        (entry.FailedAttempts > 0 || (entry.LockoutUntilUtc is { } u && u > now)))
                    {
                        _recoveryAttemptState[key] = (entry.FailedAttempts, entry.LockoutUntilUtc);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"Could not load recovery throttle file '{_recoveryThrottleFilePath}': {ex.Message}");
        }
    }

    private void SaveRecoveryThrottleUnsafe()
    {
        if (string.IsNullOrWhiteSpace(_recoveryThrottleFilePath))
        {
            return;
        }

        var tempPath = $"{_recoveryThrottleFilePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            var directory = Path.GetDirectoryName(_recoveryThrottleFilePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var snapshot = _recoveryAttemptState.ToDictionary(
                kv => kv.Key,
                kv => new RecoveryThrottleEntry(kv.Value.FailedAttempts, kv.Value.LockoutUntilUtc),
                StringComparer.OrdinalIgnoreCase);

            var json = JsonSerializer.Serialize(snapshot, SessionJsonOptions);
            FileSecurityHelper.WriteAllTextRestricted(tempPath, json);
            File.Move(tempPath, _recoveryThrottleFilePath, overwrite: true);
            FileSecurityHelper.RestrictOwnerOnlyPermissions(_recoveryThrottleFilePath);
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"Could not save recovery throttle file '{_recoveryThrottleFilePath}': {ex.Message}");
            try
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch
            {
                // Ignore temp cleanup races.
            }
        }
    }

    private sealed record RecoveryThrottleEntry(int FailedAttempts, DateTime? LockoutUntilUtc);
}

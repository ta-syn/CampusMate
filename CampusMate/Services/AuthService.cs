using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusMate.Services;

/// <summary>
/// Implements offline single-student account registration, PBKDF2-SHA256 login,
/// legacy password upgrade, password change, and logout cleanly against SQLite.
/// </summary>
public sealed class AuthService : IAuthService
{
    private readonly IDbContextFactory<CampusMateDbContext> _contextFactory;
    private Student? _currentStudent;
    private string? _pendingPostLogoutNotice;

    public AuthService(IDbContextFactory<CampusMateDbContext> contextFactory)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        _contextFactory = contextFactory;
    }

    public Student? CurrentStudent => _currentStudent;

    public bool IsAuthenticated => _currentStudent is not null;

    public event Action<Student?>? AuthStateChanged;

    public async Task<AuthStartupState> GetStartupStateAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var existing = await context.Students
                .AsNoTracking()
                .OrderBy(s => s.Id)
                .FirstOrDefaultAsync(cancellationToken);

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
                CreatedAt = now,
                UpdatedAt = now
            };

            context.Students.Add(student);
            await context.SaveChangesAsync(cancellationToken);

            SetAuthenticatedStudent(student);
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
            existing.UpdatedAt = DateTime.UtcNow;

            await context.SaveChangesAsync(cancellationToken);

            SetAuthenticatedStudent(existing);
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

        var normalizedIdentifier = identifier.Trim().ToUpperInvariant();

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var students = await context.Students.AsNoTracking().ToListAsync(cancellationToken);

            var matched = students.FirstOrDefault(s =>
                s.StudentId.Trim().ToUpperInvariant() == normalizedIdentifier ||
                s.Email.Trim().ToUpperInvariant() == normalizedIdentifier);

            if (matched is null || !PasswordHasher.Verify(password, matched.PasswordHash, matched.PasswordSalt))
            {
                return new LoginResult(
                    Succeeded: false,
                    Student: null,
                    ErrorMessage: "Invalid Student ID / email or password.");
            }

            SetAuthenticatedStudent(matched);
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
                SetAuthenticatedStudent(existing);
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
}

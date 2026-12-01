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
/// Entity Framework Core implementation of <see cref="IStudentService"/> supporting
/// a single active student profile with validation and SQLite error safety.
/// </summary>
public sealed class StudentService : IStudentService
{
    private readonly IDbContextFactory<CampusMateDbContext> _contextFactory;
    private readonly IAuthService? _authService;

    public StudentService(
        IDbContextFactory<CampusMateDbContext> contextFactory,
        IAuthService? authService = null)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        _contextFactory = contextFactory;
        _authService = authService;
    }

    public async Task<Student?> GetActiveProfileAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            return await context.Students
                .AsNoTracking()
                .OrderBy(s => s.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "StudentService.GetActiveProfileAsync");
        }
    }

    public async Task<StudentIdentityProjection?> GetActiveIdentitySummaryAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            return await context.Students
                .AsNoTracking()
                .OrderBy(s => s.Id)
                .Select(s => new StudentIdentityProjection(
                    s.FullName,
                    s.StudentId,
                    s.Department,
                    s.Semester))
                .FirstOrDefaultAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "StudentService.GetActiveIdentitySummaryAsync");
        }
    }

    public async Task<Student> CreateProfileAsync(StudentInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = AcademicValidators.ValidateStudent(input);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var normalized = AcademicValidators.NormalizeStudent(input);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            // Prevent accidental creation of multiple active student profiles.
            var hasExistingProfile = await context.Students.AnyAsync(cancellationToken);
            if (hasExistingProfile)
            {
                throw new InputValidationException(
                    "An active student profile already exists. Edit or delete the existing profile first.");
            }

            await EnsureUniqueIdentityAsync(context, excludeId: null, normalized, cancellationToken);

            var now = DateTime.UtcNow;
            var student = new Student
            {
                FullName = normalized.FullName,
                StudentId = normalized.StudentId,
                Email = normalized.Email,
                Department = normalized.Department,
                University = normalized.University,
                Semester = normalized.Semester,
                CreatedAt = now,
                UpdatedAt = now
            };

            context.Students.Add(student);
            await context.SaveChangesAsync(cancellationToken);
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
            throw DatabaseErrorTranslator.Translate(ex, "StudentService.CreateProfileAsync");
        }
    }

    public async Task<Student> UpdateProfileAsync(int id, StudentInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = AcademicValidators.ValidateStudent(input);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var normalized = AcademicValidators.NormalizeStudent(input);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            var existing = await context.Students.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
            if (existing is null)
            {
                throw new InputValidationException(
                    "The student profile could not be found. It may have been deleted.");
            }

            await EnsureUniqueIdentityAsync(context, excludeId: id, normalized, cancellationToken);

            existing.FullName = normalized.FullName;
            existing.StudentId = normalized.StudentId;
            existing.Email = normalized.Email;
            existing.Department = normalized.Department;
            existing.University = normalized.University;
            existing.Semester = normalized.Semester;
            existing.UpdatedAt = DateTime.UtcNow;

            await context.SaveChangesAsync(cancellationToken);
            _authService?.SyncAuthenticatedStudent(existing);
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
            throw DatabaseErrorTranslator.Translate(ex, "StudentService.UpdateProfileAsync");
        }
    }

    public async Task<Student> UpdateAvatarAsync(int id, byte[]? avatarData, CancellationToken cancellationToken = default)
    {
        var normalizedBytes = avatarData is null
            ? null
            : AvatarImageCodec.NormalizeForStorage(avatarData);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            var existing = await context.Students.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
            if (existing is null)
            {
                throw new InputValidationException(
                    "The student profile could not be found. It may have been deleted.");
            }

            existing.AvatarData = normalizedBytes;
            existing.UpdatedAt = DateTime.UtcNow;

            await context.SaveChangesAsync(cancellationToken);
            _authService?.SyncAuthenticatedStudent(existing);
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
            throw DatabaseErrorTranslator.Translate(ex, "StudentService.UpdateAvatarAsync");
        }
    }

    public async Task<bool> DeleteProfileAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var existing = await context.Students.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
            if (existing is null)
            {
                return false;
            }

            context.Students.Remove(existing);
            await context.SaveChangesAsync(cancellationToken);
            if (_authService?.CurrentStudent?.Id == id)
            {
                _authService.Logout();
            }
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "StudentService.DeleteProfileAsync");
        }
    }

    internal static async Task EnsureUniqueIdentityAsync(
        CampusMateDbContext context,
        int? excludeId,
        StudentInput input,
        CancellationToken cancellationToken)
    {
        // Students.StudentId and Students.Email use COLLATE NOCASE unique indexes, so equality leverages indexes.
        var matching = await context.Students
            .AsNoTracking()
            .Where(s =>
                (!excludeId.HasValue || s.Id != excludeId.Value) &&
                (s.StudentId == input.StudentId || s.Email == input.Email))
            .Select(s => new { s.StudentId, s.Email })
            .ToListAsync(cancellationToken);

        var fieldErrors = new Dictionary<string, string>(StringComparer.Ordinal);

        if (matching.Any(s => string.Equals(s.StudentId, input.StudentId, StringComparison.OrdinalIgnoreCase)))
        {
            fieldErrors[nameof(Student.StudentId)] =
                $"A student profile with ID '{input.StudentId}' already exists.";
        }

        if (matching.Any(s => string.Equals(s.Email, input.Email, StringComparison.OrdinalIgnoreCase)))
        {
            fieldErrors[nameof(Student.Email)] =
                $"A student profile with email '{input.Email}' already exists.";
        }

        if (fieldErrors.Count > 0)
        {
            throw InputValidationException.FromErrors(fieldErrors);
        }
    }
}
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
/// Entity Framework Core SQLite implementation of <see cref="ISemesterService"/> managing
/// academic semesters, active term designation, archiving, and workspace term scoping.
/// </summary>
public sealed class SemesterService : ISemesterService
{
    private readonly IDbContextFactory<CampusMateDbContext> _contextFactory;
    private readonly IAppPreferencesService? _preferencesService;
    private int? _activeWorkspaceSemesterId;

    public SemesterService(
        IDbContextFactory<CampusMateDbContext> contextFactory,
        IAppPreferencesService? preferencesService = null)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        _contextFactory = contextFactory;
        _preferencesService = preferencesService;
    }

    public int? ActiveWorkspaceSemesterId => _activeWorkspaceSemesterId;

    public event Action<int?>? ActiveSemesterChanged;
    public event Action? SemestersChanged;

    public void SetWorkspaceSemesterFilter(int? semesterId)
    {
        var normalized = semesterId is > 0 ? semesterId : null;
        if (_activeWorkspaceSemesterId == normalized)
        {
            return;
        }

        _activeWorkspaceSemesterId = normalized;
        _preferencesService?.SaveActiveSemesterId(normalized);
        ActiveSemesterChanged?.Invoke(normalized);
    }

    public async Task<int?> InitializeWorkspaceSelectionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            // Auto-promote existing Student.Semester if no Semesters rows exist yet.
            if (!await context.Semesters.AnyAsync(cancellationToken))
            {
                var studentSemester = await context.Students
                    .AsNoTracking()
                    .OrderBy(s => s.Id)
                    .Select(s => s.Semester)
                    .FirstOrDefaultAsync(cancellationToken);

                if (!string.IsNullOrWhiteSpace(studentSemester))
                {
                    await EnsureInitialSemesterInternalAsync(context, studentSemester, cancellationToken);
                }
            }

            var savedId = _preferencesService?.LoadActiveSemesterId();
            if (savedId is > 0 &&
                await context.Semesters.AsNoTracking().AnyAsync(s => s.Id == savedId.Value, cancellationToken))
            {
                SetWorkspaceSemesterFilter(savedId.Value);
                return savedId.Value;
            }

            var currentId = await context.Semesters
                .AsNoTracking()
                .Where(s => s.IsCurrent && !s.IsArchived)
                .OrderByDescending(s => s.Id)
                .Select(s => (int?)s.Id)
                .FirstOrDefaultAsync(cancellationToken);

            SetWorkspaceSemesterFilter(currentId);
            return currentId;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "SemesterService.InitializeWorkspaceSelectionAsync");
        }
    }

    public async Task<IReadOnlyList<SemesterListItem>> GetSemestersAsync(
        bool includeArchived = true,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            IQueryable<Semester> query = context.Semesters.AsNoTracking();
            if (!includeArchived)
            {
                query = query.Where(s => !s.IsArchived);
            }

            var semesters = await query
                .OrderByDescending(s => s.IsCurrent)
                .ThenBy(s => s.IsArchived)
                .ThenByDescending(s => s.StartDate)
                .ThenByDescending(s => s.Id)
                .ToListAsync(cancellationToken);

            var courseCounts = await context.Courses
                .AsNoTracking()
                .Where(c => c.SemesterId != null)
                .GroupBy(c => c.SemesterId!.Value)
                .Select(g => new { SemesterId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.SemesterId, x => x.Count, cancellationToken);

            return semesters
                .Select(s => new SemesterListItem(s, courseCounts.GetValueOrDefault(s.Id, 0)))
                .ToList();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "SemesterService.GetSemestersAsync");
        }
    }

    public async Task<Semester?> GetSemesterByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            return await context.Semesters
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "SemesterService.GetSemesterByIdAsync");
        }
    }

    public Task<Semester?> GetCurrentSemesterAsync(CancellationToken cancellationToken = default) =>
        DatabaseErrorTranslator.ExecuteAsync("SemesterService.GetCurrentSemesterAsync", async () =>
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
            return await CampusMateCompiledQueries.FirstOrDefaultAsync(
                CampusMateCompiledQueries.CurrentSemesters(context),
                cancellationToken).ConfigureAwait(false);
        });

    public async Task<Semester> EnsureInitialSemesterAsync(
        string? semesterName,
        CancellationToken cancellationToken = default)
    {
        var effectiveName = string.IsNullOrWhiteSpace(semesterName) ? "Current Semester" : semesterName.Trim();
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            return await EnsureInitialSemesterInternalAsync(context, effectiveName, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "SemesterService.EnsureInitialSemesterAsync");
        }
    }

    public async Task<Semester> CreateSemesterAsync(SemesterInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = AcademicValidators.ValidateSemester(input);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var normalized = AcademicValidators.NormalizeSemester(input);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await context.Database.BeginTransactionAsync(cancellationToken);
            await EnsureUniqueSemesterNameAsync(context, excludeId: null, normalized.Name, cancellationToken);

            var hasAnySemester = await context.Semesters.AnyAsync(cancellationToken);
            var isCurrent = (normalized.IsCurrent || !hasAnySemester) && !normalized.IsArchived;
            var now = DateTime.UtcNow;

            if (isCurrent)
            {
                await ClearCurrentFlagsAsync(context, cancellationToken);
            }

            var entity = new Semester
            {
                Name = normalized.Name,
                StartDate = normalized.StartDate,
                EndDate = normalized.EndDate,
                IsCurrent = isCurrent,
                IsArchived = normalized.IsArchived,
                CreatedAt = now,
                UpdatedAt = now
            };

            context.Semesters.Add(entity);
            await context.SaveChangesAsync(cancellationToken);

            if (isCurrent)
            {
                await SyncStudentSemesterNameAsync(context, entity.Name, cancellationToken);
            }

            await tx.CommitAsync(cancellationToken);

            if (isCurrent)
            {
                SetWorkspaceSemesterFilter(entity.Id);
            }

            SemestersChanged?.Invoke();
            return entity;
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
            throw DatabaseErrorTranslator.Translate(ex, "SemesterService.CreateSemesterAsync");
        }
    }

    public async Task<Semester> UpdateSemesterAsync(int id, SemesterInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = AcademicValidators.ValidateSemester(input);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var normalized = AcademicValidators.NormalizeSemester(input);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await context.Database.BeginTransactionAsync(cancellationToken);
            var existing = await context.Semesters.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
            if (existing is null)
            {
                throw new InputValidationException("The selected semester could not be found.");
            }

            await EnsureUniqueSemesterNameAsync(context, excludeId: id, normalized.Name, cancellationToken);

            var isCurrent = normalized.IsCurrent && !normalized.IsArchived;
            if (isCurrent)
            {
                await ClearCurrentFlagsAsync(context, cancellationToken);
            }

            existing.Name = normalized.Name;
            existing.StartDate = normalized.StartDate;
            existing.EndDate = normalized.EndDate;
            existing.IsArchived = normalized.IsArchived;
            existing.IsCurrent = isCurrent;
            existing.UpdatedAt = DateTime.UtcNow;

            await context.SaveChangesAsync(cancellationToken);

            if (isCurrent)
            {
                await SyncStudentSemesterNameAsync(context, existing.Name, cancellationToken);
            }

            await tx.CommitAsync(cancellationToken);

            if (_activeWorkspaceSemesterId == existing.Id)
            {
                ActiveSemesterChanged?.Invoke(existing.Id);
            }

            SemestersChanged?.Invoke();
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
            throw DatabaseErrorTranslator.Translate(ex, "SemesterService.UpdateSemesterAsync");
        }
    }

    public async Task<Semester> SetCurrentSemesterAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await context.Database.BeginTransactionAsync(cancellationToken);
            var target = await context.Semesters.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
            if (target is null)
            {
                throw new InputValidationException("The selected semester could not be found.");
            }

            await ClearCurrentFlagsAsync(context, cancellationToken);
            target.IsCurrent = true;
            target.IsArchived = false;
            target.UpdatedAt = DateTime.UtcNow;
            await context.SaveChangesAsync(cancellationToken);

            await SyncStudentSemesterNameAsync(context, target.Name, cancellationToken);
            await tx.CommitAsync(cancellationToken);
            SetWorkspaceSemesterFilter(target.Id);
            SemestersChanged?.Invoke();
            return target;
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
            throw DatabaseErrorTranslator.Translate(ex, "SemesterService.SetCurrentSemesterAsync");
        }
    }

    public async Task<Semester> SetArchivedAsync(int id, bool isArchived, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var target = await context.Semesters.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
            if (target is null)
            {
                throw new InputValidationException("The selected semester could not be found.");
            }

            target.IsArchived = isArchived;
            if (isArchived)
            {
                target.IsCurrent = false;
            }

            target.UpdatedAt = DateTime.UtcNow;
            await context.SaveChangesAsync(cancellationToken);

            if (isArchived && _activeWorkspaceSemesterId == id)
            {
                var nextCurrent = await context.Semesters
                    .AsNoTracking()
                    .Where(s => s.IsCurrent && !s.IsArchived)
                    .Select(s => (int?)s.Id)
                    .FirstOrDefaultAsync(cancellationToken);
                SetWorkspaceSemesterFilter(nextCurrent);
            }
            else
            {
                ActiveSemesterChanged?.Invoke(_activeWorkspaceSemesterId);
            }

            SemestersChanged?.Invoke();
            return target;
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
            throw DatabaseErrorTranslator.Translate(ex, "SemesterService.SetArchivedAsync");
        }
    }

    public async Task<bool> DeleteSemesterAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var target = await context.Semesters.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
            if (target is null)
            {
                return false;
            }

            var linkedCourses = await context.Courses.CountAsync(c => c.SemesterId == id, cancellationToken);
            if (linkedCourses > 0)
            {
                throw new DatabaseOperationException(
                    DatabaseErrorKind.ForeignKeyConstraint,
                    $"Cannot delete '{target.Name}' because it contains {linkedCourses} course(s). Archive it instead to keep your transcript and CGPA intact.",
                    $"Delete restricted on Semester.Id={id} ({linkedCourses} course(s)).");
            }

            await SyncTombstoneHelper.RecordDeletionAsync(context, nameof(Semester), target.SyncId, cancellationToken);
            context.Semesters.Remove(target);
            await context.SaveChangesAsync(cancellationToken);

            if (_activeWorkspaceSemesterId == id)
            {
                var nextCurrent = await context.Semesters
                    .AsNoTracking()
                    .Where(s => s.IsCurrent && !s.IsArchived)
                    .Select(s => (int?)s.Id)
                    .FirstOrDefaultAsync(cancellationToken);
                SetWorkspaceSemesterFilter(nextCurrent);
            }

            SemestersChanged?.Invoke();
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (DatabaseOperationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "SemesterService.DeleteSemesterAsync");
        }
    }

    private static async Task<Semester> EnsureInitialSemesterInternalAsync(
        CampusMateDbContext context,
        string semesterName,
        CancellationToken cancellationToken)
    {
        var trimmed = semesterName.Trim();
        var existing = await context.Semesters
            .OrderByDescending(s => s.IsCurrent)
            .ThenBy(s => s.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var now = DateTime.UtcNow;
        var created = new Semester
        {
            Name = trimmed.Length > 60 ? trimmed[..60] : trimmed,
            IsCurrent = true,
            IsArchived = false,
            CreatedAt = now,
            UpdatedAt = now
        };

        context.Semesters.Add(created);
        await context.SaveChangesAsync(cancellationToken);

        await context.Courses
            .Where(c => c.SemesterId == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.SemesterId, created.Id), cancellationToken);

        return created;
    }

    private static async Task EnsureUniqueSemesterNameAsync(
        CampusMateDbContext context,
        int? excludeId,
        string name,
        CancellationToken cancellationToken)
    {
        var duplicateExists = await context.Semesters
            .AsNoTracking()
            .AnyAsync(
                s => (!excludeId.HasValue || s.Id != excludeId.Value) && s.Name == name,
                cancellationToken);

        if (duplicateExists)
        {
            throw new InputValidationException(
                $"Semester '{name}' already exists.",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [nameof(Semester.Name)] = $"Semester '{name}' already exists."
                });
        }
    }

    private static async Task ClearCurrentFlagsAsync(
        CampusMateDbContext context,
        CancellationToken cancellationToken)
    {
        var currentRows = await context.Semesters.Where(s => s.IsCurrent).ToListAsync(cancellationToken);
        foreach (var row in currentRows)
        {
            row.IsCurrent = false;
            row.UpdatedAt = DateTime.UtcNow;
        }
    }

    private static async Task SyncStudentSemesterNameAsync(
        CampusMateDbContext context,
        string semesterName,
        CancellationToken cancellationToken)
    {
        var student = await context.Students.OrderBy(s => s.Id).FirstOrDefaultAsync(cancellationToken);
        if (student is not null && !string.Equals(student.Semester, semesterName, StringComparison.Ordinal))
        {
            student.Semester = semesterName;
            student.UpdatedAt = DateTime.UtcNow;
            await context.SaveChangesAsync(cancellationToken);
        }
    }
}

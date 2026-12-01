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
/// Entity Framework Core implementation of <see cref="ICourseService"/> with server/LINQ queries,
/// case-insensitive course-code uniqueness, and referential-integrity protection.
/// </summary>
public sealed class CourseService : ICourseService
{
    private readonly IDbContextFactory<CampusMateDbContext> _contextFactory;

    public CourseService(IDbContextFactory<CampusMateDbContext> contextFactory)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        _contextFactory = contextFactory;
    }

    public async Task<IReadOnlyList<Course>> GetCoursesAsync(
        string? searchText = null,
        CourseCreditFilter creditFilter = CourseCreditFilter.All,
        CourseSortOption sortBy = CourseSortOption.CourseCode,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            IQueryable<Course> query = context.Courses.AsNoTracking();

            query = creditFilter switch
            {
                CourseCreditFilter.UpToTwo => query.Where(c => c.CreditHours <= 2.0),
                CourseCreditFilter.Three => query.Where(c => c.CreditHours > 2.0 && c.CreditHours <= 3.5),
                CourseCreditFilter.FourOrMore => query.Where(c => c.CreditHours > 3.5),
                _ => query
            };

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                var pattern = AcademicValidators.BuildContainsLikePattern(searchText);
                query = query.Where(c =>
                    EF.Functions.Like(c.CourseCode, pattern, AcademicValidators.LikeEscapeCharacter) ||
                    EF.Functions.Like(c.CourseName, pattern, AcademicValidators.LikeEscapeCharacter) ||
                    (c.InstructorName != null && EF.Functions.Like(c.InstructorName, pattern, AcademicValidators.LikeEscapeCharacter)) ||
                    (c.Description != null && EF.Functions.Like(c.Description, pattern, AcademicValidators.LikeEscapeCharacter)));
            }

            query = sortBy switch
            {
                CourseSortOption.CourseName => query.OrderBy(c => c.CourseName).ThenBy(c => c.CourseCode),
                CourseSortOption.CreditHours => query.OrderByDescending(c => c.CreditHours).ThenBy(c => c.CourseCode),
                CourseSortOption.RecentlyAdded => query.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id),
                _ => query.OrderBy(c => c.CourseCode).ThenBy(c => c.CourseName)
            };

            return await query.ToListAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "CourseService.GetCoursesAsync");
        }
    }

    public async Task<Course?> GetCourseByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            return await context.Courses
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "CourseService.GetCourseByIdAsync");
        }
    }

    public async Task<int> GetCourseCountAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            return await context.Courses.CountAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "CourseService.GetCourseCountAsync");
        }
    }

    public async Task<int> GetRestrictedRelatedRecordCountAsync(int courseId, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            var scheduleCount = await context.ClassSchedules.CountAsync(x => x.CourseId == courseId, cancellationToken);
            var attendanceCount = await context.Attendances.CountAsync(x => x.CourseId == courseId, cancellationToken);
            var assignmentCount = await context.Assignments.CountAsync(x => x.CourseId == courseId, cancellationToken);
            var examCount = await context.Exams.CountAsync(x => x.CourseId == courseId, cancellationToken);

            return scheduleCount + attendanceCount + assignmentCount + examCount;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "CourseService.GetRestrictedRelatedRecordCountAsync");
        }
    }

    public async Task<Course> CreateCourseAsync(CourseInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = AcademicValidators.ValidateCourse(input);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var normalized = AcademicValidators.NormalizeCourse(input);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            await EnsureUniqueCourseCodeAsync(context, excludeId: null, normalized.CourseCode, cancellationToken);

            var now = DateTime.UtcNow;
            var course = new Course
            {
                CourseCode = normalized.CourseCode,
                CourseName = normalized.CourseName,
                CreditHours = normalized.CreditHours,
                InstructorName = normalized.InstructorName,
                Description = normalized.Description,
                CreatedAt = now,
                UpdatedAt = now
            };

            context.Courses.Add(course);
            await context.SaveChangesAsync(cancellationToken);
            return course;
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
            throw DatabaseErrorTranslator.Translate(ex, "CourseService.CreateCourseAsync");
        }
    }

    public async Task<Course> UpdateCourseAsync(int id, CourseInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = AcademicValidators.ValidateCourse(input);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var normalized = AcademicValidators.NormalizeCourse(input);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            var existing = await context.Courses.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
            if (existing is null)
            {
                throw new InputValidationException("The selected course could not be found. It may have been deleted.");
            }

            await EnsureUniqueCourseCodeAsync(context, excludeId: id, normalized.CourseCode, cancellationToken);

            existing.CourseCode = normalized.CourseCode;
            existing.CourseName = normalized.CourseName;
            existing.CreditHours = normalized.CreditHours;
            existing.InstructorName = normalized.InstructorName;
            existing.Description = normalized.Description;
            existing.UpdatedAt = DateTime.UtcNow;

            await context.SaveChangesAsync(cancellationToken);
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
            throw DatabaseErrorTranslator.Translate(ex, "CourseService.UpdateCourseAsync");
        }
    }

    public async Task<bool> DeleteCourseAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            var existing = await context.Courses.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
            if (existing is null)
            {
                return false;
            }

            // Provide an explicit summary when linked academic records enforce DeleteBehavior.Restrict.
            var schedules = await context.ClassSchedules.CountAsync(x => x.CourseId == id, cancellationToken);
            var attendances = await context.Attendances.CountAsync(x => x.CourseId == id, cancellationToken);
            var assignments = await context.Assignments.CountAsync(x => x.CourseId == id, cancellationToken);
            var exams = await context.Exams.CountAsync(x => x.CourseId == id, cancellationToken);

            var restrictedTotal = schedules + attendances + assignments + exams;
            if (restrictedTotal > 0)
            {
                var breakdown = BuildRelatedRecordSummary(schedules, attendances, assignments, exams);
                throw new DatabaseOperationException(
                    DatabaseErrorKind.ForeignKeyConstraint,
                    $"Cannot delete '{existing.CourseCode}' because it has {breakdown} linked to it. Remove those related records first.",
                    $"Delete restricted on Course.Id={id} ({breakdown}).");
            }

            context.Courses.Remove(existing);
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "CourseService.DeleteCourseAsync");
        }
    }

    private static async Task EnsureUniqueCourseCodeAsync(
        CampusMateDbContext context,
        int? excludeId,
        string courseCode,
        CancellationToken cancellationToken)
    {
        // Courses.CourseCode uses COLLATE NOCASE unique index so direct equality matches case-insensitively in SQLite.
        var duplicateExists = await context.Courses
            .AsNoTracking()
            .AnyAsync(
                c => (!excludeId.HasValue || c.Id != excludeId.Value) && c.CourseCode == courseCode,
                cancellationToken);

        if (duplicateExists)
        {
            throw new InputValidationException(
                $"Course code '{courseCode}' already exists.",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [nameof(Course.CourseCode)] = $"Course code '{courseCode}' already exists."
                });
        }
    }

    private static string BuildRelatedRecordSummary(int schedules, int attendances, int assignments, int exams)
    {
        var parts = new List<string>(4);
        if (schedules > 0) parts.Add($"{schedules} class schedule(s)");
        if (attendances > 0) parts.Add($"{attendances} attendance record(s)");
        if (assignments > 0) parts.Add($"{assignments} assignment(s)");
        if (exams > 0) parts.Add($"{exams} exam(s)");
        return string.Join(", ", parts);
    }
}
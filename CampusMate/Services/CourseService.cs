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
/// semester scoping, weighted gradebook projections, NOCASE course-code uniqueness, and FK protection.
/// </summary>
public sealed class CourseService : ICourseService
{
    private readonly IDbContextFactory<CampusMateDbContext> _contextFactory;
    private readonly ISemesterService? _semesterService;
    private readonly IAppPreferencesService? _preferencesService;

    public CourseService(
        IDbContextFactory<CampusMateDbContext> contextFactory,
        ISemesterService? semesterService = null,
        IAppPreferencesService? preferencesService = null)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        _contextFactory = contextFactory;
        _semesterService = semesterService;
        _preferencesService = preferencesService;
    }

    public Task<IReadOnlyList<Course>> GetCoursesAsync(
        string? searchText = null,
        CourseCreditFilter creditFilter = CourseCreditFilter.All,
        CourseSortOption sortBy = CourseSortOption.CourseCode,
        CancellationToken cancellationToken = default) =>
        GetCoursesAsync(searchText, creditFilter, sortBy, semesterId: null, cancellationToken);

    public async Task<IReadOnlyList<Course>> GetCoursesAsync(
        string? searchText,
        CourseCreditFilter creditFilter,
        CourseSortOption sortBy,
        int? semesterId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            var effectiveSemesterId = semesterId switch
            {
                0 => (int?)null,
                > 0 => semesterId,
                _ => _semesterService?.ActiveWorkspaceSemesterId
            };

            IQueryable<Course> query = context.Courses
                .AsNoTracking()
                .Include(c => c.Semester);

            if (effectiveSemesterId.HasValue)
            {
                query = query.Where(c => c.SemesterId == effectiveSemesterId.Value);
            }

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

    public async Task<(IReadOnlyList<CourseListItem> Courses, GpaSummaryMetrics TermGpa, GpaSummaryMetrics CumulativeCgpa)> GetCourseGradebookAsync(
        string? searchText = null,
        CourseCreditFilter creditFilter = CourseCreditFilter.All,
        CourseSortOption sortBy = CourseSortOption.CourseCode,
        int? semesterId = null,
        GradeScalePreset? gradeScaleOverride = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var preset = gradeScaleOverride ?? _preferencesService?.LoadGradeScalePreset() ?? GradeScalePreset.Aiub40;
            var scale = AcademicGradesCalculator.GetScale(preset);

            var effectiveSemesterId = semesterId switch
            {
                0 => (int?)null,
                > 0 => semesterId,
                _ => _semesterService?.ActiveWorkspaceSemesterId
            };

            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            // Load lightweight Course rows across all semesters so Cumulative CGPA stays true across terms.
            var allCourses = await context.Courses
                .AsNoTracking()
                .Include(c => c.Semester)
                .ToListAsync(cancellationToken);

            var scoredAssignments = await context.Assignments
                .AsNoTracking()
                .Where(a => a.ObtainedMarks != null && a.MaxMarks != null && a.MaxMarks > 0)
                .Select(a => new
                {
                    a.CourseId,
                    a.Title,
                    ObtainedMarks = a.ObtainedMarks!.Value,
                    MaxMarks = a.MaxMarks!.Value,
                    a.WeightPercentage
                })
                .ToListAsync(cancellationToken);

            var scoredExams = await context.Exams
                .AsNoTracking()
                .Where(e => e.ObtainedMarks != null && e.MaxMarks != null && e.MaxMarks > 0)
                .Select(e => new
                {
                    e.CourseId,
                    e.Title,
                    ObtainedMarks = e.ObtainedMarks!.Value,
                    MaxMarks = e.MaxMarks!.Value,
                    e.WeightPercentage
                })
                .ToListAsync(cancellationToken);

            var samplesByCourse = new Dictionary<int, List<GradedAssessmentSample>>();
            foreach (var a in scoredAssignments)
            {
                if (!samplesByCourse.TryGetValue(a.CourseId, out var list))
                {
                    list = [];
                    samplesByCourse[a.CourseId] = list;
                }

                list.Add(new GradedAssessmentSample(a.Title, a.ObtainedMarks, a.MaxMarks, a.WeightPercentage));
            }

            foreach (var e in scoredExams)
            {
                if (!samplesByCourse.TryGetValue(e.CourseId, out var list))
                {
                    list = [];
                    samplesByCourse[e.CourseId] = list;
                }

                list.Add(new GradedAssessmentSample(e.Title, e.ObtainedMarks, e.MaxMarks, e.WeightPercentage));
            }

            var projectionsById = new Dictionary<int, CourseGradeProjection>(allCourses.Count);
            var cumulativePairs = new List<(Course Course, CourseGradeProjection Projection)>(allCourses.Count);
            var termPairs = new List<(Course Course, CourseGradeProjection Projection)>(allCourses.Count);

            foreach (var course in allCourses)
            {
                IReadOnlyList<GradedAssessmentSample> samples = samplesByCourse.TryGetValue(course.Id, out var found)
                    ? found
                    : Array.Empty<GradedAssessmentSample>();
                var projection = AcademicGradesCalculator.ComputeCourseGrade(course, samples, scale);
                projectionsById[course.Id] = projection;
                cumulativePairs.Add((course, projection));

                if (!effectiveSemesterId.HasValue || course.SemesterId == effectiveSemesterId.Value)
                {
                    termPairs.Add((course, projection));
                }
            }

            var cumulativeCgpa = AcademicGradesCalculator.CalculateGpaSummary(cumulativePairs, "CGPA");
            var termGpa = AcademicGradesCalculator.CalculateGpaSummary(termPairs, effectiveSemesterId.HasValue ? "Term GPA" : "GPA");

            // Filter and sort already-loaded courses in memory instead of opening a second DbContext.
            IEnumerable<Course> filtered = allCourses;
            if (effectiveSemesterId.HasValue)
            {
                filtered = filtered.Where(c => c.SemesterId == effectiveSemesterId.Value);
            }

            filtered = creditFilter switch
            {
                CourseCreditFilter.UpToTwo => filtered.Where(c => c.CreditHours <= 2.0),
                CourseCreditFilter.Three => filtered.Where(c => c.CreditHours > 2.0 && c.CreditHours <= 3.5),
                CourseCreditFilter.FourOrMore => filtered.Where(c => c.CreditHours > 3.5),
                _ => filtered
            };

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                var term = searchText.Trim();
                filtered = filtered.Where(c =>
                    c.CourseCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    c.CourseName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (c.InstructorName is not null && c.InstructorName.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    (c.Description is not null && c.Description.Contains(term, StringComparison.OrdinalIgnoreCase)));
            }

            filtered = sortBy switch
            {
                CourseSortOption.CourseName => filtered.OrderBy(c => c.CourseName, StringComparer.OrdinalIgnoreCase).ThenBy(c => c.CourseCode, StringComparer.OrdinalIgnoreCase),
                CourseSortOption.CreditHours => filtered.OrderByDescending(c => c.CreditHours).ThenBy(c => c.CourseCode, StringComparer.OrdinalIgnoreCase),
                CourseSortOption.RecentlyAdded => filtered.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id),
                _ => filtered.OrderBy(c => c.CourseCode, StringComparer.OrdinalIgnoreCase).ThenBy(c => c.CourseName, StringComparer.OrdinalIgnoreCase)
            };

            var items = filtered
                .Select(c => new CourseListItem(c, projectionsById.GetValueOrDefault(c.Id)))
                .ToList();

            return (items, termGpa, cumulativeCgpa);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "CourseService.GetCourseGradebookAsync");
        }
    }

    public async Task<Course?> GetCourseByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            return await context.Courses
                .AsNoTracking()
                .Include(c => c.Semester)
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
            IQueryable<Course> query = context.Courses;
            if (_semesterService?.ActiveWorkspaceSemesterId is { } activeSemId)
            {
                query = query.Where(c => c.SemesterId == activeSemId);
            }

            return await query.CountAsync(cancellationToken);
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
            var effectiveSemesterId = await ResolveCourseSemesterIdAsync(context, normalized.SemesterId, cancellationToken);
            await EnsureUniqueCourseCodeAsync(context, excludeId: null, effectiveSemesterId, normalized.CourseCode, cancellationToken);

            var now = DateTime.UtcNow;
            var course = new Course
            {
                SemesterId = effectiveSemesterId,
                CourseCode = normalized.CourseCode,
                CourseName = normalized.CourseName,
                CreditHours = normalized.CreditHours,
                InstructorName = normalized.InstructorName,
                Description = normalized.Description,
                TargetAttendancePercent = normalized.TargetAttendancePercent,
                FinalLetterGrade = normalized.FinalLetterGrade,
                FinalNumericScore = normalized.FinalNumericScore,
                ColorHex = normalized.ColorHex,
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

            var targetSemesterId = normalized.SemesterId ?? existing.SemesterId;
            if (targetSemesterId.HasValue)
            {
                var semesterExists = await context.Semesters.AnyAsync(s => s.Id == targetSemesterId.Value, cancellationToken);
                if (!semesterExists)
                {
                    targetSemesterId = null;
                }
            }

            await EnsureUniqueCourseCodeAsync(context, excludeId: id, targetSemesterId, normalized.CourseCode, cancellationToken);

            existing.SemesterId = targetSemesterId;
            existing.CourseCode = normalized.CourseCode;
            existing.CourseName = normalized.CourseName;
            existing.CreditHours = normalized.CreditHours;
            existing.InstructorName = normalized.InstructorName;
            existing.Description = normalized.Description;
            existing.TargetAttendancePercent = normalized.TargetAttendancePercent;
            existing.FinalLetterGrade = normalized.FinalLetterGrade;
            existing.FinalNumericScore = normalized.FinalNumericScore;
            existing.ColorHex = normalized.ColorHex;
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

            await SyncTombstoneHelper.RecordDeletionAsync(context, nameof(Course), existing.SyncId, cancellationToken);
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

    private async Task<int?> ResolveCourseSemesterIdAsync(
        CampusMateDbContext context,
        int? requestedSemesterId,
        CancellationToken cancellationToken)
    {
        if (requestedSemesterId is > 0 &&
            await context.Semesters.AsNoTracking().AnyAsync(s => s.Id == requestedSemesterId.Value, cancellationToken))
        {
            return requestedSemesterId.Value;
        }

        if (_semesterService?.ActiveWorkspaceSemesterId is { } workspaceSemesterId &&
            await context.Semesters.AsNoTracking().AnyAsync(s => s.Id == workspaceSemesterId, cancellationToken))
        {
            return workspaceSemesterId;
        }

        return await context.Semesters
            .AsNoTracking()
            .Where(s => s.IsCurrent && !s.IsArchived)
            .OrderByDescending(s => s.Id)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static async Task EnsureUniqueCourseCodeAsync(
        CampusMateDbContext context,
        int? excludeId,
        int? semesterId,
        string courseCode,
        CancellationToken cancellationToken)
    {
        // Courses.CourseCode uses COLLATE NOCASE so equality matches case-insensitively per semester cleanly.
        var duplicateExists = await context.Courses
            .AsNoTracking()
            .AnyAsync(
                c => (!excludeId.HasValue || c.Id != excludeId.Value) &&
                     c.SemesterId == semesterId &&
                     c.CourseCode == courseCode,
                cancellationToken);

        if (duplicateExists)
        {
            throw new InputValidationException(
                $"Course code '{courseCode}' already exists.",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [nameof(Course.CourseCode)] = $"Course code '{courseCode}' already exists in this semester."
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

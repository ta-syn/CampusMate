using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Manages local SQLite CRUD, search, filtering, sorting, and safe deletion for courses.
/// </summary>
public interface ICourseService
{
    Task<IReadOnlyList<Course>> GetCoursesAsync(
        string? searchText = null,
        CourseCreditFilter creditFilter = CourseCreditFilter.All,
        CourseSortOption sortBy = CourseSortOption.CourseCode,
        CancellationToken cancellationToken = default);

    Task<Course?> GetCourseByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<int> GetCourseCountAsync(CancellationToken cancellationToken = default);

    Task<int> GetRestrictedRelatedRecordCountAsync(int courseId, CancellationToken cancellationToken = default);

    Task<Course> CreateCourseAsync(CourseInput input, CancellationToken cancellationToken = default);

    Task<Course> UpdateCourseAsync(int id, CourseInput input, CancellationToken cancellationToken = default);

    Task<bool> DeleteCourseAsync(int id, CancellationToken cancellationToken = default);
}
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Manages academic semesters/terms, current-term designation, historical archiving,
/// and the active workspace term filter shared across Dashboard, Courses, Routine, and Gradebook.
/// </summary>
public interface ISemesterService
{
    int? ActiveWorkspaceSemesterId { get; }
    event Action<int?>? ActiveSemesterChanged;
    event Action? SemestersChanged;

    void SetWorkspaceSemesterFilter(int? semesterId);
    Task<int?> InitializeWorkspaceSelectionAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SemesterListItem>> GetSemestersAsync(bool includeArchived = true, CancellationToken cancellationToken = default);
    Task<Semester?> GetSemesterByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Semester?> GetCurrentSemesterAsync(CancellationToken cancellationToken = default);
    Task<Semester> EnsureInitialSemesterAsync(string? semesterName, CancellationToken cancellationToken = default);
    Task<Semester> CreateSemesterAsync(SemesterInput input, CancellationToken cancellationToken = default);
    Task<Semester> UpdateSemesterAsync(int id, SemesterInput input, CancellationToken cancellationToken = default);
    Task<Semester> SetCurrentSemesterAsync(int id, CancellationToken cancellationToken = default);
    Task<Semester> SetArchivedAsync(int id, bool isArchived, CancellationToken cancellationToken = default);
    Task<bool> DeleteSemesterAsync(int id, CancellationToken cancellationToken = default);
}

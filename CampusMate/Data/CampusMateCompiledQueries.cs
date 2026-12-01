using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusMate.Data;

/// <summary>
/// Precompiled EF Core queries for hot read paths (dashboard identity header,
/// auth startup resolution, and current semester lookup) avoiding repeated expression compilation.
/// </summary>
public static class CampusMateCompiledQueries
{
    public static readonly Func<CampusMateDbContext, IAsyncEnumerable<StudentIdentityProjection>> ActiveIdentitySummaries =
        EF.CompileAsyncQuery((CampusMateDbContext context) =>
            context.Students
                .AsNoTracking()
                .OrderBy(s => s.Id)
                .Select(s => new StudentIdentityProjection(
                    s.FullName,
                    s.StudentId,
                    s.Department,
                    s.Semester))
                .Take(1));

    public static readonly Func<CampusMateDbContext, IAsyncEnumerable<Student>> ActiveStudentProfiles =
        EF.CompileAsyncQuery((CampusMateDbContext context) =>
            context.Students
                .AsNoTracking()
                .OrderBy(s => s.Id)
                .Take(1));

    public static readonly Func<CampusMateDbContext, IAsyncEnumerable<Semester>> CurrentSemesters =
        EF.CompileAsyncQuery((CampusMateDbContext context) =>
            context.Semesters
                .AsNoTracking()
                .Where(s => s.IsCurrent)
                .OrderByDescending(s => s.Id)
                .Take(1));

    public static async Task<T?> FirstOrDefaultAsync<T>(
        IAsyncEnumerable<T> sequence,
        CancellationToken cancellationToken) where T : class
    {
        await foreach (var item in sequence.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            return item;
        }

        return null;
    }
}

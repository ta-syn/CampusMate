using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusMate.Data;

/// <summary>
/// Converts low-level SQLite, EF Core, and file-system exceptions into safe,
/// user-understandable <see cref="DatabaseOperationException"/> instances.
/// </summary>
public static class DatabaseErrorTranslator
{
    public static async Task<T> ExecuteAsync<T>(string operationContext, Func<Task<T>> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        try
        {
            return await action().ConfigureAwait(false);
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
            throw Translate(ex, operationContext);
        }
    }

    public static async Task ExecuteAsync(string operationContext, Func<Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        try
        {
            await action().ConfigureAwait(false);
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
            throw Translate(ex, operationContext);
        }
    }

    public static DatabaseOperationException Translate(Exception exception, string operationContext)
    {
        ArgumentNullException.ThrowIfNull(exception);

        Trace.TraceError($"[CampusMate DB Error] Context='{operationContext}' Type='{exception.GetType().Name}' Message='{exception.Message}'");

        if (exception is DatabaseOperationException existing)
        {
            return existing;
        }

        if (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return new DatabaseOperationException(
                DatabaseErrorKind.InvalidPath,
                "The configured database file path is invalid.",
                exception.Message,
                exception);
        }

        if (exception is UnauthorizedAccessException or DirectoryNotFoundException or IOException)
        {
            return new DatabaseOperationException(
                DatabaseErrorKind.FileUnavailable,
                "CampusMate could not access the local SQLite database file or folder.",
                exception.Message,
                exception);
        }

        var sqliteException = FindSqliteException(exception);
        if (sqliteException is not null)
        {
            return TranslateSqliteException(sqliteException, exception);
        }

        if (exception is DbUpdateException)
        {
            return new DatabaseOperationException(
                DatabaseErrorKind.ConstraintViolation,
                "The database rejected the change because a data rule or relationship constraint was violated.",
                exception.InnerException?.Message ?? exception.Message,
                exception);
        }

        return new DatabaseOperationException(
            DatabaseErrorKind.UnexpectedError,
            "An unexpected database error occurred while completing the operation.",
            exception.Message,
            exception);
    }

    private static SqliteException? FindSqliteException(Exception exception)
    {
        var current = exception;
        while (current is not null)
        {
            if (current is SqliteException sqliteEx)
            {
                return sqliteEx;
            }

            current = current.InnerException;
        }

        return null;
    }

    private static DatabaseOperationException TranslateSqliteException(
        SqliteException sqliteEx,
        Exception rootException)
    {
        // SQLite primary/extended codes:
        // 5=BUSY, 6=LOCKED, 14=CANTOPEN, 19=CONSTRAINT (2067=UNIQUE, 1555=PRIMARYKEY, 787=FOREIGNKEY, 275=CHECK)
        if (sqliteEx.SqliteErrorCode is 5 or 6)
        {
            return new DatabaseOperationException(
                DatabaseErrorKind.DatabaseLocked,
                "The database is currently busy or locked by another operation. Please try again in a moment.",
                sqliteEx.Message,
                rootException);
        }

        if (sqliteEx.SqliteErrorCode == 14)
        {
            return new DatabaseOperationException(
                DatabaseErrorKind.FileUnavailable,
                "The local SQLite database file could not be opened.",
                sqliteEx.Message,
                rootException);
        }

        if (sqliteEx.SqliteErrorCode == 19)
        {
            var msg = sqliteEx.Message;

            if (sqliteEx.SqliteExtendedErrorCode is 2067 or 1555 ||
                msg.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase) ||
                msg.Contains("PRIMARY KEY", StringComparison.OrdinalIgnoreCase))
            {
                return new DatabaseOperationException(
                    DatabaseErrorKind.DuplicateRecord,
                    "A record with the same unique value already exists in the database.",
                    msg,
                    rootException);
            }

            if (sqliteEx.SqliteExtendedErrorCode == 787 ||
                msg.Contains("FOREIGN KEY", StringComparison.OrdinalIgnoreCase))
            {
                return new DatabaseOperationException(
                    DatabaseErrorKind.ForeignKeyConstraint,
                    "This operation conflicts with a related record (for example, deleting a course that still has academic entries, or referencing a missing course).",
                    msg,
                    rootException);
            }

            return new DatabaseOperationException(
                DatabaseErrorKind.ConstraintViolation,
                "A required value or database validation constraint was not satisfied.",
                msg,
                rootException);
        }

        return new DatabaseOperationException(
            DatabaseErrorKind.UnexpectedError,
            "A SQLite database error occurred while executing the request.",
            sqliteEx.Message,
            rootException);
    }
}

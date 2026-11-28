using System;

namespace CampusMate.Data;

/// <summary>
/// Categorizes common SQLite and Entity Framework Core failure scenarios.
/// </summary>
public enum DatabaseErrorKind
{
    FileUnavailable,
    InvalidPath,
    DatabaseLocked,
    MigrationFailed,
    DuplicateRecord,
    ForeignKeyConstraint,
    ConstraintViolation,
    UnexpectedError
}

/// <summary>
/// Application-safe database exception separating user-friendly messages from internal technical details.
/// </summary>
public sealed class DatabaseOperationException : Exception
{
    public DatabaseOperationException(
        DatabaseErrorKind errorKind,
        string userMessage,
        string technicalDetails,
        Exception? innerException = null)
        : base(userMessage, innerException)
    {
        ErrorKind = errorKind;
        UserMessage = userMessage;
        TechnicalDetails = technicalDetails;
    }

    public DatabaseErrorKind ErrorKind { get; }
    public string UserMessage { get; }
    public string TechnicalDetails { get; }
}

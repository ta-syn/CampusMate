using System;
using System.Collections.Generic;
using System.Linq;

namespace CampusMate.Data;

/// <summary>
/// Exception raised when domain or form input validation rules fail before or during persistence,
/// carrying per-field messages for inline UI feedback.
/// </summary>
public sealed class InputValidationException : Exception
{
    public InputValidationException(
        string userMessage,
        IReadOnlyDictionary<string, string>? fieldErrors = null)
        : base(userMessage)
    {
        UserMessage = userMessage;
        FieldErrors = fieldErrors ?? new Dictionary<string, string>(StringComparer.Ordinal);
    }

    public string UserMessage { get; }

    public IReadOnlyDictionary<string, string> FieldErrors { get; }

    public string? GetFieldError(string fieldName) =>
        FieldErrors.TryGetValue(fieldName, out var message) ? message : null;

    public static InputValidationException FromErrors(IReadOnlyDictionary<string, string> errors)
    {
        var firstMessage = errors.Values.FirstOrDefault()
            ?? "Please review the highlighted form fields before saving.";
        return new InputValidationException(firstMessage, errors);
    }
}

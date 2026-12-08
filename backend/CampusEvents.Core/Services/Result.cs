namespace CampusEvents.Core.Services;

/// <summary>What kind of failure a service returned. The controller turns it into an HTTP status.</summary>
public enum ErrorKind { None, Validation, NotFound, Forbidden, Conflict }

/// <summary>
/// The answer of a service: succeeded or not, a message for the page, and - when a field
/// is wrong - one message per field name (e.g. "Capacity").
/// </summary>
public class ServiceResult
{
    public bool Success => Kind == ErrorKind.None;
    public ErrorKind Kind { get; init; }
    public string? Message { get; init; }
    public Dictionary<string, string> FieldErrors { get; init; } = new();

    public static ServiceResult Ok(string? message = null) => new() { Kind = ErrorKind.None, Message = message };
    public static ServiceResult Fail(ErrorKind kind, string message) => new() { Kind = kind, Message = message };

    public static ServiceResult Invalid(Dictionary<string, string> fieldErrors) => new()
    {
        Kind = ErrorKind.Validation,
        Message = "Please fix the highlighted fields.",
        FieldErrors = fieldErrors
    };
}

/// <summary>The same, when the service also has a value to give back (the saved event, the user...).</summary>
public class ServiceResult<T> : ServiceResult
{
    public T? Value { get; init; }

    public static ServiceResult<T> Ok(T value, string? message = null) => new() { Kind = ErrorKind.None, Value = value, Message = message };
    public new static ServiceResult<T> Fail(ErrorKind kind, string message) => new() { Kind = kind, Message = message };

    public new static ServiceResult<T> Invalid(Dictionary<string, string> fieldErrors) => new()
    {
        Kind = ErrorKind.Validation,
        Message = "Please fix the highlighted fields.",
        FieldErrors = fieldErrors
    };
}

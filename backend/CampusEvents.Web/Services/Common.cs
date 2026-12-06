namespace CampusEvents.Web.Services;

public interface IClock { DateTime Now { get; } }
public class SystemClock : IClock { public DateTime Now => DateTime.Now; }

public enum ErrorKind { None, Validation, NotFound, Forbidden, Conflict }

public class ServiceResult
{
    public bool Success => Kind == ErrorKind.None;
    public ErrorKind Kind { get; init; }
    public string? Message { get; init; }
    public Dictionary<string, string> FieldErrors { get; init; } = new();
    public static ServiceResult Ok(string? msg = null) => new() { Kind = ErrorKind.None, Message = msg };
    public static ServiceResult Fail(ErrorKind kind, string msg) => new() { Kind = kind, Message = msg };
    public static ServiceResult Invalid(Dictionary<string, string> errors) =>
        new() { Kind = ErrorKind.Validation, Message = "Please fix the highlighted fields.", FieldErrors = errors };
}

public class ServiceResult<T> : ServiceResult
{
    public T? Value { get; init; }
    public static ServiceResult<T> Ok(T value, string? msg = null) => new() { Kind = ErrorKind.None, Value = value, Message = msg };
    public new static ServiceResult<T> Fail(ErrorKind kind, string msg) => new() { Kind = kind, Message = msg };
    public new static ServiceResult<T> Invalid(Dictionary<string, string> errors) =>
        new() { Kind = ErrorKind.Validation, Message = "Please fix the highlighted fields.", FieldErrors = errors };
}

/// <summary>The person performing an action. Services never touch HttpContext.</summary>
public record Actor(int UserId, string Role)
{
    public bool IsAdmin => Role == Models.RoleNames.Admin;
}

namespace CampusEvents.Core.Models;

/// <summary>
/// The error body every controller sends: { error, fieldErrors }. The pages show
/// "error" in the red alert box and each fieldErrors entry under its input.
/// </summary>
public record ApiError(string Error, Dictionary<string, string>? FieldErrors = null);

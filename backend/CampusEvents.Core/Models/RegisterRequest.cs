namespace CampusEvents.Core.Models;

/// <summary>Body of POST /api/auth/register. AccountType is "Student" or "Organizer".</summary>
public class RegisterRequest
{
    public string? FullName { get; set; }
    public string? Email { get; set; }
    public string? Password { get; set; }
    public string? AccountType { get; set; }
}

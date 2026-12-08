namespace CampusEvents.Core.Models;

/// <summary>Body of POST /api/auth/login.</summary>
public class LoginRequest
{
    public string? Email { get; set; }
    public string? Password { get; set; }
}

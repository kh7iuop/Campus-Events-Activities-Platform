using System.ComponentModel.DataAnnotations;

namespace CampusEvents.Core.Models;

public class User
{
    public int Id { get; set; }

    [MaxLength(100)]
    public string FullName { get; set; } = "";

    [MaxLength(200)]
    public string Email { get; set; } = "";

    [MaxLength(500)]
    public string PasswordHash { get; set; } = "";

    public int RoleId { get; set; }
    public Role? Role { get; set; }

    /// <summary>An admin can switch an account off; a switched-off account cannot log in.</summary>
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public List<Event> OrganizedEvents { get; set; } = new();
    public List<EventRegistration> Registrations { get; set; } = new();
}

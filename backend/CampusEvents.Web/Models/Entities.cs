using System.ComponentModel.DataAnnotations;

namespace CampusEvents.Web.Models;

public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Organizer = "Organizer";
    public const string Student = "Student";
}

public enum EventStatus { Draft = 0, Published = 1, Cancelled = 2 }
public enum RegistrationStatus { Registered = 0, Cancelled = 1 }

public class Role
{
    public int Id { get; set; }
    [MaxLength(30)] public string Name { get; set; } = "";
    public List<User> Users { get; set; } = new();
}

public class User
{
    public int Id { get; set; }
    [MaxLength(100)] public string FullName { get; set; } = "";
    [MaxLength(200)] public string Email { get; set; } = "";
    [MaxLength(500)] public string PasswordHash { get; set; } = "";
    public int RoleId { get; set; }
    public Role? Role { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public List<Event> OrganizedEvents { get; set; } = new();
    public List<EventRegistration> Registrations { get; set; } = new();
}

public class Category
{
    public int Id { get; set; }
    [MaxLength(60)] public string Name { get; set; } = "";
    public List<Event> Events { get; set; } = new();
}

public class Event
{
    public int Id { get; set; }
    [MaxLength(150)] public string Title { get; set; } = "";
    [MaxLength(4000)] public string Description { get; set; } = "";
    [MaxLength(200)] public string Venue { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int Capacity { get; set; }
    public EventStatus Status { get; set; } = EventStatus.Draft;
    public int CategoryId { get; set; }
    public Category? Category { get; set; }
    public int OrganizerId { get; set; }
    public User? Organizer { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<EventRegistration> Registrations { get; set; } = new();

    public int ActiveRegistrations => Registrations.Count(r => r.Status == RegistrationStatus.Registered);
    public int RemainingSeats => Math.Max(0, Capacity - ActiveRegistrations);
}

public class EventRegistration
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public Event? Event { get; set; }
    public int StudentId { get; set; }
    public User? Student { get; set; }
    public RegistrationStatus Status { get; set; } = RegistrationStatus.Registered;
    public DateTime RegisteredAt { get; set; }
    public DateTime? CancelledAt { get; set; }
}

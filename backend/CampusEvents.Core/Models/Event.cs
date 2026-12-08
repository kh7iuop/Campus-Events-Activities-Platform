using System.ComponentModel.DataAnnotations;

namespace CampusEvents.Core.Models;

public class Event
{
    public int Id { get; set; }

    [MaxLength(150)]
    public string Title { get; set; } = "";

    [MaxLength(4000)]
    public string Description { get; set; } = "";

    [MaxLength(200)]
    public string Venue { get; set; } = "";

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

    /// <summary>Seats taken. Cancelled registrations do not count.</summary>
    public int ActiveRegistrations => Registrations.Count(r => r.Status == RegistrationStatus.Registered);

    /// <summary>Seats left. Never below zero.</summary>
    public int RemainingSeats => Math.Max(0, Capacity - ActiveRegistrations);
}

namespace CampusEvents.Core.Models;

/// <summary>One row per student and event. Cancelling keeps the row and changes its status.</summary>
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

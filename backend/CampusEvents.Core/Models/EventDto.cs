using CampusEvents.Core.Services;

namespace CampusEvents.Core.Models;

/// <summary>One event as the pages receive it (camelCase in JSON).</summary>
public record EventDto(
    int Id,
    string Title,
    string Description,
    string Venue,
    DateTime StartDate,
    DateTime EndDate,
    int CategoryId,
    string Category,
    int Capacity,
    int ActiveRegistrations,
    int RemainingSeats,
    string Status,
    string CoverImage,
    string? Organizer);

public static class EventMapping
{
    public static EventDto ToDto(this Event e) => new(
        e.Id,
        e.Title,
        e.Description,
        e.Venue,
        e.StartDate,
        e.EndDate,
        e.CategoryId,
        e.Category?.Name ?? "",
        e.Capacity,
        e.ActiveRegistrations,
        e.RemainingSeats,
        e.Status.ToString(),
        CoverImages.For(e),
        e.Organizer?.FullName);
}

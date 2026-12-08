namespace CampusEvents.Core.Models;

/// <summary>Body of POST /api/manage/events and PUT /api/manage/events/{id}.</summary>
public class EventRequest
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Venue { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int Capacity { get; set; }
    public int CategoryId { get; set; }
}

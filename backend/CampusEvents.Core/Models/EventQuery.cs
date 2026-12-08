namespace CampusEvents.Core.Models;

/// <summary>The filters on the Events page, read from the query string.</summary>
public class EventQuery
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public bool AvailableOnly { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 9;
}

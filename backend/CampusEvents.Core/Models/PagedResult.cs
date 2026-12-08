namespace CampusEvents.Core.Models;

/// <summary>A page of results plus the numbers the pager needs.</summary>
public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling(Total / (double)Math.Max(1, PageSize));
}

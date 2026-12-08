namespace CampusEvents.Core.Models;

/// <summary>Body of PUT /api/admin/users/{id}/active.</summary>
public class ActiveRequest
{
    public bool Active { get; set; }
}

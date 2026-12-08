using System.ComponentModel.DataAnnotations;

namespace CampusEvents.Core.Models;

public class Category
{
    public int Id { get; set; }

    [MaxLength(60)]
    public string Name { get; set; } = "";

    public List<Event> Events { get; set; } = new();
}

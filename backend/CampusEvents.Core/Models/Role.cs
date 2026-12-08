using System.ComponentModel.DataAnnotations;

namespace CampusEvents.Core.Models;

public class Role
{
    public int Id { get; set; }

    [MaxLength(30)]
    public string Name { get; set; } = "";

    public List<User> Users { get; set; } = new();
}

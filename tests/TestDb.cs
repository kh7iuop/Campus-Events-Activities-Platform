using CampusEvents.Data;
using CampusEvents.Core.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Tests;

/// <summary>
/// A small real database for one test, in memory, so the tests do not need SQL Server.
/// The schema is the same one the application uses (unique indexes, check constraints).
/// </summary>
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection;

    public AppDbContext Db { get; }

    public TestDb()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        Db = new AppDbContext(options);
        Db.Database.EnsureCreated();

        Db.Roles.AddRange(
            new Role { Name = RoleNames.Admin },
            new Role { Name = RoleNames.Organizer },
            new Role { Name = RoleNames.Student });
        Db.Categories.Add(new Category { Name = "Workshop" });
        Db.SaveChanges();
    }

    public int RoleId(string roleName) => Db.Roles.Single(r => r.Name == roleName).Id;

    public User AddUser(string fullName, string email, string roleName)
    {
        var user = new User
        {
            FullName = fullName,
            Email = email,
            PasswordHash = "not-used-in-these-tests",
            RoleId = RoleId(roleName),
            IsActive = true,
            CreatedAt = DateTime.Now
        };
        Db.Users.Add(user);
        Db.SaveChanges();
        return user;
    }

    public Event AddEvent(int capacity = 10, EventStatus status = EventStatus.Published,
        DateTime? start = null, DateTime? end = null, int organizerId = 1)
    {
        var startDate = start ?? DateTime.Now.AddDays(7);
        var ev = new Event
        {
            Title = "ASP.NET Core workshop",
            Description = "Learn MVC",
            Venue = "Lab 3",
            StartDate = startDate,
            EndDate = end ?? startDate.AddHours(2),
            Capacity = capacity,
            Status = status,
            CategoryId = Db.Categories.First().Id,
            OrganizerId = organizerId,
            CreatedAt = DateTime.Now
        };
        Db.Events.Add(ev);
        Db.SaveChanges();
        return ev;
    }

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}

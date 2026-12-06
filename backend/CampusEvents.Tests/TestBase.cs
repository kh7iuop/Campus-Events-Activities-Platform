using CampusEvents.Web.Data;
using CampusEvents.Web.Models;
using CampusEvents.Web.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Tests;

public class FakeClock : IClock { public DateTime Now { get; set; } = new(2026, 12, 1, 12, 0, 0); }

/// <summary>Each test gets a fresh in-memory SQLite database with the real schema, constraints and unique indexes.</summary>
public abstract class TestBase : IDisposable
{
    protected readonly SqliteConnection Conn;
    protected readonly AppDbContext Db;
    protected readonly FakeClock Clock = new();
    protected User Admin = null!, Org1 = null!, Org2 = null!, Stu1 = null!, Stu2 = null!, Stu3 = null!;
    protected Category Cat = null!;

    protected TestBase()
    {
        Conn = new SqliteConnection("DataSource=:memory:");
        Conn.Open();
        Db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(Conn).Options);
        Db.Database.EnsureCreated();
        foreach (var n in new[] { RoleNames.Admin, RoleNames.Organizer, RoleNames.Student }) Db.Roles.Add(new Role { Name = n });
        Cat = new Category { Name = "Workshop" }; Db.Categories.Add(Cat);
        Db.SaveChanges();
        int R(string n) => Db.Roles.First(r => r.Name == n).Id;
        User U(string name, string role) { var u = new User { FullName = name, Email = name.ToLower().Replace(" ", "") + "@t.test", PasswordHash = "x", RoleId = R(role), CreatedAt = Clock.Now }; Db.Users.Add(u); return u; }
        Admin = U("Admin A", RoleNames.Admin); Org1 = U("Org One", RoleNames.Organizer); Org2 = U("Org Two", RoleNames.Organizer);
        Stu1 = U("Stu One", RoleNames.Student); Stu2 = U("Stu Two", RoleNames.Student); Stu3 = U("Stu Three", RoleNames.Student);
        Db.SaveChanges();
    }

    protected static Actor As(User u, string role) => new(u.Id, role);
    protected Actor AsAdmin => As(Admin, RoleNames.Admin);
    protected Actor AsOrg1 => As(Org1, RoleNames.Organizer);
    protected Actor AsOrg2 => As(Org2, RoleNames.Organizer);
    protected Actor AsStu1 => As(Stu1, RoleNames.Student);
    protected Actor AsStu2 => As(Stu2, RoleNames.Student);
    protected Actor AsStu3 => As(Stu3, RoleNames.Student);

    protected Event NewEvent(EventStatus status = EventStatus.Published, int capacity = 2, int startDays = 3, User? owner = null)
    {
        var e = new Event { Title = "Test Event", Description = "d", Venue = "Hall", StartDate = Clock.Now.AddDays(startDays), EndDate = Clock.Now.AddDays(startDays).AddHours(2), Capacity = capacity, CategoryId = Cat.Id, OrganizerId = (owner ?? Org1).Id, Status = status, CreatedAt = Clock.Now };
        Db.Events.Add(e); Db.SaveChanges(); return e;
    }

    protected EventInput ValidInput() => new() { Title = "New", Description = "Desc", Venue = "Room 1", StartDate = Clock.Now.AddDays(5), EndDate = Clock.Now.AddDays(5).AddHours(2), Capacity = 10, CategoryId = Cat.Id };

    public void Dispose() { Db.Dispose(); Conn.Dispose(); }
}

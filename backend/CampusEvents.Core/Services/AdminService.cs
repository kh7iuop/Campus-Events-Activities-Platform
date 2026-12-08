using CampusEvents.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Core.Services;

/// <summary>The numbers on the admin dashboard.</summary>
public class DashboardStats
{
    public int TotalUsers { get; set; }
    public int Students { get; set; }
    public int Organizers { get; set; }
    public int Admins { get; set; }
    public int TotalEvents { get; set; }
    public int DraftEvents { get; set; }
    public int PublishedEvents { get; set; }
    public int CancelledEvents { get; set; }
    public int UpcomingEvents { get; set; }
    public int ActiveRegistrations { get; set; }
    public List<(string Title, int Count)> TopEvents { get; set; } = new();
    public List<(string Category, int Count)> EventsByCategory { get; set; } = new();
}

/// <summary>Admin only: the dashboard, the user list, and adding a category.</summary>
public class AdminService
{
    private readonly DbContext _db;

    public AdminService(DbContext db) => _db = db;

    // The tables this service uses, under short names, so the queries below stay readable.
    private DbSet<Event> Events => _db.Set<Event>();
    private DbSet<EventRegistration> EventRegistrations => _db.Set<EventRegistration>();
    private DbSet<User> Users => _db.Set<User>();
    private DbSet<Role> Roles => _db.Set<Role>();
    private DbSet<Category> Categories => _db.Set<Category>();

    public async Task<ServiceResult<DashboardStats>> GetDashboardAsync(Actor actor)
    {
        if (!actor.IsAdmin) return ServiceResult<DashboardStats>.Fail(ErrorKind.Forbidden, "Admins only.");

        var now = DateTime.Now;
        var stats = new DashboardStats
        {
            TotalUsers = await Users.CountAsync(),
            Students = await Users.CountAsync(u => u.Role!.Name == RoleNames.Student),
            Organizers = await Users.CountAsync(u => u.Role!.Name == RoleNames.Organizer),
            Admins = await Users.CountAsync(u => u.Role!.Name == RoleNames.Admin),
            TotalEvents = await Events.CountAsync(),
            DraftEvents = await Events.CountAsync(e => e.Status == EventStatus.Draft),
            PublishedEvents = await Events.CountAsync(e => e.Status == EventStatus.Published),
            CancelledEvents = await Events.CountAsync(e => e.Status == EventStatus.Cancelled),
            UpcomingEvents = await Events.CountAsync(e => e.Status == EventStatus.Published && e.EndDate >= now),
            ActiveRegistrations = await EventRegistrations.CountAsync(r => r.Status == RegistrationStatus.Registered)
        };

        stats.TopEvents = (await Events
                .Select(e => new { e.Title, Count = e.Registrations.Count(r => r.Status == RegistrationStatus.Registered) })
                .OrderByDescending(x => x.Count)
                .Take(5)
                .ToListAsync())
            .Select(x => (x.Title, x.Count)).ToList();

        stats.EventsByCategory = (await Categories
                .Select(c => new { c.Name, Count = c.Events.Count })
                .OrderByDescending(x => x.Count)
                .ToListAsync())
            .Select(x => (x.Name, x.Count)).ToList();

        return ServiceResult<DashboardStats>.Ok(stats);
    }

    public async Task<ServiceResult<List<User>>> ListUsersAsync(Actor actor)
    {
        if (!actor.IsAdmin) return ServiceResult<List<User>>.Fail(ErrorKind.Forbidden, "Admins only.");

        var users = await Users.AsNoTracking()
            .Include(u => u.Role)
            .OrderBy(u => u.FullName)
            .ToListAsync();

        return ServiceResult<List<User>>.Ok(users);
    }

    public async Task<ServiceResult> SetUserActiveAsync(Actor actor, int userId, bool active)
    {
        if (!actor.IsAdmin) return ServiceResult.Fail(ErrorKind.Forbidden, "Admins only.");
        if (actor.UserId == userId) return ServiceResult.Fail(ErrorKind.Conflict, "You cannot deactivate your own account.");

        var user = await Users.FindAsync(userId);
        if (user == null) return ServiceResult.Fail(ErrorKind.NotFound, "User not found.");

        user.IsActive = active;
        await _db.SaveChangesAsync();

        return ServiceResult.Ok(active ? "User activated." : "User deactivated.");
    }

    public async Task<ServiceResult> ChangeUserRoleAsync(Actor actor, int userId, string roleName)
    {
        if (!actor.IsAdmin) return ServiceResult.Fail(ErrorKind.Forbidden, "Admins only.");
        if (actor.UserId == userId) return ServiceResult.Fail(ErrorKind.Conflict, "You cannot change your own role.");

        var role = await Roles.FirstOrDefaultAsync(r => r.Name == roleName);
        if (role == null) return ServiceResult.Fail(ErrorKind.Validation, "Unknown role.");

        var user = await Users.FindAsync(userId);
        if (user == null) return ServiceResult.Fail(ErrorKind.NotFound, "User not found.");

        user.RoleId = role.Id;
        await _db.SaveChangesAsync();

        return ServiceResult.Ok($"Role changed to {roleName}.");
    }

    public async Task<ServiceResult<Category>> AddCategoryAsync(Actor actor, string name)
    {
        if (!actor.IsAdmin) return ServiceResult<Category>.Fail(ErrorKind.Forbidden, "Admins only.");

        name = (name ?? "").Trim();
        if (name.Length < 2 || name.Length > 60)
            return ServiceResult<Category>.Fail(ErrorKind.Validation, "Category name must be 2 to 60 characters.");
        if (await Categories.AnyAsync(c => c.Name == name))
            return ServiceResult<Category>.Fail(ErrorKind.Conflict, "Category already exists.");

        var category = new Category { Name = name };
        Categories.Add(category);
        await _db.SaveChangesAsync();

        return ServiceResult<Category>.Ok(category, "Category added.");
    }
}

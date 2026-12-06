using CampusEvents.Web.Data;
using CampusEvents.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Web.Services;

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

public interface IAdminService
{
    Task<ServiceResult<DashboardStats>> GetDashboardAsync(Actor actor);
    Task<ServiceResult<List<User>>> ListUsersAsync(Actor actor);
    Task<ServiceResult> SetUserActiveAsync(Actor actor, int userId, bool active);
    Task<ServiceResult> ChangeUserRoleAsync(Actor actor, int userId, string roleName);
    Task<ServiceResult<Category>> AddCategoryAsync(Actor actor, string name);
}

public class AdminService : IAdminService
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;
    public AdminService(AppDbContext db, IClock clock) { _db = db; _clock = clock; }

    public async Task<ServiceResult<DashboardStats>> GetDashboardAsync(Actor actor)
    {
        if (!actor.IsAdmin) return ServiceResult<DashboardStats>.Fail(ErrorKind.Forbidden, "Admins only.");
        var now = _clock.Now;
        var s = new DashboardStats
        {
            TotalUsers = await _db.Users.CountAsync(),
            Students = await _db.Users.CountAsync(u => u.Role!.Name == RoleNames.Student),
            Organizers = await _db.Users.CountAsync(u => u.Role!.Name == RoleNames.Organizer),
            Admins = await _db.Users.CountAsync(u => u.Role!.Name == RoleNames.Admin),
            TotalEvents = await _db.Events.CountAsync(),
            DraftEvents = await _db.Events.CountAsync(e => e.Status == EventStatus.Draft),
            PublishedEvents = await _db.Events.CountAsync(e => e.Status == EventStatus.Published),
            CancelledEvents = await _db.Events.CountAsync(e => e.Status == EventStatus.Cancelled),
            UpcomingEvents = await _db.Events.CountAsync(e => e.Status == EventStatus.Published && e.EndDate >= now),
            ActiveRegistrations = await _db.EventRegistrations.CountAsync(r => r.Status == RegistrationStatus.Registered),
        };
        s.TopEvents = (await _db.Events.Select(e => new { e.Title, C = e.Registrations.Count(r => r.Status == RegistrationStatus.Registered) })
            .OrderByDescending(x => x.C).Take(5).ToListAsync()).Select(x => (x.Title, x.C)).ToList();
        s.EventsByCategory = (await _db.Categories.Select(c => new { c.Name, C = c.Events.Count })
            .OrderByDescending(x => x.C).ToListAsync()).Select(x => (x.Name, x.C)).ToList();
        return ServiceResult<DashboardStats>.Ok(s);
    }

    public async Task<ServiceResult<List<User>>> ListUsersAsync(Actor actor)
    {
        if (!actor.IsAdmin) return ServiceResult<List<User>>.Fail(ErrorKind.Forbidden, "Admins only.");
        return ServiceResult<List<User>>.Ok(await _db.Users.AsNoTracking().Include(u => u.Role).OrderBy(u => u.FullName).ToListAsync());
    }

    public async Task<ServiceResult> SetUserActiveAsync(Actor actor, int userId, bool active)
    {
        if (!actor.IsAdmin) return ServiceResult.Fail(ErrorKind.Forbidden, "Admins only.");
        if (actor.UserId == userId) return ServiceResult.Fail(ErrorKind.Conflict, "You cannot deactivate your own account.");
        var u = await _db.Users.FindAsync(userId);
        if (u == null) return ServiceResult.Fail(ErrorKind.NotFound, "User not found.");
        u.IsActive = active;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok(active ? "User activated." : "User deactivated.");
    }

    public async Task<ServiceResult> ChangeUserRoleAsync(Actor actor, int userId, string roleName)
    {
        if (!actor.IsAdmin) return ServiceResult.Fail(ErrorKind.Forbidden, "Admins only.");
        if (actor.UserId == userId) return ServiceResult.Fail(ErrorKind.Conflict, "You cannot change your own role.");
        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == roleName);
        if (role == null) return ServiceResult.Fail(ErrorKind.Validation, "Unknown role.");
        var u = await _db.Users.FindAsync(userId);
        if (u == null) return ServiceResult.Fail(ErrorKind.NotFound, "User not found.");
        u.RoleId = role.Id;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok($"Role changed to {roleName}.");
    }

    public async Task<ServiceResult<Category>> AddCategoryAsync(Actor actor, string name)
    {
        if (!actor.IsAdmin) return ServiceResult<Category>.Fail(ErrorKind.Forbidden, "Admins only.");
        name = (name ?? "").Trim();
        if (name.Length < 2 || name.Length > 60) return ServiceResult<Category>.Fail(ErrorKind.Validation, "Category name must be 2 to 60 characters.");
        if (await _db.Categories.AnyAsync(c => c.Name == name)) return ServiceResult<Category>.Fail(ErrorKind.Conflict, "Category already exists.");
        var c = new Category { Name = name };
        _db.Categories.Add(c);
        await _db.SaveChangesAsync();
        return ServiceResult<Category>.Ok(c, "Category added.");
    }
}

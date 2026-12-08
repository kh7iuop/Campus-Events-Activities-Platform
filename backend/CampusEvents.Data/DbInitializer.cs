using CampusEvents.Core.Models;
using CampusEvents.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Data;

/// <summary>
/// Creates the rows a new database needs, once, on the first start.
///
/// Always: the three roles and the six categories, because the application cannot run
/// without them (Users.RoleId points at a role, and the event form has to offer a
/// category), and the admin account, because without an admin nobody can open the
/// admin pages. The admin email and password come from appsettings.json.
///
/// Only when DemoData:Enabled is true (the default): one organizer and four sample
/// events, so the home page and the organizer screen are not empty on the first run.
/// There are no sample students and no registrations: those flows are done live.
/// </summary>
public static class DbInitializer
{
    private static readonly string[] CategoryNames =
        { "Workshop", "Competition", "Meetup", "Seminar", "Sports", "Culture" };

    public static async Task SeedAsync(AppDbContext db, DemoDataSettings settings)
    {
        await EnsureRolesAsync(db);
        await EnsureCategoriesAsync(db);
        await EnsureAdminAccountAsync(db, settings);

        if (settings.Enabled)
            await EnsureSampleEventsAsync(db, settings);
    }

    public static async Task EnsureRolesAsync(AppDbContext db)
    {
        var existingNames = await db.Roles.Select(r => r.Name).ToListAsync();

        var missingRoles = new[] { RoleNames.Admin, RoleNames.Organizer, RoleNames.Student }
            .Where(name => !existingNames.Contains(name))
            .Select(name => new Role { Name = name });

        db.Roles.AddRange(missingRoles);
        await db.SaveChangesAsync();
    }

    public static async Task EnsureCategoriesAsync(AppDbContext db)
    {
        var existingNames = await db.Categories.Select(c => c.Name).ToListAsync();

        var missingCategories = CategoryNames
            .Where(name => !existingNames.Contains(name))
            .Select(name => new Category { Name = name });

        db.Categories.AddRange(missingCategories);
        await db.SaveChangesAsync();
    }

    /// <summary>The demo admin from appsettings.json, created only when there is no admin yet.</summary>
    private static async Task EnsureAdminAccountAsync(AppDbContext db, DemoDataSettings settings)
    {
        if (await db.Users.AnyAsync(u => u.Role!.Name == RoleNames.Admin)) return;

        var email = settings.AdminEmail;
        var password = settings.AdminPassword;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException(
                "DemoData:AdminEmail and DemoData:AdminPassword are missing from appsettings.json. They create the first admin account.");

        var adminRole = await db.Roles.SingleAsync(r => r.Name == RoleNames.Admin);
        db.Users.Add(NewUser("Campus Events Admin", email, password, adminRole.Id));
        await db.SaveChangesAsync();
    }

    /// <summary>One organizer and four events (three published, one draft), only on an empty Events table.</summary>
    private static async Task EnsureSampleEventsAsync(AppDbContext db, DemoDataSettings settings)
    {
        if (await db.Events.AnyAsync()) return;

        var email = settings.OrganizerEmail ?? "organizer@campus.test";
        var password = settings.OrganizerPassword ?? "Organizer123";

        var organizerRole = await db.Roles.SingleAsync(r => r.Name == RoleNames.Organizer);
        var organizer = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (organizer == null)
        {
            organizer = NewUser("Campus Events Office", email, password, organizerRole.Id);
            db.Users.Add(organizer);
            await db.SaveChangesAsync();
        }

        var categories = await db.Categories.ToDictionaryAsync(c => c.Name);

        Event NewEvent(string title, string description, string venue, int inDays, int hour, int capacity,
            string category, EventStatus status)
        {
            var start = DateTime.Now.Date.AddDays(inDays).AddHours(hour);
            return new Event
            {
                Title = title,
                Description = description,
                Venue = venue,
                StartDate = start,
                EndDate = start.AddHours(3),
                Capacity = capacity,
                Status = status,
                CategoryId = categories[category].Id,
                OrganizerId = organizer.Id,
                CreatedAt = DateTime.Now
            };
        }

        db.Events.AddRange(
            NewEvent("ASP.NET Core MVC workshop",
                "Build your first MVC application: controllers, models, views and Entity Framework Core. Bring a laptop with the .NET 8 SDK installed.",
                "Lab 4, Faculty of Computers and Information, Beni Suef University", 5, 10, 40, "Workshop", EventStatus.Published),
            NewEvent("Hackathon: build for campus",
                "A 12 hour hackathon for student teams. Teams of three, any stack, three prizes for the best projects.",
                "Innovation Hub, Cairo University", 12, 9, 60, "Competition", EventStatus.Published),
            NewEvent("Career talk: first job in tech",
                "Three graduates talk about their first months as junior developers and answer your questions.",
                "Main Auditorium, Faculty of Engineering, Ain Shams University", 19, 17, 120, "Seminar", EventStatus.Published),
            NewEvent("Robotics day",
                "Small robots, big ideas: a morning of workshops and a line following race. The schedule is still being confirmed.",
                "Hall B, Faculty of Engineering, Beni Suef University", 26, 10, 50, "Competition", EventStatus.Draft));
        await db.SaveChangesAsync();
    }

    private static User NewUser(string fullName, string email, string password, int roleId)
    {
        var user = new User
        {
            FullName = fullName,
            Email = email.Trim().ToLowerInvariant(),
            RoleId = roleId,
            IsActive = true,
            CreatedAt = DateTime.Now
        };
        user.PasswordHash = Passwords.Hash(user, password);
        return user;
    }
}

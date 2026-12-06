using CampusEvents.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Web.Data;

/// <summary>Creates roles, categories and realistic fictional sample data. Safe to run repeatedly.</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, bool sampleData, string adminPassword)
    {
        foreach (var n in new[] { RoleNames.Admin, RoleNames.Organizer, RoleNames.Student })
            if (!await db.Roles.AnyAsync(r => r.Name == n)) db.Roles.Add(new Role { Name = n });
        await db.SaveChangesAsync();

        foreach (var n in new[] { "Workshop", "Competition", "Meetup", "Seminar", "Sports", "Culture" })
            if (!await db.Categories.AnyAsync(c => c.Name == n)) db.Categories.Add(new Category { Name = n });
        await db.SaveChangesAsync();

        if (await db.Users.AnyAsync()) return;
        var roles = await db.Roles.ToDictionaryAsync(r => r.Name);
        var hasher = new PasswordHasher<User>();
        User Make(string name, string email, string role, string pw)
        {
            var u = new User { FullName = name, Email = email, RoleId = roles[role].Id, CreatedAt = DateTime.Now.AddDays(-30) };
            u.PasswordHash = hasher.HashPassword(u, pw);
            return u;
        }
        var admin = Make("Admin User", "admin@campus.test", RoleNames.Admin, adminPassword);
        db.Users.Add(admin);
        if (!sampleData) { await db.SaveChangesAsync(); return; }

        var org1 = Make("Nour Hassan", "nour@campus.test", RoleNames.Organizer, "Organizer123");
        var org2 = Make("Omar Fathy", "omar@campus.test", RoleNames.Organizer, "Organizer123");
        var students = new[] {
            Make("Salma Adel", "salma@campus.test", RoleNames.Student, "Student123"),
            Make("Youssef Mostafa", "youssef@campus.test", RoleNames.Student, "Student123"),
            Make("Mariam Khaled", "mariam@campus.test", RoleNames.Student, "Student123"),
            Make("Ahmed Samir", "ahmed@campus.test", RoleNames.Student, "Student123"),
            Make("Hana Ibrahim", "hana@campus.test", RoleNames.Student, "Student123"),
        };
        db.Users.AddRange(org1, org2); db.Users.AddRange(students);
        await db.SaveChangesAsync();

        var cat = await db.Categories.ToDictionaryAsync(c => c.Name);
        var d = DateTime.Today;
        Event E(string t, string desc, string venue, int startDays, int hour, int hours, int cap, string c, User o, EventStatus st) => new()
        {
            Title = t, Description = desc, Venue = venue, StartDate = d.AddDays(startDays).AddHours(hour),
            EndDate = d.AddDays(startDays).AddHours(hour + hours), Capacity = cap, CategoryId = cat[c].Id,
            OrganizerId = o.Id, Status = st, CreatedAt = DateTime.Now.AddDays(-10)
        };
        var events = new List<Event> {
            E("Intro to ASP.NET Core Workshop", "A hands-on session building your first MVC app with Entity Framework Core and SQL Server.", "Lab 3, Engineering Building", 5, 10, 3, 30, "Workshop", org1, EventStatus.Published),
            E("Campus Hackathon 2026", "24 hours of building. Teams of up to four compete for the best student-life solution.", "Main Hall", 12, 9, 8, 60, "Competition", org1, EventStatus.Published),
            E("Photography Meetup", "Bring your camera and join a relaxed walk around campus with tips from senior students.", "Central Garden", 3, 16, 2, 15, "Meetup", org2, EventStatus.Published),
            E("Career Talk: Working as a Software Engineer", "Alumni share how they landed their first job and what they wish they knew.", "Auditorium B", 8, 13, 2, 120, "Seminar", org2, EventStatus.Published),
            E("Inter-faculty Football Cup", "Friendly knockout tournament between faculties. Register your team name at the desk.", "Sports Field", 20, 15, 4, 40, "Sports", org1, EventStatus.Published),
            E("Cultural Night", "Music, poetry and food from across the student community.", "Open Theater", 25, 18, 3, 200, "Culture", org2, EventStatus.Published),
            E("SQL Server Performance Tuning", "Indexes, execution plans and common mistakes explained with live demos.", "Lab 1", 2, 11, 2, 3, "Workshop", org1, EventStatus.Published),
            E("Chess Club Open Day", "Casual games and a short beginners' tutorial.", "Student Union", -6, 14, 3, 20, "Meetup", org2, EventStatus.Published),
            E("Public Speaking Bootcamp", "Practise delivering a 5-minute talk and receive peer feedback.", "Room 204", 15, 12, 3, 25, "Workshop", org1, EventStatus.Draft),
            E("Robotics Showcase", "Postponed by the organizer due to venue maintenance.", "Workshop Hall", 10, 10, 4, 50, "Competition", org2, EventStatus.Cancelled),
        };
        db.Events.AddRange(events);
        await db.SaveChangesAsync();

        void Reg(Event ev, User s, RegistrationStatus st = RegistrationStatus.Registered) =>
            db.EventRegistrations.Add(new EventRegistration { EventId = ev.Id, StudentId = s.Id, Status = st, RegisteredAt = DateTime.Now.AddDays(-2), CancelledAt = st == RegistrationStatus.Cancelled ? DateTime.Now.AddDays(-1) : null });
        Reg(events[0], students[0]); Reg(events[0], students[1]); Reg(events[0], students[2], RegistrationStatus.Cancelled);
        Reg(events[1], students[0]); Reg(events[1], students[3]);
        Reg(events[2], students[4]);
        foreach (var s in students.Take(3)) Reg(events[6], s);   // fills the 3-seat event
        Reg(events[7], students[1]);
        await db.SaveChangesAsync();
    }
}

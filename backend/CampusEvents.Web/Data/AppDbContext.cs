using CampusEvents.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<EventRegistration> EventRegistrations => Set<EventRegistration>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Role>().HasIndex(r => r.Name).IsUnique();
        b.Entity<User>().HasIndex(u => u.Email).IsUnique();
        b.Entity<User>().HasOne(u => u.Role).WithMany(r => r.Users).HasForeignKey(u => u.RoleId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Category>().HasIndex(c => c.Name).IsUnique();

        b.Entity<Event>(e =>
        {
            e.Property(x => x.Status).HasConversion<int>();
            e.HasOne(x => x.Category).WithMany(c => c.Events).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Organizer).WithMany(u => u.OrganizedEvents).HasForeignKey(x => x.OrganizerId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("CK_Event_Capacity", "[Capacity] > 0"));
            e.ToTable(t => t.HasCheckConstraint("CK_Event_Dates", "[EndDate] >= [StartDate]"));
            e.HasIndex(x => new { x.Status, x.StartDate });
        });

        b.Entity<EventRegistration>(r =>
        {
            r.Property(x => x.Status).HasConversion<int>();
            r.HasOne(x => x.Event).WithMany(e => e.Registrations).HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Cascade);
            r.HasOne(x => x.Student).WithMany(u => u.Registrations).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            // One row per (event, student): re-registering after cancel re-activates the row.
            r.HasIndex(x => new { x.EventId, x.StudentId }).IsUnique();
        });
    }
}

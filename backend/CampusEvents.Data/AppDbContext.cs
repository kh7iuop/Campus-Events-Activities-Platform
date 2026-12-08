using CampusEvents.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Data;

/// <summary>
/// One DbSet per table. OnModelCreating holds the rules the database itself enforces
/// (unique email, unique category name, one registration per student and event,
/// capacity above zero, end date after start date).
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<EventRegistration> EventRegistrations => Set<EventRegistration>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Role>()
            .HasIndex(r => r.Name).IsUnique();

        modelBuilder.Entity<User>(user =>
        {
            user.HasIndex(u => u.Email).IsUnique();
            user.HasOne(u => u.Role).WithMany(r => r.Users)
                .HasForeignKey(u => u.RoleId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Category>()
            .HasIndex(c => c.Name).IsUnique();

        modelBuilder.Entity<Event>(eventEntity =>
        {
            eventEntity.Property(e => e.Status).HasConversion<int>();
            eventEntity.HasOne(e => e.Category).WithMany(c => c.Events)
                .HasForeignKey(e => e.CategoryId).OnDelete(DeleteBehavior.Restrict);
            eventEntity.HasOne(e => e.Organizer).WithMany(u => u.OrganizedEvents)
                .HasForeignKey(e => e.OrganizerId).OnDelete(DeleteBehavior.Restrict);
            eventEntity.ToTable(t => t.HasCheckConstraint("CK_Event_Capacity", "[Capacity] > 0"));
            eventEntity.ToTable(t => t.HasCheckConstraint("CK_Event_Dates", "[EndDate] >= [StartDate]"));
            eventEntity.HasIndex(e => new { e.Status, e.StartDate });
        });

        modelBuilder.Entity<EventRegistration>(registration =>
        {
            registration.Property(r => r.Status).HasConversion<int>();
            registration.HasOne(r => r.Event).WithMany(e => e.Registrations)
                .HasForeignKey(r => r.EventId).OnDelete(DeleteBehavior.Cascade);
            registration.HasOne(r => r.Student).WithMany(u => u.Registrations)
                .HasForeignKey(r => r.StudentId).OnDelete(DeleteBehavior.Restrict);
            // One row per student and event: registering again after a cancel reuses the row.
            registration.HasIndex(r => new { r.EventId, r.StudentId }).IsUnique();
        });
    }
}

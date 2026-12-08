using System.Data;
using CampusEvents.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Core.Services;

/// <summary>Students registering for an event, cancelling, and the My registrations page.</summary>
public class RegistrationService
{
    private readonly DbContext _db;

    public RegistrationService(DbContext db) => _db = db;

    // The tables this service uses, under short names, so the queries below stay readable.
    private DbSet<Event> Events => _db.Set<Event>();
    private DbSet<EventRegistration> EventRegistrations => _db.Set<EventRegistration>();

    public async Task<ServiceResult<EventRegistration>> RegisterAsync(Actor actor, int eventId)
    {
        if (actor.Role != RoleNames.Student)
            return ServiceResult<EventRegistration>.Fail(ErrorKind.Forbidden, "Only students can register for events.");

        // One transaction with the strictest isolation level, so two students clicking at the
        // same moment cannot both take the last seat (BR-07: the capacity is never exceeded).
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        // Lock the event row before counting the seats. A second student clicking at the same moment
        // waits here, then reads the count after the first one has committed, so the capacity is
        // never exceeded (BR-07).
        await _db.Database.ExecuteSqlRawAsync("UPDATE Events SET Capacity = Capacity WHERE Id = {0}", eventId);

        var ev = await Events.Include(e => e.Registrations).FirstOrDefaultAsync(e => e.Id == eventId);
        if (ev == null || ev.Status == EventStatus.Draft)
            return ServiceResult<EventRegistration>.Fail(ErrorKind.NotFound, "Event not found.");
        if (ev.Status == EventStatus.Cancelled)
            return ServiceResult<EventRegistration>.Fail(ErrorKind.Conflict, "This event was cancelled, so registration is closed.");
        if (ev.EndDate < DateTime.Now)
            return ServiceResult<EventRegistration>.Fail(ErrorKind.Conflict, "This event has already ended.");

        var existing = ev.Registrations.FirstOrDefault(r => r.StudentId == actor.UserId);
        if (existing is { Status: RegistrationStatus.Registered })
            return ServiceResult<EventRegistration>.Fail(ErrorKind.Conflict, "You are already registered for this event.");
        if (ev.ActiveRegistrations >= ev.Capacity)
            return ServiceResult<EventRegistration>.Fail(ErrorKind.Conflict, "This event is full.");

        EventRegistration registration;
        if (existing != null)
        {
            // The student cancelled earlier and is coming back: reuse the same row.
            existing.Status = RegistrationStatus.Registered;
            existing.RegisteredAt = DateTime.Now;
            existing.CancelledAt = null;
            registration = existing;
        }
        else
        {
            registration = new EventRegistration
            {
                EventId = eventId,
                StudentId = actor.UserId,
                Status = RegistrationStatus.Registered,
                RegisteredAt = DateTime.Now
            };
            EventRegistrations.Add(registration);
        }

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // The unique (EventId, StudentId) index caught a double click or two parallel requests.
            return ServiceResult<EventRegistration>.Fail(ErrorKind.Conflict, "You are already registered for this event.");
        }

        await transaction.CommitAsync();
        return ServiceResult<EventRegistration>.Ok(registration, "You are registered. See you there!");
    }

    public async Task<ServiceResult> CancelAsync(Actor actor, int eventId)
    {
        var registration = await EventRegistrations
            .Include(r => r.Event)
            .FirstOrDefaultAsync(r => r.EventId == eventId && r.StudentId == actor.UserId);

        if (registration == null || registration.Status == RegistrationStatus.Cancelled)
            return ServiceResult.Fail(ErrorKind.NotFound, "You have no active registration for this event.");
        if (registration.Event!.EndDate < DateTime.Now)
            return ServiceResult.Fail(ErrorKind.Conflict, "This event has already ended.");

        registration.Status = RegistrationStatus.Cancelled;
        registration.CancelledAt = DateTime.Now;
        await _db.SaveChangesAsync();

        return ServiceResult.Ok("Your registration was cancelled.");
    }

    public Task<List<EventRegistration>> GetMyRegistrationsAsync(Actor actor) =>
        EventRegistrations.AsNoTracking()
            .Include(r => r.Event!).ThenInclude(e => e.Category)
            .Where(r => r.StudentId == actor.UserId)
            .OrderByDescending(r => r.Event!.StartDate)
            .ToListAsync();

    public Task<EventRegistration?> GetMyRegistrationAsync(int studentId, int eventId) =>
        EventRegistrations.AsNoTracking()
            .FirstOrDefaultAsync(r => r.StudentId == studentId && r.EventId == eventId);
}

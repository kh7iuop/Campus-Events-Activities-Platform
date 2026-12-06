using CampusEvents.Web.Data;
using CampusEvents.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Web.Services;

public interface IRegistrationService
{
    Task<ServiceResult<EventRegistration>> RegisterAsync(Actor actor, int eventId);
    Task<ServiceResult> CancelAsync(Actor actor, int eventId);
    Task<List<EventRegistration>> GetMyRegistrationsAsync(Actor actor);
    Task<EventRegistration?> GetMyRegistrationAsync(int studentId, int eventId);
}

public class RegistrationService : IRegistrationService
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;
    public RegistrationService(AppDbContext db, IClock clock) { _db = db; _clock = clock; }

    public async Task<ServiceResult<EventRegistration>> RegisterAsync(Actor actor, int eventId)
    {
        if (actor.Role != RoleNames.Student)
            return ServiceResult<EventRegistration>.Fail(ErrorKind.Forbidden, "Only students can register for events.");

        var ev = await _db.Events.Include(e => e.Registrations).FirstOrDefaultAsync(e => e.Id == eventId);
        if (ev == null || ev.Status == EventStatus.Draft)
            return ServiceResult<EventRegistration>.Fail(ErrorKind.NotFound, "Event not found.");
        if (ev.Status == EventStatus.Cancelled)
            return ServiceResult<EventRegistration>.Fail(ErrorKind.Conflict, "This event was cancelled, so registration is closed.");
        if (ev.EndDate < _clock.Now)
            return ServiceResult<EventRegistration>.Fail(ErrorKind.Conflict, "This event has already ended.");

        var existing = ev.Registrations.FirstOrDefault(r => r.StudentId == actor.UserId);
        if (existing is { Status: RegistrationStatus.Registered })
            return ServiceResult<EventRegistration>.Fail(ErrorKind.Conflict, "You are already registered for this event.");
        if (ev.ActiveRegistrations >= ev.Capacity)
            return ServiceResult<EventRegistration>.Fail(ErrorKind.Conflict, "This event is full.");

        EventRegistration reg;
        if (existing != null)
        {   // Student cancelled earlier and is coming back: re-activate the same row.
            existing.Status = RegistrationStatus.Registered;
            existing.RegisteredAt = _clock.Now;
            existing.CancelledAt = null;
            reg = existing;
        }
        else
        {
            reg = new EventRegistration { EventId = eventId, StudentId = actor.UserId, Status = RegistrationStatus.Registered, RegisteredAt = _clock.Now };
            _db.EventRegistrations.Add(reg);
        }
        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException)
        {   // The unique (EventId, StudentId) index caught a double-click / parallel request.
            return ServiceResult<EventRegistration>.Fail(ErrorKind.Conflict, "You are already registered for this event.");
        }
        return ServiceResult<EventRegistration>.Ok(reg, "You are registered. See you there!");
    }

    public async Task<ServiceResult> CancelAsync(Actor actor, int eventId)
    {
        var reg = await _db.EventRegistrations.Include(r => r.Event)
            .FirstOrDefaultAsync(r => r.EventId == eventId && r.StudentId == actor.UserId);
        if (reg == null || reg.Status == RegistrationStatus.Cancelled)
            return ServiceResult.Fail(ErrorKind.NotFound, "You have no active registration for this event.");
        if (reg.Event!.EndDate < _clock.Now)
            return ServiceResult.Fail(ErrorKind.Conflict, "This event has already ended.");
        reg.Status = RegistrationStatus.Cancelled;
        reg.CancelledAt = _clock.Now;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Your registration was cancelled.");
    }

    public Task<List<EventRegistration>> GetMyRegistrationsAsync(Actor actor) =>
        _db.EventRegistrations.AsNoTracking().Include(r => r.Event!).ThenInclude(e => e.Category)
            .Where(r => r.StudentId == actor.UserId).OrderByDescending(r => r.Event!.StartDate).ToListAsync();

    public Task<EventRegistration?> GetMyRegistrationAsync(int studentId, int eventId) =>
        _db.EventRegistrations.AsNoTracking().FirstOrDefaultAsync(r => r.StudentId == studentId && r.EventId == eventId);
}

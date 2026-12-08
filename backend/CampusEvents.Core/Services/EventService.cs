using CampusEvents.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Core.Services;

/// <summary>
/// Everything about events: the public search, one event, and the organizer side
/// (create, edit, publish, cancel, attendee list). The rules live here, not in the controller.
/// </summary>
public class EventService
{
    private readonly DbContext _db;

    public EventService(DbContext db) => _db = db;

    // The tables this service uses, under short names, so the queries below stay readable.
    private DbSet<Event> Events => _db.Set<Event>();
    private DbSet<EventRegistration> EventRegistrations => _db.Set<EventRegistration>();
    private DbSet<Category> Categories => _db.Set<Category>();

    /// <summary>Published events only, with the filters from the Events page and paging.</summary>
    public async Task<PagedResult<Event>> SearchPublishedAsync(EventQuery query)
    {
        var now = DateTime.Now;

        var events = Events.AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Organizer)
            .Include(e => e.Registrations)
            .Where(e => e.Status == EventStatus.Published);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            // Escape the LIKE wildcards so a search for "50%" does not match everything.
            var search = $"%{query.Search.Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]")}%";
            events = events.Where(e => EF.Functions.Like(e.Title, search)
                                    || EF.Functions.Like(e.Description, search)
                                    || EF.Functions.Like(e.Venue, search));
        }

        if (query.CategoryId.HasValue)
            events = events.Where(e => e.CategoryId == query.CategoryId);

        if (query.From.HasValue)
            events = events.Where(e => e.StartDate >= query.From.Value.Date);

        if (query.To.HasValue)
            events = events.Where(e => e.StartDate < query.To.Value.Date.AddDays(1));

        if (query.AvailableOnly)
            events = events.Where(e => e.EndDate >= now
                                    && e.Registrations.Count(r => r.Status == RegistrationStatus.Registered) < e.Capacity);

        var total = await events.CountAsync();
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 50);

        // Events that are still coming first, ended events last, soonest first.
        var items = await events
            .OrderBy(e => e.EndDate < now)
            .ThenBy(e => e.StartDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<Event> { Items = items, Total = total, Page = page, PageSize = pageSize };
    }

    /// <summary>One event. A draft is visible only to its organizer and to admins.</summary>
    public async Task<ServiceResult<Event>> GetAsync(int id, Actor? actor)
    {
        var ev = await Events.AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Organizer)
            .Include(e => e.Registrations)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (ev == null) return ServiceResult<Event>.Fail(ErrorKind.NotFound, "Event not found.");
        if (ev.Status == EventStatus.Draft && !CanManage(actor, ev))
            return ServiceResult<Event>.Fail(ErrorKind.NotFound, "Event not found.");

        return ServiceResult<Event>.Ok(ev);
    }

    /// <summary>The events the Manage events page shows: the organizer's own, or all of them for an admin.</summary>
    public async Task<List<Event>> ListManagedAsync(Actor actor)
    {
        var events = Events.AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Organizer)
            .Include(e => e.Registrations)
            .AsQueryable();

        if (!actor.IsAdmin)
            events = events.Where(e => e.OrganizerId == actor.UserId);

        return await events.OrderByDescending(e => e.StartDate).ToListAsync();
    }

    public async Task<ServiceResult<Event>> CreateAsync(Actor actor, EventRequest request)
    {
        if (actor.Role != RoleNames.Organizer && !actor.IsAdmin)
            return ServiceResult<Event>.Fail(ErrorKind.Forbidden, "Only organizers can create events.");

        var errors = await ValidateAsync(request, isNew: true);
        if (errors.Count > 0) return ServiceResult<Event>.Invalid(errors);

        var ev = new Event
        {
            OrganizerId = actor.UserId,
            Status = EventStatus.Draft,
            CreatedAt = DateTime.Now
        };
        Apply(ev, request);

        Events.Add(ev);
        await _db.SaveChangesAsync();

        return ServiceResult<Event>.Ok(ev, "Event created as a draft. Publish it when you are ready.");
    }

    public async Task<ServiceResult<Event>> UpdateAsync(Actor actor, int id, EventRequest request)
    {
        var ev = await Events.Include(e => e.Registrations).FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null) return ServiceResult<Event>.Fail(ErrorKind.NotFound, "Event not found.");
        if (!CanManage(actor, ev))
            return ServiceResult<Event>.Fail(ErrorKind.Forbidden, "Only the event owner or an admin can edit this event.");
        if (ev.Status == EventStatus.Cancelled)
            return ServiceResult<Event>.Fail(ErrorKind.Conflict, "A cancelled event cannot be edited.");

        var errors = await ValidateAsync(request, isNew: false);

        // You cannot shrink an event below the seats that are already taken.
        if (request.Capacity < ev.ActiveRegistrations && !errors.ContainsKey("Capacity"))
            errors["Capacity"] = $"Capacity cannot be lower than the {ev.ActiveRegistrations} current registrations.";

        if (errors.Count > 0) return ServiceResult<Event>.Invalid(errors);

        Apply(ev, request);
        await _db.SaveChangesAsync();

        return ServiceResult<Event>.Ok(ev, "Event updated.");
    }

    public async Task<ServiceResult> PublishAsync(Actor actor, int id)
    {
        var ev = await Events.FindAsync(id);
        if (ev == null) return ServiceResult.Fail(ErrorKind.NotFound, "Event not found.");
        if (!CanManage(actor, ev))
            return ServiceResult.Fail(ErrorKind.Forbidden, "Only the event owner or an admin can publish this event.");
        if (ev.Status == EventStatus.Cancelled)
            return ServiceResult.Fail(ErrorKind.Conflict, "A cancelled event cannot be published.");
        if (ev.Status == EventStatus.Published)
            return ServiceResult.Fail(ErrorKind.Conflict, "Event is already published.");
        if (ev.EndDate < DateTime.Now)
            return ServiceResult.Fail(ErrorKind.Conflict, "An event that already ended cannot be published.");

        ev.Status = EventStatus.Published;
        await _db.SaveChangesAsync();

        return ServiceResult.Ok("Event published.");
    }

    public async Task<ServiceResult> CancelAsync(Actor actor, int id)
    {
        var ev = await Events.FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null) return ServiceResult.Fail(ErrorKind.NotFound, "Event not found.");
        if (!CanManage(actor, ev))
            return ServiceResult.Fail(ErrorKind.Forbidden, "Only the event owner or an admin can cancel this event.");
        if (ev.Status == EventStatus.Cancelled)
            return ServiceResult.Fail(ErrorKind.Conflict, "Event is already cancelled.");

        ev.Status = EventStatus.Cancelled;
        await _db.SaveChangesAsync();

        return ServiceResult.Ok("Event cancelled. Registrations are kept for the record.");
    }

    /// <summary>The attendee list of one event. Only its organizer or an admin may see it.</summary>
    public async Task<ServiceResult<List<EventRegistration>>> GetAttendeesAsync(Actor actor, int id)
    {
        var ev = await Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null) return ServiceResult<List<EventRegistration>>.Fail(ErrorKind.NotFound, "Event not found.");
        if (!CanManage(actor, ev))
            return ServiceResult<List<EventRegistration>>.Fail(ErrorKind.Forbidden, "Only the event owner or an admin can view registrations.");

        var registrations = await EventRegistrations.AsNoTracking()
            .Include(r => r.Student)
            .Where(r => r.EventId == id)
            .OrderBy(r => r.RegisteredAt)
            .ToListAsync();

        return ServiceResult<List<EventRegistration>>.Ok(registrations);
    }

    public Task<List<Category>> GetCategoriesAsync() =>
        Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

    /// <summary>Only the owner of the event, or an admin, may edit, publish, cancel or see the attendees.</summary>
    public static bool CanManage(Actor? actor, Event ev) =>
        actor != null && (actor.IsAdmin || (actor.Role == RoleNames.Organizer && ev.OrganizerId == actor.UserId));

    private async Task<Dictionary<string, string>> ValidateAsync(EventRequest request, bool isNew)
    {
        var errors = new Dictionary<string, string>();

        if (string.IsNullOrWhiteSpace(request.Title)) errors["Title"] = "Title is required.";
        else if (request.Title.Trim().Length > 150) errors["Title"] = "Title must be 150 characters or fewer.";

        if (string.IsNullOrWhiteSpace(request.Description)) errors["Description"] = "Description is required.";
        if (string.IsNullOrWhiteSpace(request.Venue)) errors["Venue"] = "Venue is required.";

        if (request.StartDate == null) errors["StartDate"] = "Start date is required.";
        else if (isNew && request.StartDate < DateTime.Now) errors["StartDate"] = "Start date must be in the future.";

        if (request.EndDate == null) errors["EndDate"] = "End date is required.";
        else if (request.StartDate != null && request.EndDate < request.StartDate)
            errors["EndDate"] = "End date cannot be before the start date.";

        if (request.Capacity <= 0) errors["Capacity"] = "Capacity must be a positive number.";
        else if (request.Capacity > 100000) errors["Capacity"] = "Capacity is too large.";

        if (!await Categories.AnyAsync(c => c.Id == request.CategoryId))
            errors["CategoryId"] = "Choose a valid category.";

        return errors;
    }

    private static void Apply(Event ev, EventRequest request)
    {
        ev.Title = request.Title!.Trim();
        ev.Description = request.Description!.Trim();
        ev.Venue = request.Venue!.Trim();
        ev.StartDate = request.StartDate!.Value;
        ev.EndDate = request.EndDate!.Value;
        ev.Capacity = request.Capacity;
        ev.CategoryId = request.CategoryId;
    }
}

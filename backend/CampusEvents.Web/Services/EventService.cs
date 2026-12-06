using CampusEvents.Web.Data;
using CampusEvents.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Web.Services;

public class EventQuery
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public bool AvailableOnly { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 9;
}

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling(Total / (double)Math.Max(1, PageSize));
}

public class EventInput
{
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Venue { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int Capacity { get; set; }
    public int CategoryId { get; set; }
}

public interface IEventService
{
    Task<PagedResult<Event>> SearchPublishedAsync(EventQuery q);
    Task<ServiceResult<Event>> GetAsync(int id, Actor? actor);
    Task<List<Event>> ListManagedAsync(Actor actor);
    Task<ServiceResult<Event>> CreateAsync(Actor actor, EventInput input);
    Task<ServiceResult<Event>> UpdateAsync(Actor actor, int id, EventInput input);
    Task<ServiceResult> PublishAsync(Actor actor, int id);
    Task<ServiceResult> CancelAsync(Actor actor, int id);
    Task<ServiceResult<List<EventRegistration>>> GetRegistrationsAsync(Actor actor, int id);
    Task<List<Category>> GetCategoriesAsync();
}

public class EventService : IEventService
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;
    public EventService(AppDbContext db, IClock clock) { _db = db; _clock = clock; }

    public async Task<PagedResult<Event>> SearchPublishedAsync(EventQuery q)
    {
        var now = _clock.Now;
        var query = _db.Events.AsNoTracking()
            .Include(e => e.Category).Include(e => e.Organizer).Include(e => e.Registrations)
            .Where(e => e.Status == EventStatus.Published);

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var s = q.Search.Trim();
            var like = $"%{s.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]")}%";
            query = query.Where(e => EF.Functions.Like(e.Title, like) || EF.Functions.Like(e.Description, like) || EF.Functions.Like(e.Venue, like));
        }
        if (q.CategoryId.HasValue) query = query.Where(e => e.CategoryId == q.CategoryId);
        if (q.From.HasValue) query = query.Where(e => e.StartDate >= q.From.Value.Date);
        if (q.To.HasValue) query = query.Where(e => e.StartDate < q.To.Value.Date.AddDays(1));
        if (q.AvailableOnly)
            query = query.Where(e => e.EndDate >= now &&
                e.Registrations.Count(r => r.Status == RegistrationStatus.Registered) < e.Capacity);

        var total = await query.CountAsync();
        var page = Math.Max(1, q.Page);
        var size = Math.Clamp(q.PageSize, 1, 50);
        // Upcoming events first, ended events last.
        var items = await query
            .OrderBy(e => e.EndDate < now).ThenBy(e => e.StartDate)
            .Skip((page - 1) * size).Take(size).ToListAsync();
        return new PagedResult<Event> { Items = items, Total = total, Page = page, PageSize = size };
    }

    public async Task<ServiceResult<Event>> GetAsync(int id, Actor? actor)
    {
        var ev = await _db.Events.AsNoTracking()
            .Include(e => e.Category).Include(e => e.Organizer).Include(e => e.Registrations)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null) return ServiceResult<Event>.Fail(ErrorKind.NotFound, "Event not found.");
        // Drafts are private to the owner and admins.
        if (ev.Status == EventStatus.Draft && !CanManage(actor, ev))
            return ServiceResult<Event>.Fail(ErrorKind.NotFound, "Event not found.");
        return ServiceResult<Event>.Ok(ev);
    }

    public async Task<List<Event>> ListManagedAsync(Actor actor)
    {
        var q = _db.Events.AsNoTracking().Include(e => e.Category).Include(e => e.Organizer).Include(e => e.Registrations).AsQueryable();
        if (!actor.IsAdmin) q = q.Where(e => e.OrganizerId == actor.UserId);
        return await q.OrderByDescending(e => e.StartDate).ToListAsync();
    }

    public async Task<ServiceResult<Event>> CreateAsync(Actor actor, EventInput input)
    {
        if (actor.Role != RoleNames.Organizer && !actor.IsAdmin)
            return ServiceResult<Event>.Fail(ErrorKind.Forbidden, "Only organizers can create events.");
        var errors = await ValidateAsync(input, isNew: true);
        if (errors.Count > 0) return ServiceResult<Event>.Invalid(errors);

        var ev = new Event { OrganizerId = actor.UserId, Status = EventStatus.Draft, CreatedAt = _clock.Now };
        Apply(ev, input);
        _db.Events.Add(ev);
        await _db.SaveChangesAsync();
        return ServiceResult<Event>.Ok(ev, "Event created as a draft. Publish it when you are ready.");
    }

    public async Task<ServiceResult<Event>> UpdateAsync(Actor actor, int id, EventInput input)
    {
        var ev = await _db.Events.Include(e => e.Registrations).FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null) return ServiceResult<Event>.Fail(ErrorKind.NotFound, "Event not found.");
        if (!CanManage(actor, ev)) return ServiceResult<Event>.Fail(ErrorKind.Forbidden, "Only the event owner or an admin can edit this event.");
        if (ev.Status == EventStatus.Cancelled) return ServiceResult<Event>.Fail(ErrorKind.Conflict, "A cancelled event cannot be edited.");

        var errors = await ValidateAsync(input, isNew: false);
        if (input.Capacity < ev.ActiveRegistrations && !errors.ContainsKey("Capacity"))
            errors["Capacity"] = $"Capacity cannot be lower than the {ev.ActiveRegistrations} current registrations.";
        if (errors.Count > 0) return ServiceResult<Event>.Invalid(errors);

        Apply(ev, input);
        await _db.SaveChangesAsync();
        return ServiceResult<Event>.Ok(ev, "Event updated.");
    }

    public async Task<ServiceResult> PublishAsync(Actor actor, int id)
    {
        var ev = await _db.Events.FindAsync(id);
        if (ev == null) return ServiceResult.Fail(ErrorKind.NotFound, "Event not found.");
        if (!CanManage(actor, ev)) return ServiceResult.Fail(ErrorKind.Forbidden, "Only the event owner or an admin can publish this event.");
        if (ev.Status == EventStatus.Cancelled) return ServiceResult.Fail(ErrorKind.Conflict, "A cancelled event cannot be published.");
        if (ev.Status == EventStatus.Published) return ServiceResult.Fail(ErrorKind.Conflict, "Event is already published.");
        if (ev.EndDate < _clock.Now) return ServiceResult.Fail(ErrorKind.Conflict, "An event that already ended cannot be published.");
        ev.Status = EventStatus.Published;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Event published.");
    }

    public async Task<ServiceResult> CancelAsync(Actor actor, int id)
    {
        var ev = await _db.Events.Include(e => e.Registrations).FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null) return ServiceResult.Fail(ErrorKind.NotFound, "Event not found.");
        if (!CanManage(actor, ev)) return ServiceResult.Fail(ErrorKind.Forbidden, "Only the event owner or an admin can cancel this event.");
        if (ev.Status == EventStatus.Cancelled) return ServiceResult.Fail(ErrorKind.Conflict, "Event is already cancelled.");
        ev.Status = EventStatus.Cancelled;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Event cancelled. Registrations are kept for the record.");
    }

    public async Task<ServiceResult<List<EventRegistration>>> GetRegistrationsAsync(Actor actor, int id)
    {
        var ev = await _db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null) return ServiceResult<List<EventRegistration>>.Fail(ErrorKind.NotFound, "Event not found.");
        if (!CanManage(actor, ev)) return ServiceResult<List<EventRegistration>>.Fail(ErrorKind.Forbidden, "Only the event owner or an admin can view registrations.");
        var list = await _db.EventRegistrations.AsNoTracking().Include(r => r.Student)
            .Where(r => r.EventId == id).OrderBy(r => r.RegisteredAt).ToListAsync();
        return ServiceResult<List<EventRegistration>>.Ok(list);
    }

    public Task<List<Category>> GetCategoriesAsync() => _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

    public static bool CanManage(Actor? actor, Event ev) =>
        actor != null && (actor.IsAdmin || (actor.Role == RoleNames.Organizer && ev.OrganizerId == actor.UserId));

    private async Task<Dictionary<string, string>> ValidateAsync(EventInput i, bool isNew)
    {
        var e = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(i.Title)) e["Title"] = "Title is required.";
        else if (i.Title.Trim().Length > 150) e["Title"] = "Title must be 150 characters or fewer.";
        if (string.IsNullOrWhiteSpace(i.Description)) e["Description"] = "Description is required.";
        if (string.IsNullOrWhiteSpace(i.Venue)) e["Venue"] = "Venue is required.";
        if (i.StartDate == default) e["StartDate"] = "Start date is required.";
        else if (isNew && i.StartDate < _clock.Now) e["StartDate"] = "Start date must be in the future.";
        if (i.EndDate == default) e["EndDate"] = "End date is required.";
        else if (i.StartDate != default && i.EndDate < i.StartDate) e["EndDate"] = "End date cannot be before the start date.";
        if (i.Capacity <= 0) e["Capacity"] = "Capacity must be a positive number.";
        else if (i.Capacity > 100000) e["Capacity"] = "Capacity is too large.";
        if (!await _db.Categories.AnyAsync(c => c.Id == i.CategoryId)) e["CategoryId"] = "Choose a valid category.";
        return e;
    }

    private static void Apply(Event ev, EventInput i)
    {
        ev.Title = i.Title.Trim(); ev.Description = i.Description.Trim(); ev.Venue = i.Venue.Trim();
        ev.StartDate = i.StartDate; ev.EndDate = i.EndDate; ev.Capacity = i.Capacity; ev.CategoryId = i.CategoryId;
    }
}

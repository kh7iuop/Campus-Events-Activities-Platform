using System.Security.Claims;
using CampusEvents.Web.Models;
using CampusEvents.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusEvents.Web.Controllers;

// ---- Request / response shapes (JSON) ----
public record LoginRequest(string? Email, string? Password);
public record RegisterRequest(string? FullName, string? Email, string? Password, string? AccountType);
public record EventRequest(string? Title, string? Description, string? Venue, DateTime? StartDate, DateTime? EndDate, int Capacity, int CategoryId)
{
    public EventInput ToInput() => new()
    {
        Title = Title ?? "", Description = Description ?? "", Venue = Venue ?? "",
        StartDate = StartDate ?? default, EndDate = EndDate ?? default, Capacity = Capacity, CategoryId = CategoryId
    };
}
public record ApiError(string Error, Dictionary<string, string>? FieldErrors = null);
public record UserDto(int Id, string FullName, string Email, string Role);

public static class UserExtensions
{
    public static Actor? ToActor(this ClaimsPrincipal p)
    {
        if (p.Identity?.IsAuthenticated != true) return null;
        var id = p.FindFirstValue(ClaimTypes.NameIdentifier);
        var role = p.FindFirstValue(ClaimTypes.Role);
        return id != null && role != null && int.TryParse(id, out var uid) ? new Actor(uid, role) : null;
    }
}

/// <summary>Base class: turns a ServiceResult into the right HTTP status + JSON body.</summary>
public abstract class ApiBase : ControllerBase
{
    protected Actor? Actor => User.ToActor();

    protected IActionResult Fail(ServiceResult r) => r.Kind switch
    {
        ErrorKind.NotFound => NotFound(new ApiError(r.Message!)),
        ErrorKind.Forbidden => StatusCode(403, new ApiError(r.Message!)),
        ErrorKind.Conflict => Conflict(new ApiError(r.Message!)),
        _ => BadRequest(new ApiError(r.Message!, r.FieldErrors.Count > 0 ? r.FieldErrors : null))
    };
}

public record EventDto(int Id, string Title, string Description, string Venue, DateTime StartDate, DateTime EndDate,
    int CategoryId, string Category, int Capacity, int ActiveRegistrations, int RemainingSeats, string Status, string CoverImage, string? Organizer);

public static class Mapper
{
    public static EventDto ToDto(this Event e) => new(e.Id, e.Title, e.Description, e.Venue, e.StartDate, e.EndDate, e.CategoryId,
        e.Category?.Name ?? "", e.Capacity, e.ActiveRegistrations, e.RemainingSeats, e.Status.ToString(), CoverImages.For(e), e.Organizer?.FullName);
}

/// <summary>Authentication: cookie based. POST /api/auth/login, /register, /logout and GET /api/auth/me.</summary>
[ApiController, Route("api/auth")]
public class AuthController : ApiBase
{
    private readonly IAuthService _auth;
    public AuthController(IAuthService auth) => _auth = auth;

    [HttpGet("me")]
    public IActionResult Me() => Actor == null
        ? Ok(new { signedIn = false })
        : Ok(new { signedIn = true, id = Actor.UserId, role = Actor.Role, name = User.FindFirstValue(ClaimTypes.Name), email = User.FindFirstValue(ClaimTypes.Email) });

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest req)
    {
        var r = await _auth.LoginAsync(req.Email ?? "", req.Password ?? "");
        if (!r.Success) return Fail(r);
        await SignInAsync(r.Value!);
        return Ok(new UserDto(r.Value!.Id, r.Value.FullName, r.Value.Email, r.Value.Role!.Name));
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest req)
    {
        var r = await _auth.RegisterAsync(req.FullName ?? "", req.Email ?? "", req.Password ?? "", req.AccountType);
        if (!r.Success) return Fail(r);
        await SignInAsync(r.Value!);
        return Ok(new UserDto(r.Value!.Id, r.Value.FullName, r.Value.Email, r.Value.Role!.Name));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok(new { signedIn = false });
    }

    private async Task SignInAsync(User u)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, u.Id.ToString()), new(ClaimTypes.Name, u.FullName),
            new(ClaimTypes.Email, u.Email), new(ClaimTypes.Role, u.Role!.Name),
        };
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
    }
}

/// <summary>Events: public browsing, student registration, organizer management.</summary>
[ApiController, Route("api")]
public class EventsApiController : ApiBase
{
    private readonly IEventService _events;
    private readonly IRegistrationService _regs;
    private readonly IClock _clock;
    public EventsApiController(IEventService events, IRegistrationService regs, IClock clock) { _events = events; _regs = regs; _clock = clock; }

    [HttpGet("categories")]
    public async Task<IActionResult> Categories() =>
        Ok((await _events.GetCategoriesAsync()).Select(c => new { c.Id, c.Name }));

    /// <summary>Search published events (search text, category, dates, availability, paging).</summary>
    [HttpGet("events")]
    public async Task<IActionResult> Search([FromQuery] EventQuery q)
    {
        var res = await _events.SearchPublishedAsync(q);
        return Ok(new { total = res.Total, page = res.Page, totalPages = res.TotalPages, items = res.Items.Select(e => e.ToDto()) });
    }

    /// <summary>One event, plus what the current user may do with it.</summary>
    [HttpGet("events/{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var r = await _events.GetAsync(id, Actor);
        if (!r.Success) return Fail(r);
        var reg = Actor?.Role == RoleNames.Student ? await _regs.GetMyRegistrationAsync(Actor!.UserId, id) : null;
        return Ok(new
        {
            ev = r.Value!.ToDto(),
            ended = r.Value!.EndDate < _clock.Now,
            canManage = EventService.CanManage(Actor, r.Value),
            myRegistration = reg == null ? null : new { reg.Status, reg.RegisteredAt }
        });
    }

    [HttpPost("events/{id:int}/registration"), Authorize]
    public async Task<IActionResult> Register(int id)
    {
        var r = await _regs.RegisterAsync(Actor!, id);
        if (!r.Success) return Fail(r);
        var ev = await _events.GetAsync(id, Actor);
        return Ok(new { status = "Registered", remainingSeats = ev.Value!.RemainingSeats, message = r.Message });
    }

    [HttpDelete("events/{id:int}/registration"), Authorize]
    public async Task<IActionResult> Cancel(int id)
    {
        var r = await _regs.CancelAsync(Actor!, id);
        if (!r.Success) return Fail(r);
        var ev = await _events.GetAsync(id, Actor);
        return Ok(new { status = "Cancelled", remainingSeats = ev.Value!.RemainingSeats, message = r.Message });
    }

    [HttpGet("my-registrations"), Authorize(Roles = RoleNames.Student)]
    public async Task<IActionResult> Mine()
    {
        var list = await _regs.GetMyRegistrationsAsync(Actor!);
        return Ok(list.Select(x => new { x.EventId, status = x.Status.ToString(), x.RegisteredAt, x.CancelledAt, ev = x.Event!.ToDto(), ended = x.Event!.EndDate < _clock.Now }));
    }

    // ---- Organizer / admin ----
    [HttpGet("manage/events"), Authorize(Roles = RoleNames.Organizer + "," + RoleNames.Admin)]
    public async Task<IActionResult> Managed() =>
        Ok((await _events.ListManagedAsync(Actor!)).Select(e => e.ToDto()));

    [HttpPost("manage/events"), Authorize(Roles = RoleNames.Organizer + "," + RoleNames.Admin)]
    public async Task<IActionResult> Create(EventRequest req)
    {
        var r = await _events.CreateAsync(Actor!, req.ToInput());
        return r.Success ? Ok(new { id = r.Value!.Id, message = r.Message }) : Fail(r);
    }

    [HttpPut("manage/events/{id:int}"), Authorize(Roles = RoleNames.Organizer + "," + RoleNames.Admin)]
    public async Task<IActionResult> Update(int id, EventRequest req)
    {
        var r = await _events.UpdateAsync(Actor!, id, req.ToInput());
        return r.Success ? Ok(new { id, message = r.Message }) : Fail(r);
    }

    [HttpPost("manage/events/{id:int}/publish"), Authorize(Roles = RoleNames.Organizer + "," + RoleNames.Admin)]
    public async Task<IActionResult> Publish(int id)
    {
        var r = await _events.PublishAsync(Actor!, id);
        return r.Success ? Ok(new { message = r.Message }) : Fail(r);
    }

    [HttpPost("manage/events/{id:int}/cancel"), Authorize(Roles = RoleNames.Organizer + "," + RoleNames.Admin)]
    public async Task<IActionResult> CancelEvent(int id)
    {
        var r = await _events.CancelAsync(Actor!, id);
        return r.Success ? Ok(new { message = r.Message }) : Fail(r);
    }

    [HttpGet("manage/events/{id:int}/registrations"), Authorize(Roles = RoleNames.Organizer + "," + RoleNames.Admin)]
    public async Task<IActionResult> Registrations(int id)
    {
        var r = await _events.GetRegistrationsAsync(Actor!, id);
        if (!r.Success) return Fail(r);
        return Ok(r.Value!.Select(x => new { x.Id, student = x.Student!.FullName, email = x.Student.Email, status = x.Status.ToString(), x.RegisteredAt, x.CancelledAt }));
    }
}

public record RoleRequest(string? Role);
public record ActiveRequest(bool Active);
public record CategoryRequest(string? Name);

[ApiController, Route("api/admin"), Authorize(Roles = RoleNames.Admin)]
public class AdminApiController : ApiBase
{
    private readonly IAdminService _admin;
    public AdminApiController(IAdminService admin) => _admin = admin;

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var r = await _admin.GetDashboardAsync(Actor!);
        if (!r.Success) return Fail(r);
        var s = r.Value!;
        return Ok(new
        {
            s.TotalUsers, s.Students, s.Organizers, s.Admins, s.TotalEvents, s.DraftEvents, s.PublishedEvents, s.CancelledEvents,
            s.UpcomingEvents, s.ActiveRegistrations,
            topEvents = s.TopEvents.Select(x => new { title = x.Title, count = x.Count }),
            eventsByCategory = s.EventsByCategory.Select(x => new { category = x.Category, count = x.Count })
        });
    }

    [HttpGet("users")]
    public async Task<IActionResult> Users()
    {
        var r = await _admin.ListUsersAsync(Actor!);
        return r.Success ? Ok(r.Value!.Select(u => new { u.Id, u.FullName, u.Email, role = u.Role!.Name, u.IsActive, u.CreatedAt })) : Fail(r);
    }

    [HttpPut("users/{id:int}/active")]
    public async Task<IActionResult> SetActive(int id, ActiveRequest req)
    {
        var r = await _admin.SetUserActiveAsync(Actor!, id, req.Active);
        return r.Success ? Ok(new { message = r.Message }) : Fail(r);
    }

    [HttpPut("users/{id:int}/role")]
    public async Task<IActionResult> ChangeRole(int id, RoleRequest req)
    {
        var r = await _admin.ChangeUserRoleAsync(Actor!, id, req.Role ?? "");
        return r.Success ? Ok(new { message = r.Message }) : Fail(r);
    }

    [HttpPost("categories")]
    public async Task<IActionResult> AddCategory(CategoryRequest req)
    {
        var r = await _admin.AddCategoryAsync(Actor!, req.Name ?? "");
        return r.Success ? Ok(new { id = r.Value!.Id, message = r.Message }) : Fail(r);
    }
}

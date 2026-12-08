using CampusEvents.Core.Models;
using CampusEvents.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace CampusEvents.Web.Controllers;

/// <summary>The public side of events: the category list, the search and one event.</summary>
[Route("api")]
public class EventsController : ApiControllerBase
{
    private readonly EventService _events;
    private readonly RegistrationService _registrations;

    public EventsController(EventService events, RegistrationService registrations)
    {
        _events = events;
        _registrations = registrations;
    }

    [HttpGet("categories")]
    public async Task<IActionResult> Categories()
    {
        var categories = await _events.GetCategoriesAsync();
        return Ok(categories.Select(c => new { c.Id, c.Name }));
    }

    /// <summary>Search published events: text, category, dates, available only, paging.</summary>
    [HttpGet("events")]
    public async Task<IActionResult> Search([FromQuery] EventQuery query)
    {
        var result = await _events.SearchPublishedAsync(query);

        return Ok(new
        {
            total = result.Total,
            page = result.Page,
            totalPages = result.TotalPages,
            items = result.Items.Select(e => e.ToDto())
        });
    }

    /// <summary>One event, plus what the signed-in visitor may do with it.</summary>
    [HttpGet("events/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var actor = CurrentActor;
        var result = await _events.GetAsync(id, actor);
        if (!result.Success) return Fail(result);

        var ev = result.Value!;

        // Only a student has a registration to show.
        var myRegistration = actor?.Role == RoleNames.Student
            ? await _registrations.GetMyRegistrationAsync(actor.UserId, id)
            : null;

        return Ok(new
        {
            ev = ev.ToDto(),
            ended = ev.EndDate < DateTime.Now,
            canManage = EventService.CanManage(actor, ev),
            // Status is sent as text ("Registered"), because the page compares it with a string.
            myRegistration = myRegistration == null
                ? null
                : new { status = myRegistration.Status.ToString(), myRegistration.RegisteredAt }
        });
    }
}

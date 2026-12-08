using CampusEvents.Core.Models;
using CampusEvents.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusEvents.Web.Controllers;

/// <summary>
/// The organizer side: my events, create, edit, publish, cancel and the attendee list.
/// An admin may do all of it on any event.
/// </summary>
[Route("api/manage/events")]
[Authorize(Roles = RoleNames.Organizer + "," + RoleNames.Admin)]
public class ManageEventsController : ApiControllerBase
{
    private readonly EventService _events;

    public ManageEventsController(EventService events) => _events = events;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var events = await _events.ListManagedAsync(CurrentActor!);
        return Ok(events.Select(e => e.ToDto()));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] EventRequest? request)
    {
        var result = await _events.CreateAsync(CurrentActor!, request ?? new EventRequest());
        if (!result.Success) return Fail(result);

        return Ok(new { id = result.Value!.Id, message = result.Message });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] EventRequest? request)
    {
        var result = await _events.UpdateAsync(CurrentActor!, id, request ?? new EventRequest());
        if (!result.Success) return Fail(result);

        return Ok(new { id, message = result.Message });
    }

    [HttpPost("{id:int}/publish")]
    public async Task<IActionResult> Publish(int id)
    {
        var result = await _events.PublishAsync(CurrentActor!, id);
        return result.Success ? Ok(new { message = result.Message }) : Fail(result);
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _events.CancelAsync(CurrentActor!, id);
        return result.Success ? Ok(new { message = result.Message }) : Fail(result);
    }

    [HttpGet("{id:int}/registrations")]
    public async Task<IActionResult> Attendees(int id)
    {
        var result = await _events.GetAttendeesAsync(CurrentActor!, id);
        if (!result.Success) return Fail(result);

        return Ok(result.Value!.Select(r => new
        {
            r.Id,
            student = r.Student!.FullName,
            email = r.Student.Email,
            status = r.Status.ToString(),
            r.RegisteredAt,
            r.CancelledAt
        }));
    }
}

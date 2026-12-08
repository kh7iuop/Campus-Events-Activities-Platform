using CampusEvents.Core.Models;
using CampusEvents.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusEvents.Web.Controllers;

/// <summary>A student registering, cancelling, and the My registrations page.</summary>
[Route("api")]
public class RegistrationsController : ApiControllerBase
{
    private readonly RegistrationService _registrations;
    private readonly EventService _events;

    public RegistrationsController(RegistrationService registrations, EventService events)
    {
        _registrations = registrations;
        _events = events;
    }

    [HttpPost("events/{id:int}/registration")]
    [Authorize]
    public async Task<IActionResult> Register(int id)
    {
        var actor = CurrentActor!;
        var result = await _registrations.RegisterAsync(actor, id);
        if (!result.Success) return Fail(result);

        var ev = await _events.GetAsync(id, actor);
        return Ok(new
        {
            status = "Registered",
            remainingSeats = ev.Value!.RemainingSeats,
            message = result.Message
        });
    }

    [HttpDelete("events/{id:int}/registration")]
    [Authorize]
    public async Task<IActionResult> Cancel(int id)
    {
        var actor = CurrentActor!;
        var result = await _registrations.CancelAsync(actor, id);
        if (!result.Success) return Fail(result);

        var ev = await _events.GetAsync(id, actor);
        return Ok(new
        {
            status = "Cancelled",
            remainingSeats = ev.Value!.RemainingSeats,
            message = result.Message
        });
    }

    [HttpGet("my-registrations")]
    [Authorize(Roles = RoleNames.Student)]
    public async Task<IActionResult> Mine()
    {
        var registrations = await _registrations.GetMyRegistrationsAsync(CurrentActor!);

        return Ok(registrations.Select(r => new
        {
            r.EventId,
            status = r.Status.ToString(),
            r.RegisteredAt,
            r.CancelledAt,
            ev = r.Event!.ToDto(),
            ended = r.Event!.EndDate < DateTime.Now
        }));
    }
}

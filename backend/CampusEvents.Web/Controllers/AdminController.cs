using CampusEvents.Core.Models;
using CampusEvents.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusEvents.Web.Controllers;

/// <summary>Admin only: the dashboard numbers, the user list and the categories.</summary>
[Route("api/admin")]
[Authorize(Roles = RoleNames.Admin)]
public class AdminController : ApiControllerBase
{
    private readonly AdminService _admin;

    public AdminController(AdminService admin) => _admin = admin;

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var result = await _admin.GetDashboardAsync(CurrentActor!);
        if (!result.Success) return Fail(result);

        var stats = result.Value!;
        return Ok(new
        {
            stats.TotalUsers,
            stats.Students,
            stats.Organizers,
            stats.Admins,
            stats.TotalEvents,
            stats.DraftEvents,
            stats.PublishedEvents,
            stats.CancelledEvents,
            stats.UpcomingEvents,
            stats.ActiveRegistrations,
            topEvents = stats.TopEvents.Select(x => new { title = x.Title, count = x.Count }),
            eventsByCategory = stats.EventsByCategory.Select(x => new { category = x.Category, count = x.Count })
        });
    }

    [HttpGet("users")]
    public async Task<IActionResult> Users()
    {
        var result = await _admin.ListUsersAsync(CurrentActor!);
        if (!result.Success) return Fail(result);

        return Ok(result.Value!.Select(u => new
        {
            u.Id,
            u.FullName,
            u.Email,
            role = u.Role!.Name,
            u.IsActive,
            u.CreatedAt
        }));
    }

    [HttpPut("users/{id:int}/active")]
    public async Task<IActionResult> SetActive(int id, [FromBody] ActiveRequest? request)
    {
        var result = await _admin.SetUserActiveAsync(CurrentActor!, id, request?.Active ?? false);
        return result.Success ? Ok(new { message = result.Message }) : Fail(result);
    }

    [HttpPut("users/{id:int}/role")]
    public async Task<IActionResult> ChangeRole(int id, [FromBody] RoleRequest? request)
    {
        var result = await _admin.ChangeUserRoleAsync(CurrentActor!, id, request?.Role ?? "");
        return result.Success ? Ok(new { message = result.Message }) : Fail(result);
    }

    [HttpPost("categories")]
    public async Task<IActionResult> AddCategory([FromBody] CategoryRequest? request)
    {
        var result = await _admin.AddCategoryAsync(CurrentActor!, request?.Name ?? "");
        return result.Success ? Ok(new { id = result.Value!.Id, message = result.Message }) : Fail(result);
    }
}

using CampusEvents.Core.Models;
using CampusEvents.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace CampusEvents.Web.Controllers;

/// <summary>
/// The small base class the five controllers share. It does two things:
/// it gives them the signed-in user as an Actor, and it turns a ServiceResult
/// into the right HTTP answer (400 bad request, 403 forbidden, 404 not found, 409 conflict).
/// </summary>
public abstract class ApiControllerBase : Controller
{
    protected Actor? CurrentActor => Actor.FromPrincipal(User);

    protected IActionResult Fail(ServiceResult result) => result.Kind switch
    {
        ErrorKind.NotFound => NotFound(new ApiError(result.Message!)),
        ErrorKind.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new ApiError(result.Message!)),
        ErrorKind.Conflict => Conflict(new ApiError(result.Message!)),
        _ => BadRequest(new ApiError(result.Message!, result.FieldErrors.Count > 0 ? result.FieldErrors : null))
    };
}

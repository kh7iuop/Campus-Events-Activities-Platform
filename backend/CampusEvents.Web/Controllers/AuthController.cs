using System.Security.Claims;
using CampusEvents.Core.Models;
using CampusEvents.Core.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace CampusEvents.Web.Controllers;

/// <summary>Sign up, log in, log out, and "who am I" (every page asks this when it loads).</summary>
[Route("api/auth")]
public class AuthController : ApiControllerBase
{
    private readonly AuthService _auth;

    public AuthController(AuthService auth) => _auth = auth;

    [HttpGet("me")]
    public IActionResult Me()
    {
        var actor = CurrentActor;
        if (actor == null) return Ok(new { signedIn = false });

        return Ok(new
        {
            signedIn = true,
            id = actor.UserId,
            role = actor.Role,
            name = User.FindFirstValue(ClaimTypes.Name),
            email = User.FindFirstValue(ClaimTypes.Email)
        });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest? request)
    {
        var result = await _auth.LoginAsync(request?.Email ?? "", request?.Password ?? "");
        if (!result.Success) return Fail(result);

        var user = result.Value!;
        await SignInAsync(user);
        return Ok(new UserDto(user.Id, user.FullName, user.Email, user.Role!.Name));
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest? request)
    {
        var result = await _auth.RegisterAsync(
            request?.FullName ?? "", request?.Email ?? "", request?.Password ?? "", request?.AccountType);
        if (!result.Success) return Fail(result);

        var user = result.Value!;
        await SignInAsync(user);
        return Ok(new UserDto(user.Id, user.FullName, user.Email, user.Role!.Name));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok(new { signedIn = false });
    }

    /// <summary>Puts the id, the name, the email and the role in the login cookie.</summary>
    private async Task SignInAsync(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role!.Name)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    }
}

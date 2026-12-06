using System.Net.Mail;
using CampusEvents.Web.Data;
using CampusEvents.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Web.Services;

public interface IAuthService
{
    Task<ServiceResult<User>> RegisterAsync(string fullName, string email, string password, string? requestedRole = null);
    Task<ServiceResult<User>> LoginAsync(string email, string password);
}

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;
    private readonly PasswordHasher<User> _hasher = new();

    public AuthService(AppDbContext db, IClock clock) { _db = db; _clock = clock; }

    public async Task<ServiceResult<User>> RegisterAsync(string fullName, string email, string password, string? requestedRole = null)
    {
        var errors = new Dictionary<string, string>();
        fullName = (fullName ?? "").Trim();
        email = (email ?? "").Trim().ToLowerInvariant();
        if (fullName.Length < 3) errors["FullName"] = "Full name must be at least 3 characters.";
        if (!IsValidEmail(email)) errors["Email"] = "Enter a valid email address.";
        if (!IsStrongPassword(password)) errors["Password"] = "Password must be 8+ characters with a letter and a digit.";
        if (errors.Count > 0) return ServiceResult<User>.Invalid(errors);

        if (await _db.Users.AnyAsync(u => u.Email == email))
            return ServiceResult<User>.Fail(ErrorKind.Conflict, "An account with this email already exists.");

        // Public sign-up may only create Student or Organizer accounts. Admin is never self-service.
        var roleName = requestedRole == RoleNames.Organizer ? RoleNames.Organizer : RoleNames.Student;
        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == roleName);
        if (role == null) return ServiceResult<User>.Fail(ErrorKind.NotFound, "Role not configured.");

        var user = new User { FullName = fullName, Email = email, RoleId = role.Id, Role = role, CreatedAt = _clock.Now };
        user.PasswordHash = _hasher.HashPassword(user, password);
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return ServiceResult<User>.Ok(user, "Account created.");
    }

    public async Task<ServiceResult<User>> LoginAsync(string email, string password)
    {
        email = (email ?? "").Trim().ToLowerInvariant();
        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Email == email);
        // Same message for unknown email and wrong password: do not leak which accounts exist.
        const string bad = "Invalid email or password.";
        if (user == null) return ServiceResult<User>.Fail(ErrorKind.Validation, bad);
        if (!user.IsActive) return ServiceResult<User>.Fail(ErrorKind.Forbidden, "This account has been deactivated.");
        var res = _hasher.VerifyHashedPassword(user, user.PasswordHash, password ?? "");
        if (res == PasswordVerificationResult.Failed) return ServiceResult<User>.Fail(ErrorKind.Validation, bad);
        return ServiceResult<User>.Ok(user);
    }

    public static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        try { var a = new MailAddress(email); return a.Address == email && email.Contains('.'); }
        catch { return false; }
    }

    public static bool IsStrongPassword(string? p) =>
        !string.IsNullOrEmpty(p) && p.Length >= 8 && p.Any(char.IsLetter) && p.Any(char.IsDigit);
}

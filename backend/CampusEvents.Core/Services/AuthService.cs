using System.Net.Mail;
using CampusEvents.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Core.Services;

/// <summary>Sign up and log in. Passwords are hashed with ASP.NET Core's PasswordHasher.</summary>
public class AuthService
{
    private readonly DbContext _db;

    public AuthService(DbContext db) => _db = db;

    // The tables this service uses, under short names, so the queries below stay readable.
    private DbSet<User> Users => _db.Set<User>();
    private DbSet<Role> Roles => _db.Set<Role>();

    public async Task<ServiceResult<User>> RegisterAsync(string fullName, string email, string password, string? accountType)
    {
        var errors = new Dictionary<string, string>();
        fullName = (fullName ?? "").Trim();
        email = (email ?? "").Trim().ToLowerInvariant();

        if (fullName.Length < 3) errors["FullName"] = "Full name must be at least 3 characters.";
        if (!IsValidEmail(email)) errors["Email"] = "Enter a valid email address.";
        if (!IsStrongPassword(password)) errors["Password"] = "Password must be 8+ characters with a letter and a digit.";
        if (errors.Count > 0) return ServiceResult<User>.Invalid(errors);

        if (await Users.AnyAsync(u => u.Email == email))
            return ServiceResult<User>.Fail(ErrorKind.Conflict, "An account with this email already exists.");

        // Sign-up may only create Student or Organizer accounts. Admin is never self-service.
        var roleName = accountType == RoleNames.Organizer ? RoleNames.Organizer : RoleNames.Student;
        var role = await Roles.FirstOrDefaultAsync(r => r.Name == roleName);
        if (role == null) return ServiceResult<User>.Fail(ErrorKind.NotFound, "Role not configured.");

        var user = new User
        {
            FullName = fullName,
            Email = email,
            RoleId = role.Id,
            Role = role,
            CreatedAt = DateTime.Now
        };
        user.PasswordHash = Passwords.Hash(user, password);

        Users.Add(user);
        await _db.SaveChangesAsync();

        return ServiceResult<User>.Ok(user, "Account created.");
    }

    public async Task<ServiceResult<User>> LoginAsync(string email, string password)
    {
        email = (email ?? "").Trim().ToLowerInvariant();
        var user = await Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Email == email);

        // The same message for an unknown email and a wrong password: do not tell anyone which accounts exist.
        const string wrongCredentials = "Invalid email or password.";

        if (user == null) return ServiceResult<User>.Fail(ErrorKind.Validation, wrongCredentials);
        if (!user.IsActive) return ServiceResult<User>.Fail(ErrorKind.Forbidden, "This account has been deactivated.");

        if (!Passwords.Verify(user, user.PasswordHash, password ?? ""))
            return ServiceResult<User>.Fail(ErrorKind.Validation, wrongCredentials);

        return ServiceResult<User>.Ok(user);
    }

    public static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        try
        {
            var address = new MailAddress(email);
            return address.Address == email && email.Contains('.');
        }
        catch
        {
            return false;
        }
    }

    public static bool IsStrongPassword(string? password) =>
        !string.IsNullOrEmpty(password) && password.Length >= 8 && password.Any(char.IsLetter) && password.Any(char.IsDigit);
}

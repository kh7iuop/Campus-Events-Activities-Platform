using CampusEvents.Core.Models;
using Microsoft.AspNetCore.Identity;

namespace CampusEvents.Core.Services;

/// <summary>
/// Password hashing in one place. Sign-up and the admin account created at startup use the
/// same code, and the hashing itself is ASP.NET Core's PasswordHasher (PBKDF2, random salt),
/// so the project never stores or compares a plain password.
/// </summary>
public static class Passwords
{
    private static readonly PasswordHasher<User> Hasher = new();

    public static string Hash(User user, string password) => Hasher.HashPassword(user, password);

    public static bool Verify(User user, string hash, string password) =>
        Hasher.VerifyHashedPassword(user, hash, password) != PasswordVerificationResult.Failed;
}

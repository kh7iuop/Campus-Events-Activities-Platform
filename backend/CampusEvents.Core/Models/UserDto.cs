namespace CampusEvents.Core.Models;

/// <summary>The answer to a successful login or sign-up.</summary>
public record UserDto(int Id, string FullName, string Email, string Role);

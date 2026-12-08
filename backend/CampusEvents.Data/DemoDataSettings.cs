namespace CampusEvents.Data;

/// <summary>
/// The demo data settings, read from the DemoData section of appsettings.json by the Web
/// project and handed to <see cref="DbInitializer"/>. Data does not read configuration itself.
/// </summary>
public record DemoDataSettings(
    bool Enabled,
    string? AdminEmail,
    string? AdminPassword,
    string? OrganizerEmail,
    string? OrganizerPassword);

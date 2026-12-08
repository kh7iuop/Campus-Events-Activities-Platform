namespace CampusEvents.Core.Models;

/// <summary>Draft = not visible to students yet. Cancelled = closed by its organizer or an admin.</summary>
public enum EventStatus { Draft = 0, Published = 1, Cancelled = 2 }

/// <summary>A registration stays in the table after a cancel, with this status.</summary>
public enum RegistrationStatus { Registered = 0, Cancelled = 1 }

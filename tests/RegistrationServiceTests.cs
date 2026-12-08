using CampusEvents.Core.Models;
using CampusEvents.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Tests;

/// <summary>The rules of registering for an event and cancelling.</summary>
public class RegistrationServiceTests
{
    [Fact]
    public async Task Student_Can_Register_When_Seats_Are_Left()
    {
        using var test = new TestDb();
        var student = test.AddUser("Salma Ali", "salma@campus.test", RoleNames.Student);
        var ev = test.AddEvent(capacity: 10);
        var service = new RegistrationService(test.Db);

        var result = await service.RegisterAsync(new Actor(student.Id, RoleNames.Student), ev.Id);

        Assert.True(result.Success);
        Assert.Equal("You are registered. See you there!", result.Message);
        Assert.Equal(1, test.Db.EventRegistrations.Count());
    }

    [Fact]
    public async Task Register_Is_Rejected_When_Event_Is_Full()
    {
        using var test = new TestDb();
        var first = test.AddUser("Salma Ali", "salma@campus.test", RoleNames.Student);
        var second = test.AddUser("Omar Adel", "omar@campus.test", RoleNames.Student);
        var ev = test.AddEvent(capacity: 1);
        var service = new RegistrationService(test.Db);

        await service.RegisterAsync(new Actor(first.Id, RoleNames.Student), ev.Id);
        var result = await service.RegisterAsync(new Actor(second.Id, RoleNames.Student), ev.Id);

        Assert.False(result.Success);
        Assert.Equal("This event is full.", result.Message);
    }

    [Fact]
    public async Task Register_Is_Rejected_When_Student_Is_Already_Registered()
    {
        using var test = new TestDb();
        var student = test.AddUser("Salma Ali", "salma@campus.test", RoleNames.Student);
        var ev = test.AddEvent(capacity: 10);
        var service = new RegistrationService(test.Db);

        await service.RegisterAsync(new Actor(student.Id, RoleNames.Student), ev.Id);
        var result = await service.RegisterAsync(new Actor(student.Id, RoleNames.Student), ev.Id);

        Assert.False(result.Success);
        Assert.Equal("You are already registered for this event.", result.Message);
    }

    [Fact]
    public async Task Cancel_Frees_A_Seat()
    {
        using var test = new TestDb();
        var student = test.AddUser("Salma Ali", "salma@campus.test", RoleNames.Student);
        var ev = test.AddEvent(capacity: 1);
        var service = new RegistrationService(test.Db);

        await service.RegisterAsync(new Actor(student.Id, RoleNames.Student), ev.Id);
        var result = await service.CancelAsync(new Actor(student.Id, RoleNames.Student), ev.Id);

        Assert.True(result.Success);

        var eventAfterCancel = test.Db.Events.Include(e => e.Registrations).Single(e => e.Id == ev.Id);
        Assert.Equal(0, eventAfterCancel.ActiveRegistrations);
        Assert.Equal(1, eventAfterCancel.RemainingSeats);
    }

    [Fact]
    public async Task Register_Is_Rejected_When_Event_Is_Not_Published()
    {
        using var test = new TestDb();
        var student = test.AddUser("Salma Ali", "salma@campus.test", RoleNames.Student);
        var draft = test.AddEvent(status: EventStatus.Draft);
        var service = new RegistrationService(test.Db);

        var result = await service.RegisterAsync(new Actor(student.Id, RoleNames.Student), draft.Id);

        Assert.False(result.Success);
        Assert.Equal("Event not found.", result.Message);
    }

    [Fact]
    public async Task Register_Is_Rejected_When_Event_Has_Already_Started()
    {
        using var test = new TestDb();
        var student = test.AddUser("Salma Ali", "salma@campus.test", RoleNames.Student);
        var past = test.AddEvent(start: DateTime.Now.AddDays(-2), end: DateTime.Now.AddDays(-2).AddHours(2));
        var service = new RegistrationService(test.Db);

        var result = await service.RegisterAsync(new Actor(student.Id, RoleNames.Student), past.Id);

        Assert.False(result.Success);
        Assert.Equal("This event has already ended.", result.Message);
    }

    [Fact]
    public async Task Organizer_Cannot_Register_For_An_Event()
    {
        using var test = new TestDb();
        var organizer = test.AddUser("Nour Hassan", "nour@campus.test", RoleNames.Organizer);
        var ev = test.AddEvent(capacity: 10);
        var service = new RegistrationService(test.Db);

        var result = await service.RegisterAsync(new Actor(organizer.Id, RoleNames.Organizer), ev.Id);

        Assert.False(result.Success);
        Assert.Equal("Only students can register for events.", result.Message);
    }

    [Fact]
    public async Task Register_Is_Rejected_When_Event_Does_Not_Exist()
    {
        using var test = new TestDb();
        var student = test.AddUser("Salma Ali", "salma@campus.test", RoleNames.Student);
        var service = new RegistrationService(test.Db);

        var result = await service.RegisterAsync(new Actor(student.Id, RoleNames.Student), eventId: 999);

        Assert.False(result.Success);
        Assert.Equal("Event not found.", result.Message);
    }

    [Fact]
    public async Task Register_Is_Rejected_When_Event_Is_Cancelled()
    {
        using var test = new TestDb();
        var student = test.AddUser("Nour Hassan", "nour@campus.test", RoleNames.Student);
        var ev = test.AddEvent(capacity: 10, status: EventStatus.Cancelled);
        var service = new RegistrationService(test.Db);

        var result = await service.RegisterAsync(new Actor(student.Id, RoleNames.Student), ev.Id);

        Assert.False(result.Success);
        Assert.Equal("This event was cancelled, so registration is closed.", result.Message);
        Assert.Equal(0, test.Db.EventRegistrations.Count());
    }
}

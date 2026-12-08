using CampusEvents.Core.Models;
using CampusEvents.Core.Services;

namespace CampusEvents.Tests;

/// <summary>The rules of creating and editing an event.</summary>
public class EventServiceTests
{
    [Fact]
    public async Task New_Event_Is_Saved_As_A_Draft()
    {
        using var test = new TestDb();
        var organizer = test.AddUser("Nour Hassan", "nour@campus.test", RoleNames.Organizer);
        var service = new EventService(test.Db);

        var result = await service.CreateAsync(new Actor(organizer.Id, RoleNames.Organizer), new EventRequest
        {
            Title = "Robotics day",
            Description = "Build a small robot",
            Venue = "Hall B",
            StartDate = DateTime.Now.AddDays(10),
            EndDate = DateTime.Now.AddDays(10).AddHours(3),
            Capacity = 40,
            CategoryId = test.Db.Categories.First().Id
        });

        Assert.True(result.Success);
        Assert.Equal(EventStatus.Draft, result.Value!.Status);
    }

    [Fact]
    public async Task Event_Is_Rejected_When_End_Date_Is_Before_Start_Date()
    {
        using var test = new TestDb();
        var organizer = test.AddUser("Nour Hassan", "nour@campus.test", RoleNames.Organizer);
        var service = new EventService(test.Db);

        var result = await service.CreateAsync(new Actor(organizer.Id, RoleNames.Organizer), new EventRequest
        {
            Title = "Robotics day",
            Description = "Build a small robot",
            Venue = "Hall B",
            StartDate = DateTime.Now.AddDays(10),
            EndDate = DateTime.Now.AddDays(9),
            Capacity = 40,
            CategoryId = test.Db.Categories.First().Id
        });

        Assert.False(result.Success);
        Assert.Equal("End date cannot be before the start date.", result.FieldErrors["EndDate"]);
    }

    [Fact]
    public async Task Organizer_Cannot_Edit_An_Event_They_Do_Not_Own()
    {
        using var test = new TestDb();
        var owner = test.AddUser("Nour Hassan", "nour@campus.test", RoleNames.Organizer);
        var other = test.AddUser("Omar Adel", "omar@campus.test", RoleNames.Organizer);
        var ev = test.AddEvent(organizerId: owner.Id);
        var service = new EventService(test.Db);

        var result = await service.UpdateAsync(new Actor(other.Id, RoleNames.Organizer), ev.Id, new EventRequest
        {
            Title = "Changed title",
            Description = "Changed",
            Venue = "Hall B",
            StartDate = DateTime.Now.AddDays(10),
            EndDate = DateTime.Now.AddDays(10).AddHours(2),
            Capacity = 20,
            CategoryId = test.Db.Categories.First().Id
        });

        Assert.False(result.Success);
        Assert.Equal("Only the event owner or an admin can edit this event.", result.Message);
    }

    [Fact]
    public async Task Admin_Cannot_Deactivate_Their_Own_Account()
    {
        using var test = new TestDb();
        var admin = test.AddUser("Maha Ashraf", "maha@campus.test", RoleNames.Admin);
        var service = new AdminService(test.Db);

        var result = await service.SetUserActiveAsync(new Actor(admin.Id, RoleNames.Admin), admin.Id, false);

        Assert.False(result.Success);
        Assert.Equal("You cannot deactivate your own account.", result.Message);
    }
}

using Microsoft.EntityFrameworkCore;
using CampusEvents.Web.Models;
using CampusEvents.Web.Services;
using Xunit;

namespace CampusEvents.Tests;

public class RegistrationServiceTests : TestBase
{
    private RegistrationService Svc => new(Db, Clock);

    [Fact]
    public async Task Register_Succeeds_AndReducesRemainingSeats()
    {
        var ev = NewEvent(capacity: 2);
        var r = await Svc.RegisterAsync(AsStu1, ev.Id);
        Assert.True(r.Success);
        Assert.Equal(RegistrationStatus.Registered, r.Value!.Status);
        Db.ChangeTracker.Clear();
        Assert.Equal(1, Db.Events.Include(e => e.Registrations).First(e => e.Id == ev.Id).RemainingSeats);
    }

    [Fact]
    public async Task Register_Twice_IsRejectedAsDuplicate()
    {
        var ev = NewEvent();
        await Svc.RegisterAsync(AsStu1, ev.Id);
        var second = await Svc.RegisterAsync(AsStu1, ev.Id);
        Assert.Equal(ErrorKind.Conflict, second.Kind);
        Assert.Contains("already registered", second.Message);
        Assert.Equal(1, Db.EventRegistrations.Count());
    }

    [Fact]
    public async Task Register_WhenFull_IsBlocked()
    {
        var ev = NewEvent(capacity: 1);
        await Svc.RegisterAsync(AsStu1, ev.Id);
        var r = await Svc.RegisterAsync(AsStu2, ev.Id);
        Assert.Equal(ErrorKind.Conflict, r.Kind);
        Assert.Contains("full", r.Message);
    }

    [Fact]
    public async Task Register_ForCancelledEvent_IsBlocked()
    {
        var ev = NewEvent(EventStatus.Cancelled);
        var r = await Svc.RegisterAsync(AsStu1, ev.Id);
        Assert.Equal(ErrorKind.Conflict, r.Kind);
        Assert.Contains("cancelled", r.Message);
    }

    [Fact]
    public async Task Register_ForEndedEvent_IsBlocked()
    {
        var ev = NewEvent(startDays: -2);
        var r = await Svc.RegisterAsync(AsStu1, ev.Id);
        Assert.Equal(ErrorKind.Conflict, r.Kind);
        Assert.Contains("ended", r.Message);
    }

    [Fact]
    public async Task Register_ForDraftEvent_LooksLikeNotFound()
    {
        var ev = NewEvent(EventStatus.Draft);
        Assert.Equal(ErrorKind.NotFound, (await Svc.RegisterAsync(AsStu1, ev.Id)).Kind);
    }

    [Fact]
    public async Task Register_MissingEvent_IsNotFound() =>
        Assert.Equal(ErrorKind.NotFound, (await Svc.RegisterAsync(AsStu1, 9999)).Kind);

    [Theory]
    [InlineData("Organizer")]
    [InlineData("Admin")]
    public async Task Register_NonStudentRoles_AreForbidden(string role)
    {
        var ev = NewEvent();
        var r = await Svc.RegisterAsync(new Actor(Org2.Id, role), ev.Id);
        Assert.Equal(ErrorKind.Forbidden, r.Kind);
    }

    [Fact]
    public async Task Cancel_FreesTheSeat_AndAllowsReRegistrationWithoutDuplicateRow()
    {
        var ev = NewEvent(capacity: 1);
        await Svc.RegisterAsync(AsStu1, ev.Id);
        var c = await Svc.CancelAsync(AsStu1, ev.Id);
        Assert.True(c.Success);
        Assert.True((await Svc.RegisterAsync(AsStu2, ev.Id)).Success);   // seat was freed
        await Svc.CancelAsync(AsStu2, ev.Id);
        Assert.True((await Svc.RegisterAsync(AsStu1, ev.Id)).Success);   // comes back
        Assert.Equal(2, Db.EventRegistrations.Count());                   // still one row per student
    }

    [Fact]
    public async Task Cancel_WithoutRegistration_IsNotFound() =>
        Assert.Equal(ErrorKind.NotFound, (await Svc.CancelAsync(AsStu1, NewEvent().Id)).Kind);

    [Fact]
    public async Task Cancel_Twice_SecondIsNotFound()
    {
        var ev = NewEvent();
        await Svc.RegisterAsync(AsStu1, ev.Id);
        await Svc.CancelAsync(AsStu1, ev.Id);
        Assert.Equal(ErrorKind.NotFound, (await Svc.CancelAsync(AsStu1, ev.Id)).Kind);
    }

    [Fact]
    public async Task Cancel_AfterEventEnded_IsBlocked()
    {
        var ev = NewEvent();
        await Svc.RegisterAsync(AsStu1, ev.Id);
        Clock.Now = Clock.Now.AddDays(10);
        Assert.Equal(ErrorKind.Conflict, (await Svc.CancelAsync(AsStu1, ev.Id)).Kind);
    }

    [Fact]
    public async Task Student_CannotCancelSomeoneElsesRegistration()
    {
        var ev = NewEvent();
        await Svc.RegisterAsync(AsStu1, ev.Id);
        var r = await Svc.CancelAsync(AsStu2, ev.Id);   // Stu2 has no registration of their own
        Assert.False(r.Success);
        Assert.Equal(RegistrationStatus.Registered, Db.EventRegistrations.Single().Status);
    }

    [Fact]
    public async Task MyRegistrations_ReturnsOnlyOwnRows()
    {
        var ev = NewEvent(capacity: 5);
        await Svc.RegisterAsync(AsStu1, ev.Id); await Svc.RegisterAsync(AsStu2, ev.Id);
        var mine = await Svc.GetMyRegistrationsAsync(AsStu1);
        Assert.Single(mine);
        Assert.Equal(Stu1.Id, mine[0].StudentId);
    }

    [Fact]
    public void UniqueIndex_PreventsDuplicateRowsAtDatabaseLevel()
    {
        var ev = NewEvent();
        Db.EventRegistrations.Add(new EventRegistration { EventId = ev.Id, StudentId = Stu1.Id, RegisteredAt = Clock.Now });
        Db.SaveChanges();
        Db.EventRegistrations.Add(new EventRegistration { EventId = ev.Id, StudentId = Stu1.Id, RegisteredAt = Clock.Now });
        Assert.Throws<Microsoft.EntityFrameworkCore.DbUpdateException>(() => Db.SaveChanges());
    }
}

using CampusEvents.Web.Models;
using CampusEvents.Web.Services;
using Xunit;

namespace CampusEvents.Tests;

public class EventServiceTests : TestBase
{
    private EventService Svc => new(Db, Clock);

    // ---- Create / validation ----
    [Fact]
    public async Task Create_ValidInput_CreatesDraftOwnedByOrganizer()
    {
        var r = await Svc.CreateAsync(AsOrg1, ValidInput());
        Assert.True(r.Success);
        Assert.Equal(EventStatus.Draft, r.Value!.Status);
        Assert.Equal(Org1.Id, r.Value.OrganizerId);
    }

    [Theory]
    [InlineData("Title")] [InlineData("Description")] [InlineData("Venue")]
    public async Task Create_MissingRequiredField_ReturnsFieldError(string field)
    {
        var i = ValidInput();
        typeof(EventInput).GetProperty(field)!.SetValue(i, "   ");
        var r = await Svc.CreateAsync(AsOrg1, i);
        Assert.Equal(ErrorKind.Validation, r.Kind);
        Assert.True(r.FieldErrors.ContainsKey(field));
        Assert.Empty(Db.Events);
    }

    [Fact]
    public async Task Create_MissingDate_ReturnsFieldError()
    {
        var i = ValidInput(); i.StartDate = default;
        var r = await Svc.CreateAsync(AsOrg1, i);
        Assert.True(r.FieldErrors.ContainsKey("StartDate"));
    }

    [Fact]
    public async Task Create_StartInThePast_IsRejected()
    {
        var i = ValidInput(); i.StartDate = Clock.Now.AddDays(-1); i.EndDate = Clock.Now.AddDays(1);
        Assert.True((await Svc.CreateAsync(AsOrg1, i)).FieldErrors.ContainsKey("StartDate"));
    }

    [Fact]
    public async Task Create_EndBeforeStart_IsRejected()
    {
        var i = ValidInput(); i.EndDate = i.StartDate.AddHours(-1);
        Assert.True((await Svc.CreateAsync(AsOrg1, i)).FieldErrors.ContainsKey("EndDate"));
    }

    [Theory] [InlineData(0)] [InlineData(-5)]
    public async Task Create_NonPositiveCapacity_IsRejected(int cap)
    {
        var i = ValidInput(); i.Capacity = cap;
        Assert.True((await Svc.CreateAsync(AsOrg1, i)).FieldErrors.ContainsKey("Capacity"));
    }

    [Fact]
    public async Task Create_UnknownCategory_IsRejected()
    {
        var i = ValidInput(); i.CategoryId = 999;
        Assert.True((await Svc.CreateAsync(AsOrg1, i)).FieldErrors.ContainsKey("CategoryId"));
    }

    [Fact]
    public async Task Create_AsStudent_IsForbidden() =>
        Assert.Equal(ErrorKind.Forbidden, (await Svc.CreateAsync(AsStu1, ValidInput())).Kind);

    // ---- Ownership rules ----
    [Fact]
    public async Task Update_ByOwner_Succeeds()
    {
        var ev = NewEvent();
        var i = ValidInput(); i.Title = "Renamed";
        var r = await Svc.UpdateAsync(AsOrg1, ev.Id, i);
        Assert.True(r.Success);
        Assert.Equal("Renamed", Db.Events.Find(ev.Id)!.Title);
    }

    [Fact]
    public async Task Update_ByAdmin_Succeeds() =>
        Assert.True((await Svc.UpdateAsync(AsAdmin, NewEvent().Id, ValidInput())).Success);

    [Fact]
    public async Task Update_ByAnotherOrganizer_IsForbidden_AndDataUnchanged()
    {
        var ev = NewEvent();
        var i = ValidInput(); i.Title = "Hacked";
        var r = await Svc.UpdateAsync(AsOrg2, ev.Id, i);
        Assert.Equal(ErrorKind.Forbidden, r.Kind);
        Assert.Equal("Test Event", Db.Events.Find(ev.Id)!.Title);
    }

    [Fact]
    public async Task Update_ByStudent_IsForbidden() =>
        Assert.Equal(ErrorKind.Forbidden, (await Svc.UpdateAsync(AsStu1, NewEvent().Id, ValidInput())).Kind);

    [Fact]
    public async Task Update_CancelledEvent_IsConflict() =>
        Assert.Equal(ErrorKind.Conflict, (await Svc.UpdateAsync(AsOrg1, NewEvent(EventStatus.Cancelled).Id, ValidInput())).Kind);

    [Fact]
    public async Task Update_MissingEvent_IsNotFound() =>
        Assert.Equal(ErrorKind.NotFound, (await Svc.UpdateAsync(AsOrg1, 404, ValidInput())).Kind);

    [Fact]
    public async Task Update_CapacityBelowCurrentRegistrations_IsRejected()
    {
        var ev = NewEvent(capacity: 5);
        var regs = new RegistrationService(Db, Clock);
        await regs.RegisterAsync(AsStu1, ev.Id); await regs.RegisterAsync(AsStu2, ev.Id);
        var i = ValidInput(); i.Capacity = 1;
        var r = await Svc.UpdateAsync(AsOrg1, ev.Id, i);
        Assert.True(r.FieldErrors.ContainsKey("Capacity"));
    }

    // ---- Publish / cancel ----
    [Fact]
    public async Task Publish_Draft_ByOwner_Succeeds()
    {
        var ev = NewEvent(EventStatus.Draft);
        Assert.True((await Svc.PublishAsync(AsOrg1, ev.Id)).Success);
        Assert.Equal(EventStatus.Published, Db.Events.Find(ev.Id)!.Status);
    }

    [Fact] public async Task Publish_ByOtherOrganizer_IsForbidden() =>
        Assert.Equal(ErrorKind.Forbidden, (await Svc.PublishAsync(AsOrg2, NewEvent(EventStatus.Draft).Id)).Kind);
    [Fact] public async Task Publish_CancelledEvent_IsConflict() =>
        Assert.Equal(ErrorKind.Conflict, (await Svc.PublishAsync(AsOrg1, NewEvent(EventStatus.Cancelled).Id)).Kind);
    [Fact] public async Task Publish_AlreadyPublished_IsConflict() =>
        Assert.Equal(ErrorKind.Conflict, (await Svc.PublishAsync(AsOrg1, NewEvent().Id)).Kind);
    [Fact] public async Task Publish_EndedEvent_IsConflict() =>
        Assert.Equal(ErrorKind.Conflict, (await Svc.PublishAsync(AsOrg1, NewEvent(EventStatus.Draft, startDays: -3).Id)).Kind);

    [Fact]
    public async Task Cancel_ByOwner_SetsCancelled_AndBlocksNewRegistrations()
    {
        var ev = NewEvent();
        Assert.True((await Svc.CancelAsync(AsOrg1, ev.Id)).Success);
        var reg = await new RegistrationService(Db, Clock).RegisterAsync(AsStu1, ev.Id);
        Assert.Equal(ErrorKind.Conflict, reg.Kind);
    }

    [Fact] public async Task Cancel_ByAdmin_Succeeds() => Assert.True((await Svc.CancelAsync(AsAdmin, NewEvent().Id)).Success);
    [Fact] public async Task Cancel_ByOtherOrganizer_IsForbidden() => Assert.Equal(ErrorKind.Forbidden, (await Svc.CancelAsync(AsOrg2, NewEvent().Id)).Kind);
    [Fact] public async Task Cancel_Twice_IsConflict()
    {
        var ev = NewEvent(); await Svc.CancelAsync(AsOrg1, ev.Id);
        Assert.Equal(ErrorKind.Conflict, (await Svc.CancelAsync(AsOrg1, ev.Id)).Kind);
    }

    // ---- Visibility ----
    [Fact]
    public async Task Get_Draft_HiddenFromStudentsAndAnonymous_VisibleToOwnerAndAdmin()
    {
        var ev = NewEvent(EventStatus.Draft);
        Assert.Equal(ErrorKind.NotFound, (await Svc.GetAsync(ev.Id, null)).Kind);
        Assert.Equal(ErrorKind.NotFound, (await Svc.GetAsync(ev.Id, AsStu1)).Kind);
        Assert.Equal(ErrorKind.NotFound, (await Svc.GetAsync(ev.Id, AsOrg2)).Kind);
        Assert.True((await Svc.GetAsync(ev.Id, AsOrg1)).Success);
        Assert.True((await Svc.GetAsync(ev.Id, AsAdmin)).Success);
    }

    [Fact]
    public async Task ListManaged_OrganizerSeesOnlyOwn_AdminSeesAll()
    {
        NewEvent(owner: Org1); NewEvent(owner: Org2);
        Assert.Single(await Svc.ListManagedAsync(AsOrg1));
        Assert.Equal(2, (await Svc.ListManagedAsync(AsAdmin)).Count);
    }

    [Fact]
    public async Task GetRegistrations_OnlyOwnerOrAdmin()
    {
        var ev = NewEvent();
        await new RegistrationService(Db, Clock).RegisterAsync(AsStu1, ev.Id);
        Assert.Single((await Svc.GetRegistrationsAsync(AsOrg1, ev.Id)).Value!);
        Assert.Single((await Svc.GetRegistrationsAsync(AsAdmin, ev.Id)).Value!);
        Assert.Equal(ErrorKind.Forbidden, (await Svc.GetRegistrationsAsync(AsOrg2, ev.Id)).Kind);
        Assert.Equal(ErrorKind.Forbidden, (await Svc.GetRegistrationsAsync(AsStu1, ev.Id)).Kind);
    }

    // ---- Search / filter ----
    [Fact]
    public async Task Search_ReturnsOnlyPublishedEvents()
    {
        NewEvent(EventStatus.Published); NewEvent(EventStatus.Draft); NewEvent(EventStatus.Cancelled);
        Assert.Equal(1, (await Svc.SearchPublishedAsync(new EventQuery())).Total);
    }

    [Fact]
    public async Task Search_ByText_MatchesTitleDescriptionOrVenue()
    {
        var a = NewEvent(); a.Title = "Python Bootcamp"; var b = NewEvent(); b.Venue = "Python Lab"; NewEvent(); Db.SaveChanges();
        Assert.Equal(2, (await Svc.SearchPublishedAsync(new EventQuery { Search = "python" })).Total);
    }

    [Fact]
    public async Task Search_ByCategory_AndDateRange()
    {
        var other = new Category { Name = "Sports" }; Db.Categories.Add(other); Db.SaveChanges();
        var near = NewEvent(startDays: 2); var far = NewEvent(startDays: 20); far.CategoryId = other.Id; Db.SaveChanges();
        Assert.Single((await Svc.SearchPublishedAsync(new EventQuery { CategoryId = other.Id })).Items);
        var range = await Svc.SearchPublishedAsync(new EventQuery { From = Clock.Now.AddDays(1), To = Clock.Now.AddDays(5) });
        Assert.Equal(near.Id, Assert.Single(range.Items).Id);
    }

    [Fact]
    public async Task Search_AvailableOnly_HidesFullAndEndedEvents()
    {
        var open = NewEvent(capacity: 3); var full = NewEvent(capacity: 1); NewEvent(startDays: -4);
        await new RegistrationService(Db, Clock).RegisterAsync(AsStu1, full.Id);
        var res = await Svc.SearchPublishedAsync(new EventQuery { AvailableOnly = true });
        Assert.Equal(open.Id, Assert.Single(res.Items).Id);
    }

    [Fact]
    public async Task Search_Paginates_AndPutsEndedEventsLast()
    {
        for (var i = 0; i < 5; i++) NewEvent(startDays: i + 1);
        var ended = NewEvent(startDays: -5);
        var p1 = await Svc.SearchPublishedAsync(new EventQuery { PageSize = 4, Page = 1 });
        var p2 = await Svc.SearchPublishedAsync(new EventQuery { PageSize = 4, Page = 2 });
        Assert.Equal(6, p1.Total); Assert.Equal(2, p1.TotalPages);
        Assert.Equal(ended.Id, p2.Items.Last().Id);
    }
}
